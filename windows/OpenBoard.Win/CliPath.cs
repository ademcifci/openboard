using Microsoft.Win32;

namespace OpenBoard_Win;

/// <summary>Puts the folder holding openboard.exe on the user's PATH, from Settings.</summary>
public static class CliPath
{
    /// <summary>The new PATH value, or null when the folder is already on it.</summary>
    public static string? WithFolder(string? path, string folder)
    {
        static string Clean(string s) => Environment.ExpandEnvironmentVariables(s.Trim()).TrimEnd('\\', '/');
        var entries = (path ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries);
        if (entries.Any(e => string.Equals(Clean(e), Clean(folder), StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return entries.Length == 0 ? folder : string.Join(';', entries) + ";" + folder;
    }

    public static string Folder => AppContext.BaseDirectory.TrimEnd('\\');

    public static bool CliPresent => File.Exists(Path.Combine(Folder, "openboard.exe"));

    /// <summary>Returns a message for the Settings dialog.</summary>
    public static string AddToUserPath()
    {
        if (!CliPresent)
        {
            return "openboard.exe was not found next to the app. Run windows\\build.ps1 first.";
        }

        // Read and write the raw value: going through Environment would flatten %VARS% in the user's PATH.
        using var key = Registry.CurrentUser.OpenSubKey("Environment", writable: true)
            ?? throw new InvalidOperationException("Could not open the user environment.");
        var current = key.GetValue("Path", string.Empty, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        if (WithFolder(current, Folder) is not { } updated)
        {
            return "Already on your PATH.";
        }

        key.SetValue("Path", updated, RegistryValueKind.ExpandString);
        // Setting then clearing a user variable makes .NET tell Windows the environment changed.
        Environment.SetEnvironmentVariable("OPENBOARD_PATH_REFRESH", "1", EnvironmentVariableTarget.User);
        Environment.SetEnvironmentVariable("OPENBOARD_PATH_REFRESH", null, EnvironmentVariableTarget.User);
        return "Added. Open a new terminal, then run: openboard projects";
    }
}
