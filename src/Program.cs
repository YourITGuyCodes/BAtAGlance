namespace BAtAGlance;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Only one instance in the tray.
        using var mutex = new Mutex(true, "BAtAGlance.SingleInstance", out bool isNew);
        if (!isNew) return;

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayContext());
    }
}
