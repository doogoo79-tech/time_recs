using Microsoft.Data.Sqlite;

namespace Zeiterfassung;

public static class Database
{
    public static string DbPath { get; private set; } = "Zeiterfassung.db";

    public static void Initialize()
    {
        string exeDir = AppDomain.CurrentDomain.BaseDirectory;
        string configPath = Path.Combine(exeDir, "Zeiterfassung.json");
        string dbFile = "Zeiterfassung.db";

        if (File.Exists(configPath))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(configPath));
                if (doc.RootElement.TryGetProperty("DatenbankPfad", out var p))
                {
                    var v = p.GetString();
                    if (!string.IsNullOrWhiteSpace(v)) dbFile = v.Trim();
                }
            }
            catch
            {
                MessageBox.Show(
                    "Die Konfigurationsdatei Zeiterfassung.json konnte nicht gelesen werden.\nEs wird die Standard-Datenbank neben dem Programm verwendet.",
                    "Zeiterfassung", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        else
        {
            try
            {
                File.WriteAllText(configPath, "{\n  \"DatenbankPfad\": \"Zeiterfassung.db\"\n}\n");
            }
            catch { }
        }

        DbPath = Path.IsPathRooted(dbFile) ? dbFile : Path.Combine(exeDir, dbFile);

        var dir = Path.GetDirectoryName(DbPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            try { Directory.CreateDirectory(dir); }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Auf den Datenbank-Ordner konnte nicht zugegriffen werden:\n" + dir + "\n\n" + ex.Message,
                    "Zeiterfassung", MessageBoxButtons.OK, MessageBoxIcon.Error);
                throw;
            }
        }

        using var con = Open();

        bool unc = DbPath.StartsWith(@"\\");
        if (!unc) con.Execute("PRAGMA journal_mode = WAL;");

        con.Execute("""
            CREATE TABLE IF NOT EXISTS Employees (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                WindowsUsername TEXT NOT NULL DEFAULT '',
                Pin TEXT NOT NULL DEFAULT '',
                WeeklyHours REAL NOT NULL DEFAULT 40,
                VacationDays REAL NOT NULL DEFAULT 25,
                IsAdmin INTEGER NOT NULL DEFAULT 0,
                Active INTEGER NOT NULL DEFAULT 1
            );
            """);
        con.Execute("""
            CREATE TABLE IF NOT EXISTS TimeEntries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EmployeeId INTEGER NOT NULL REFERENCES Employees(Id) ON DELETE CASCADE,
                ClockIn TEXT NOT NULL,
                ClockOut TEXT
            );
            """);
        con.Execute("""
            CREATE TABLE IF NOT EXISTS Absences (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EmployeeId INTEGER NOT NULL REFERENCES Employees(Id) ON DELETE CASCADE,
                FromDate TEXT NOT NULL,
                ToDate TEXT NOT NULL,
                Type TEXT NOT NULL,
                Note TEXT NOT NULL DEFAULT ''
            );
            """);
        con.Execute("""
            CREATE TABLE IF NOT EXISTS Settings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """);
        con.Execute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES('PauseMinuten', '0');");

        var n = con.Scalar("SELECT COUNT(*) FROM Employees;");
        if (Convert.ToInt64(n) == 0)
        {
            con.Execute("""
                INSERT INTO Employees(Name, WindowsUsername, Pin, WeeklyHours, VacationDays, IsAdmin, Active)
                VALUES('Administrator', '', '', 40, 25, 1, 1);
                """);
        }
    }

    public static SqliteConnection Open()
    {
        var con = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = DbPath, Mode = SqliteOpenMode.ReadWriteCreate }.ToString());
        con.Open();
        con.Execute("PRAGMA busy_timeout = 10000;");
        con.Execute("PRAGMA foreign_keys = ON;");
        return con;
    }

    public static int Execute(this SqliteConnection con, string sql, params SqliteParameter[] pars)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(pars);
        return cmd.ExecuteNonQuery();
    }

    public static object? Scalar(this SqliteConnection con, string sql, params SqliteParameter[] pars)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(pars);
        return cmd.ExecuteScalar();
    }

    public static SqliteParameter P(string name, object? value) => new(name, value ?? DBNull.Value);
}
