class Smoke
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var tray = new Tray();
        tray.Display(new Billing("demo", 128.43m, 71.57m, 9999999));
        tray.Capture("credit.png");
        tray.Display(new Billing("demo", 128.43m, 89m, 100));
        tray.Capture("monthly.png");
        tray.ExitThread();
    }
}
