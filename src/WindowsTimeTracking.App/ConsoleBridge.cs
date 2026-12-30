using System.Runtime.InteropServices;

namespace WindowsTimeTracking.App;

/// <summary>
/// Bindet die Konsolenausgabe des GUI-Prozesses an die Elternkonsole.
/// </summary>
/// <remarks>
/// Die Anwendung ist ein <c>WinExe</c> und hat daher keine eigene Konsole.
/// Im Selbsttest-Modus wird die Ausgabe an die aufrufende Konsole gehängt,
/// damit die CI-Pipeline die Ausgabe auswerten kann.
/// </remarks>
internal static class ConsoleBridge
{
    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(int processId);

    /// <summary>
    /// Versucht, die Standardausgabe an die Elternkonsole zu binden.
    /// Gibt <c>true</c> zurück, wenn die Ausgabe sichtbar ist.
    /// </summary>
    public static bool TryAttach()
    {
        if (!AttachConsole(AttachParentProcess))
        {
            return false;
        }

        var stdout = Console.OpenStandardOutput();
        var stderr = Console.OpenStandardError();
        Console.SetOut(new System.IO.StreamWriter(stdout) { AutoFlush = true });
        Console.SetError(new System.IO.StreamWriter(stderr) { AutoFlush = true });
        return true;
    }
}
