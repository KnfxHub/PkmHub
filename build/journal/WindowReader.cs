using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;

using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace PkmHub.Journal;

/// <summary>A line of text read on a window, with its height on the window from 0 (top) to 1 (bottom).</summary>
internal sealed record ReadLine(string Text, double Top, double Left);

/// <summary>A window's image, doubled, as 32-bit pixels.</summary>
internal sealed record WindowImage(byte[] Pixels, int Width, int Height);

/// <summary>What a zone's text looks like: light on dark, or dark (or coloured) on a pale box.</summary>
internal enum Ink
{
    /// <summary>White text on the game's dark bands: the battle box, the labels.</summary>
    Light,

    /// <summary>Dark or coloured text in a pale box: the values (31 green, 0 red).</summary>
    Dark,
}

/// <summary>A zone of the window, in fractions of it.</summary>
internal readonly record struct Zone(double Left, double Top, double Right, double Bottom);

/// <summary>
/// Reads the text of the game's windows, zone by zone. The game always
/// puts its texts in the same places, so only those places are read, each
/// cut out, made black on white and enlarged: the whole window read at
/// once missed most values (2026-12-17).
/// </summary>
internal sealed class WindowReader
{
    private readonly OcrEngine? _engine =
        OcrEngine.TryCreateFromLanguage(new Language("fr-FR")) ?? OcrEngine.TryCreateFromUserProfileLanguages();

    /// <summary>False when Windows has no reader for French nor for the user's languages.</summary>
    public bool IsReady => _engine is not null;

    /// <summary>An image of the window's inside, doubled; null when it cannot be had.</summary>
    public static WindowImage? CaptureWindow(nint handle) => Capture(handle) is { } image ? WithoutBars(image) : null;

    /// <summary>
    /// The game's picture alone, without the black bars scrcpy adds when
    /// the window is not the shape of the tablet's screen: the zones are
    /// fractions of the picture, and a bar shifted them all (2026-12-18).
    /// </summary>
    private static WindowImage WithoutBars(WindowImage image)
    {
        bool Lit(int x, int y)
        {
            var at = ((y * image.Width) + x) * 4;
            return image.Pixels[at] > 24 || image.Pixels[at + 1] > 24 || image.Pixels[at + 2] > 24;
        }

        bool RowLit(int y) => Enumerable.Range(0, image.Width).Count(x => Lit(x, y)) > image.Width / 20;
        bool ColumnLit(int x) => Enumerable.Range(0, image.Height).Count(y => Lit(x, y)) > image.Height / 20;

        int top = 0, bottom = image.Height - 1, left = 0, right = image.Width - 1;

        while (top < bottom && !RowLit(top))
        {
            top++;
        }

        while (bottom > top && !RowLit(bottom))
        {
            bottom--;
        }

        while (left < right && !ColumnLit(left))
        {
            left++;
        }

        while (right > left && !ColumnLit(right))
        {
            right--;
        }

        int width = right - left + 1, height = bottom - top + 1;

        // Nothing cut, or almost all: the picture as it was.
        if ((width == image.Width && height == image.Height) || width < image.Width / 4 || height < image.Height / 4)
        {
            return image;
        }

        var pixels = new byte[width * height * 4];

        for (var y = 0; y < height; y++)
        {
            Array.Copy(image.Pixels, (((top + y) * image.Width) + left) * 4, pixels, y * width * 4, width * 4);
        }

        return new WindowImage(pixels, width, height);
    }

    private const int Margin = 24;

    /// <summary>
    /// The lines in one zone of the image, their heights given on the
    /// whole window, and the zone as it was read.
    /// </summary>
    public async Task<(List<ReadLine> Lines, WindowImage Read)> ReadZoneAsync(WindowImage image, Zone zone, Ink ink, int scale = 3)
    {
        ArgumentNullException.ThrowIfNull(image);

        var (read, x0, y0) = Prepare(image, zone, ink, scale);
        var pixels = read.Pixels;
        int width = read.Width, height = read.Height;

        if (_engine is null)
        {
            return ([], read);
        }

        using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
            pixels.AsBuffer(), BitmapPixelFormat.Bgra8, width, height, BitmapAlphaMode.Premultiplied);
        var result = await _engine.RecognizeAsync(bitmap).AsTask().ConfigureAwait(false);

        // Back to the whole window: a word's height in the zone, then in the window.
        var words = result.Lines
            .SelectMany(l => l.Words)
            .Select(w => (w.Text, Rect: new Windows.Foundation.Rect(
                x0 + ((w.BoundingRect.X - Margin) / scale),
                y0 + ((w.BoundingRect.Y - Margin) / scale),
                w.BoundingRect.Width / scale,
                w.BoundingRect.Height / scale)))
            .ToList();

        return (Rows(words, image.Width, image.Height), read);
    }

    // The zone cut out, black text on white, enlarged, with a margin; and where it was cut.
    private static (WindowImage Read, int X0, int Y0) Prepare(WindowImage image, Zone zone, Ink ink, int scale)
    {
        var x0 = Math.Clamp((int)(zone.Left * image.Width), 0, image.Width - 1);
        var x1 = Math.Clamp((int)(zone.Right * image.Width), x0 + 1, image.Width);
        var y0 = Math.Clamp((int)(zone.Top * image.Height), 0, image.Height - 1);
        var y1 = Math.Clamp((int)(zone.Bottom * image.Height), y0 + 1, image.Height);
        int width = ((x1 - x0) * scale) + (2 * Margin), height = ((y1 - y0) * scale) + (2 * Margin);
        var pixels = new byte[width * height * 4];
        Array.Fill(pixels, (byte)255);

        // A pale box: only what lies inside it is text. The game's olive
        // background around it read as black, and framed the digits in a
        // thick border the reader could not see through (2026-12-17).
        var (bx0, by0, bx1, by1) = ink == Ink.Dark ? PaleBox(image, x0, y0, x1, y1) : (x0, y0, x1, y1);

        for (var y = y0; y < y1; y++)
        {
            for (var x = x0; x < x1; x++)
            {
                if (x < bx0 || x >= bx1 || y < by0 || y >= by1)
                {
                    continue;
                }

                var at = ((y * image.Width) + x) * 4;
                int b = image.Pixels[at], g = image.Pixels[at + 1], r = image.Pixels[at + 2];
                var light = ((r * 299) + (g * 587) + (b * 114)) / 1000;
                var colour = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));
                var text = ink == Ink.Light ? light >= 175 && colour <= 60 : !IsPale(r, g, b);

                if (!text)
                {
                    continue;
                }

                for (var dy = 0; dy < scale; dy++)
                {
                    var row = ((((y - y0) * scale) + dy + Margin) * width) + Margin + ((x - x0) * scale);

                    for (var dx = 0; dx < scale; dx++)
                    {
                        var to = (row + dx) * 4;
                        pixels[to] = 0;
                        pixels[to + 1] = 0;
                        pixels[to + 2] = 0;
                    }
                }
            }
        }

        return (new WindowImage(pixels, width, height), x0, y0);
    }

    /// <summary>
    /// The text of several pale boxes, read at once: each cut out and made
    /// black on white, then stacked one under the other. A lone digit read
    /// by itself was often missed; a column of them reads like a page
    /// (2026-12-17).
    /// </summary>
    public async Task<(List<string> Texts, WindowImage Read)> ReadCellsAsync(WindowImage image, IReadOnlyList<Zone> cells, int scale = 3)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(cells);

        var parts = cells.Select(c => Prepare(image, c, Ink.Dark, scale).Read).ToList();
        const int Gap = 16;
        var width = parts.Max(p => p.Width);
        var height = parts.Sum(p => p.Height) + (Gap * parts.Count);
        var pixels = new byte[width * height * 4];
        Array.Fill(pixels, (byte)255);
        var bands = new List<(int Top, int Bottom)>();
        var y = 0;

        foreach (var part in parts)
        {
            for (var row = 0; row < part.Height; row++)
            {
                Array.Copy(part.Pixels, row * part.Width * 4, pixels, (y + row) * width * 4, part.Width * 4);
            }

            bands.Add((y, y + part.Height));
            y += part.Height + Gap;
        }

        var read = new WindowImage(pixels, width, height);
        var texts = cells.Select(_ => string.Empty).ToList();

        if (_engine is null)
        {
            return (texts, read);
        }

        using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
            pixels.AsBuffer(), BitmapPixelFormat.Bgra8, width, height, BitmapAlphaMode.Premultiplied);
        var result = await _engine.RecognizeAsync(bitmap).AsTask().ConfigureAwait(false);

        foreach (var word in result.Lines.SelectMany(l => l.Words))
        {
            var middle = word.BoundingRect.Y + (word.BoundingRect.Height / 2);
            var index = bands.FindIndex(b => middle >= b.Top && middle < b.Bottom);

            if (index >= 0)
            {
                texts[index] = texts[index].Length == 0 ? word.Text : texts[index] + " " + word.Text;
            }
        }

        return (texts, read);
    }

    // The box's light grey: bright and nearly without colour.
    private static bool IsPale(int r, int g, int b)
    {
        var light = ((r * 299) + (g * 587) + (b * 114)) / 1000;
        var colour = Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b));
        return light >= 185 && colour <= 40;
    }

    // The rows and columns mostly pale in the zone: the box, a little
    // inside its rounded edge.
    private static (int X0, int Y0, int X1, int Y1) PaleBox(WindowImage image, int x0, int y0, int x1, int y1)
    {
        bool Pale(int x, int y)
        {
            var at = ((y * image.Width) + x) * 4;
            return IsPale(image.Pixels[at + 2], image.Pixels[at + 1], image.Pixels[at]);
        }

        var rows = Enumerable.Range(y0, y1 - y0)
            .Where(y => Enumerable.Range(x0, x1 - x0).Count(x => Pale(x, y)) > (x1 - x0) * 0.4)
            .ToList();

        if (rows.Count == 0)
        {
            return (x0, y0, x1, y1);
        }

        int top = rows.Min(), bottom = rows.Max() + 1;
        var columns = Enumerable.Range(x0, x1 - x0)
            .Where(x => Enumerable.Range(top, bottom - top).Count(y => Pale(x, y)) > (bottom - top) * 0.4)
            .ToList();

        if (columns.Count == 0)
        {
            return (x0, top, x1, bottom);
        }

        const int Inset = 3;
        return (columns.Min() + Inset, top + Inset, columns.Max() + 1 - Inset, bottom - Inset);
    }

    // The reader may cut a label from its value when they stand far apart,
    // as on the IV page: words are put back in rows by their height.
    private static List<ReadLine> Rows(List<(string Text, Windows.Foundation.Rect Rect)> words, int width, int height)
    {
        var rows = new List<List<(string Text, Windows.Foundation.Rect Rect)>>();

        foreach (var word in words.OrderBy(w => w.Rect.Y + (w.Rect.Height / 2)))
        {
            var middle = word.Rect.Y + (word.Rect.Height / 2);
            var row = rows.LastOrDefault();

            if (row is not null)
            {
                var first = row[0].Rect;
                var rowMiddle = first.Y + (first.Height / 2);

                if (Math.Abs(middle - rowMiddle) <= Math.Max(first.Height, word.Rect.Height) * 0.6)
                {
                    row.Add(word);
                    continue;
                }
            }

            rows.Add([word]);
        }

        return [.. rows.Select(r =>
        {
            var ordered = r.OrderBy(w => w.Rect.X).ToList();
            return new ReadLine(
                string.Join(' ', ordered.Select(w => w.Text)),
                ordered.Min(w => w.Rect.Y) / height,
                ordered.Min(w => w.Rect.X) / width);
        })];
    }


    // The window's inside, drawn by the window itself (so a window behind
    // another still reads), doubled, as 32-bit pixels.
    private static WindowImage? Capture(nint handle)
    {
        if (!GetClientRect(handle, out var client) || client.Right <= 0 || client.Bottom <= 0)
        {
            return null;
        }

        int width = client.Right, height = client.Bottom;
        int bigWidth = width * 2, bigHeight = height * 2;
        var screen = GetDC(0);
        var source = CreateCompatibleDC(screen);
        var target = CreateCompatibleDC(screen);
        var sourceBitmap = CreateCompatibleBitmap(screen, width, height);
        var targetBitmap = CreateCompatibleBitmap(screen, bigWidth, bigHeight);

        try
        {
            var oldSource = SelectObject(source, sourceBitmap);
            var oldTarget = SelectObject(target, targetBitmap);

            if (!PrintWindow(handle, source, PwClientOnly | PwRenderFullContent))
            {
                return null;
            }

            _ = SetStretchBltMode(target, Halftone);
            _ = StretchBlt(target, 0, 0, bigWidth, bigHeight, source, 0, 0, width, height, SrcCopy);
            _ = SelectObject(source, oldSource);
            _ = SelectObject(target, oldTarget);

            var info = new BitmapInfoHeader
            {
                Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                Width = bigWidth,
                Height = -bigHeight,
                Planes = 1,
                BitCount = 32,
            };
            var pixels = new byte[bigWidth * bigHeight * 4];

            return GetDIBits(target, targetBitmap, 0, (uint)bigHeight, pixels, ref info, 0) == 0
                ? null
                : new WindowImage(pixels, bigWidth, bigHeight);
        }
        finally
        {
            _ = DeleteObject(sourceBitmap);
            _ = DeleteObject(targetBitmap);
            _ = DeleteDC(source);
            _ = DeleteDC(target);
            _ = ReleaseDC(0, screen);
        }
    }

    private const uint PwClientOnly = 0x1;
    private const uint PwRenderFullContent = 0x2;
    private const int Halftone = 4;
    private const uint SrcCopy = 0x00CC0020;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool GetClientRect(nint handle, out NativeRect rect);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool PrintWindow(nint handle, nint dc, uint flags);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetDC(nint handle);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ReleaseDC(nint handle, nint dc);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint CreateCompatibleDC(nint dc);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SelectObject(nint dc, nint thing);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool DeleteObject(nint thing);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool DeleteDC(nint dc);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SetStretchBltMode(nint dc, int mode);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool StretchBlt(
        nint target, int x, int y, int width, int height, nint source, int sourceX, int sourceY, int sourceWidth, int sourceHeight, uint operation);

    [DllImport("gdi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, byte[] bits, ref BitmapInfoHeader info, uint usage);
}
