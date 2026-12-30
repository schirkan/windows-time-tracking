namespace WindowsTimeTracking.App;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
        {
            ConsoleBridge.TryAttach();

            var date = DateTime.Today;
            string? reportPath = null;

            for (var i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--out" when i + 1 < args.Length:
                        reportPath = args[++i];
                        break;
                    default:
                        if (DateTime.TryParse(args[i], out var parsed))
                        {
                            date = parsed.Date;
                        }

                        break;
                }
            }

            return SelfTest.Run(date, reportPath);
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }
}
