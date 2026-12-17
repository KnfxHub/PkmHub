using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;

using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace PkmHub.Journal;

/// <summary>A line of text read on a window, with its height on the window from 0 (top) to 1 (bottom).</summary>
internal sealed record ReadLine(string Text, double Top, double Left);

/// <summary>
/// Reads the text on a window: an image of it, even behind another window,
/// then the Windows reader, in French. The pixel font reads better twice
/// as large, so the image is doubled first (2026-12-17).
/// </summary>
internal sealed class WindowReader
{
    private readonly OcrEngine? _engine =
        OcrEngine.TryCreateFromLanguage(new Language("fr-FR")) ?? OcrEngine.TryCreateFromUserProfileLanguages();

    /// <summary>False when Windows has no reader for French nor for the user's languages.</summary>
    public bool IsReady => _engine is not null;

    /// <summary>The window's lines, top to bottom, the words of one height joined left to right; empty when unreadable.</summary>
    public async Task<List<ReadLine>> ReadAsync(nint handle)
    {
        if (_engine is null || Capture(handle) is not { } image)
        {
            return [];
        }

        using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(
            image.Pixels.AsBuffer(), BitmapPixelFormat.Bgra8, image.Width, image.Height, BitmapAlphaMode.Premultiplied);
        var result = await _engine.RecognizeAsync(bitmap).AsTask().ConfigureAwait(false);

        var words = result.Lines
            .SelectMany(l => l.Words)
            .Select(w => (w.Text, Rect: w.BoundingRect))
            .ToList();

        return Rows(words, image.Width, image.Height);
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

    private sealed record Image(byte[] Pixels, int Width, int Height);

    // The window's inside, drawn by the window itself (so a window behind
    // another still reads), doubled, as 32-bit pixels.
    private static Image? Capture(nint handle)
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
                : new Image(pixels, bigWidth, bigHeight);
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
