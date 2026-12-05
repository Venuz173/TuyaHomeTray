using Microsoft.Win32;

namespace TuyaHomeTray;

/// <summary>
/// Starts the app when the user signs in to Windows, using the per-user "Run" registry key
/// (no admin rights needed). The app then starts hidden in the tray.
/// </summary>
internal static class AutoStart
{
    public const string TrayArgument = "--tray";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "TuyaHomeTray";

    private static string Command => $"\"{Environment.ProcessPath}\" {TrayArgument}";

    /// <summary>True when Windows will start this copy of the app at sign-in.</summary>
    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is string value &&
                   string.Equals(value, Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (enabled)
            key.SetValue(ValueName, Command);
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
