using System.Diagnostics;
using System.Runtime.InteropServices;

namespace PkmHub.Journal;

/// <summary>A tablet's window on the PC: scrcpy's, with the tablet's serial it was started for.</summary>
/// <param name="Handle">The window.</param>
/// <param name="Key">The tablet's serial, read on scrcpy's command line: stable from one run to the next.</param>
/// <param name="Title">The window's title.</param>
internal sealed record GameWindow(nint Handle, string Key, string Title);

/// <summary>
/// Finds the tablets' windows: the visible windows of scrcpy, the program
/// PkmHub shows each tablet with. Read only: nothing is moved, focused or
/// sent (2026-12-17).
/// </summary>
internal static class GameWindows
{
    private static readonly Dictionary<int, string?> Serials = [];

    /// <summary>The tablets' windows open now, not minimized.</summary>
    public static List<GameWindow> Find()
    {
        var found = new List<GameWindow>();
        var scrcpy = Process.GetProcessesByName("scrcpy");
        var ids = new HashSet<int>(scrcpy.Select(p => p.Id));

        foreach (var process in scrcpy)
        {
            process.Dispose();
        }

        if (ids.Count == 0)
        {
            return found;
        }

        _ = EnumWindows(
            (handle, parameter) =>
            {
                if (!IsWindowVisible(handle) || IsIconic(handle))
                {
                    return true;
                }

                _ = GetWindowThreadProcessId(handle, out var pid);

                if (!ids.Contains((int)pid))
                {
                    return true;
                }

                var title = Title(handle);

                if (title.Length == 0)
                {
                    return true;
                }

                var key = SerialOf((int)pid) ?? FormattableString.Invariant($"pid-{pid}");
                found.Add(new GameWindow(handle, key, title));
                return true;
            },
            0);

        foreach (var gone in Serials.Keys.Where(id => !ids.Contains(id)).ToList())
        {
            _ = Serials.Remove(gone);
        }

        return found;
    }

    private static string Title(nint handle)
    {
        var buffer = new char[256];
        var length = GetWindowText(handle, buffer, buffer.Length);
        return length > 0 ? new string(buffer, 0, length) : string.Empty;
    }

    // "-s SERIAL", "--serial SERIAL" or "--serial=SERIAL" on scrcpy's command line.
    private static string? SerialOf(int pid)
    {
        if (Serials.TryGetValue(pid, out var known))
        {
            return known;
        }

        var line = CommandLine(pid);
        string? serial = null;

        if (line is not null)
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            for (var i = 0; i < parts.Length; i++)
            {
                if ((parts[i] == "-s" || parts[i] == "--serial") && i + 1 < parts.Length)
                {
                    serial = parts[i + 1].Trim('"');
                    break;
                }

                if (parts[i].StartsWith("--serial=", StringComparison.Ordinal))
                {
                    serial = parts[i]["--serial=".Length..].Trim('"');
                    break;
                }
            }
        }

        Serials[pid] = serial;
        return serial;
    }

    // The process's command line, as Windows keeps it (Windows 8.1 and up).
    private static string? CommandLine(int pid)
    {
        var process = OpenProcess(ProcessQueryLimitedInformation, false, (uint)pid);

        if (process == 0)
        {
            return null;
        }

        try
        {
            _ = NtQueryInformationProcess(process, ProcessCommandLineInformation, 0, 0, out var needed);

            if (needed <= 0)
            {
                return null;
            }

            var buffer = Marshal.AllocHGlobal(needed);

            try
            {
                if (NtQueryInformationProcess(process, ProcessCommandLineInformation, buffer, needed, out _) != 0)
                {
                    return null;
                }

                // A UNICODE_STRING: its length in bytes, then a pointer to the text.
                var length = Marshal.ReadInt16(buffer);
                var text = Marshal.ReadIntPtr(buffer, IntPtr.Size);
                return length > 0 && text != 0 ? Marshal.PtrToStringUni(text, length / 2) : null;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        finally
        {
            _ = CloseHandle(process);
        }
    }

    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const int ProcessCommandLineInformation = 60;

    private delegate bool EnumWindowsProc(nint handle, nint parameter);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint parameter);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool IsWindowVisible(nint handle);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool IsIconic(nint handle);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(nint handle, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetWindowTextW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetWindowText(nint handle, [Out] char[] text, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool CloseHandle(nint handle);

    [DllImport("ntdll.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int NtQueryInformationProcess(nint process, int informationClass, nint information, int length, out int returned);
}
