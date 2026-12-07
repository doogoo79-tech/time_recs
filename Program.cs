namespace Zeiterfassung;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            Database.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Die Datenbank konnte nicht geöffnet werden:\n" + Database.DbPath + "\n\n" + ex.Message,
                "Zeiterfassung", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        MainForm? startMain;
        using (var login = new LoginForm())
        {
            login.ShowDialog();
            startMain = login.StartMain;
        }
        if (startMain == null) return;

        Application.Run(startMain);
    }
}
