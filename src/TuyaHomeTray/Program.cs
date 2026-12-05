namespace TuyaHomeTray;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Allow only one copy of the app (a second copy would also lock the .exe during builds)
        using var mutex = new Mutex(true, "TuyaHomeTray.SingleInstance", out bool isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show("Tuya Home Tray is already running. Look for its icon near the clock.",
                "Tuya Home Tray", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Started by Windows at sign-in: stay in the tray without showing the window
        bool startHidden = args.Contains(AutoStart.TrayArgument, StringComparer.OrdinalIgnoreCase);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(startHidden));
    }
}
