using Microsoft.Data.Sqlite;

namespace Zeiterfassung;

public static class Repository
{
    private const string Fmt = "yyyy-MM-dd HH:mm:ss";

    public static List<Employee> GetEmployees(bool includeInactive)
    {
        var list = new List<Employee>();
        using var con = Database.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = includeInactive
            ? "SELECT Id, Name, WindowsUsername, Pin, WeeklyHours, VacationDays, IsAdmin, Active FROM Employees ORDER BY Name COLLATE NOCASE;"
            : "SELECT Id, Name, WindowsUsername, Pin, WeeklyHours, VacationDays, IsAdmin, Active FROM Employees WHERE Active = 1 ORDER BY Name COLLATE NOCASE;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Employee
            {
                Id = r.GetInt32(0),
                Name = r.GetString(1),
                WindowsUsername = r.GetString(2),
                Pin = r.GetString(3),
                WeeklyHours = r.GetDouble(4),
                VacationDays = r.GetDouble(5),
                IsAdmin = r.GetInt64(6) != 0,
                Active = r.GetInt64(7) != 0
            });
        return list;
    }

    public static Employee? GetEmployeeById(int id)
    {
        using var con = Database.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, WindowsUsername, Pin, WeeklyHours, VacationDays, IsAdmin, Active FROM Employees WHERE Id = $id;";
        cmd.Parameters.Add(Database.P("$id", id));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new Employee
        {
            Id = r.GetInt32(0),
            Name = r.GetString(1),
            WindowsUsername = r.GetString(2),
            Pin = r.GetString(3),
            WeeklyHours = r.GetDouble(4),
            VacationDays = r.GetDouble(5),
            IsAdmin = r.GetInt64(6) != 0,
            Active = r.GetInt64(7) != 0
        };
    }

    public static int SaveEmployee(Employee e)
    {
        using var con = Database.Open();
        if (e.Id == 0)
        {
            con.Execute("""
                INSERT INTO Employees(Name, WindowsUsername, Pin, WeeklyHours, VacationDays, IsAdmin, Active)
                VALUES($n, $w, $p, $h, $v, $a, $act);
                """,
                Database.P("$n", e.Name), Database.P("$w", e.WindowsUsername), Database.P("$p", e.Pin),
                Database.P("$h", e.WeeklyHours), Database.P("$v", e.VacationDays),
                Database.P("$a", e.IsAdmin ? 1 : 0), Database.P("$act", e.Active ? 1 : 0));
            return Convert.ToInt32(con.Scalar("SELECT last_insert_rowid();"));
        }
        con.Execute("""
            UPDATE Employees SET Name=$n, WindowsUsername=$w, Pin=$p, WeeklyHours=$h, VacationDays=$v, IsAdmin=$a, Active=$act
            WHERE Id=$id;
            """,
            Database.P("$n", e.Name), Database.P("$w", e.WindowsUsername), Database.P("$p", e.Pin),
            Database.P("$h", e.WeeklyHours), Database.P("$v", e.VacationDays),
            Database.P("$a", e.IsAdmin ? 1 : 0), Database.P("$act", e.Active ? 1 : 0),
            Database.P("$id", e.Id));
        return e.Id;
    }

    public static void DeleteEmployee(int id)
    {
        using var con = Database.Open();
        con.Execute("DELETE FROM Employees WHERE Id = $id;", Database.P("$id", id));
    }

    public static TimeEntry? GetOpenEntry(int employeeId)
    {
        using var con = Database.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT Id, ClockIn FROM TimeEntries WHERE EmployeeId = $id AND ClockOut IS NULL ORDER BY ClockIn LIMIT 1;";
        cmd.Parameters.Add(Database.P("$id", employeeId));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new TimeEntry
        {
            Id = r.GetInt32(0),
            EmployeeId = employeeId,
            ClockIn = DateTime.Parse(r.GetString(1))
        };
    }

    public static void ClockIn(int employeeId)
    {
        using var con = Database.Open();
        con.Execute("INSERT INTO TimeEntries(EmployeeId, ClockIn) VALUES($id, $t);",
            Database.P("$id", employeeId), Database.P("$t", DateTime.Now.ToString(Fmt)));
    }

    public static void ClockOut(int entryId)
    {
        using var con = Database.Open();
        con.Execute("UPDATE TimeEntries SET ClockOut = $t WHERE Id = $id;",
            Database.P("$t", DateTime.Now.ToString(Fmt)), Database.P("$id", entryId));
    }

    public static void UpdateEntry(int entryId, DateTime clockIn, DateTime? clockOut)
    {
        using var con = Database.Open();
        con.Execute("UPDATE TimeEntries SET ClockIn = $i, ClockOut = $o WHERE Id = $id;",
            Database.P("$i", clockIn.ToString(Fmt)),
            Database.P("$o", clockOut.HasValue ? clockOut.Value.ToString(Fmt) : DBNull.Value),
            Database.P("$id", entryId));
    }

    public static void DeleteEntry(int entryId)
    {
        using var con = Database.Open();
        con.Execute("DELETE FROM TimeEntries WHERE Id = $id;", Database.P("$id", entryId));
    }

    public static List<TimeEntry> GetEntries(int employeeId, DateTime from, DateTime to)
    {
        var list = new List<TimeEntry>();
        using var con = Database.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT Id, ClockIn, ClockOut FROM TimeEntries
            WHERE EmployeeId = $id AND ClockIn >= $f AND ClockIn < $t
            ORDER BY ClockIn;
            """;
        cmd.Parameters.Add(Database.P("$id", employeeId));
        cmd.Parameters.Add(Database.P("$f", from.Date.ToString(Fmt)));
        cmd.Parameters.Add(Database.P("$t", to.Date.AddDays(1).ToString(Fmt)));
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new TimeEntry
            {
                Id = r.GetInt32(0),
                EmployeeId = employeeId,
                ClockIn = DateTime.Parse(r.GetString(1)),
                ClockOut = r.IsDBNull(2) ? null : DateTime.Parse(r.GetString(2))
            });
        return list;
    }

    public static List<Absence> GetAbsences(int employeeId, int? year)
    {
        var list = new List<Absence>();
        using var con = Database.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT a.Id, a.EmployeeId, e.Name, a.FromDate, a.ToDate, a.Type, a.Note
            FROM Absences a JOIN Employees e ON e.Id = a.EmployeeId
            WHERE ($id = 0 OR a.EmployeeId = $id) AND a.FromDate <= $end AND a.ToDate >= $start
            ORDER BY a.FromDate;
            """;
        cmd.Parameters.Add(Database.P("$id", employeeId));
        cmd.Parameters.Add(Database.P("$start", year.HasValue ? new DateTime(year.Value, 1, 1).ToString("yyyy-MM-dd") : "0000-01-01"));
        cmd.Parameters.Add(Database.P("$end", year.HasValue ? new DateTime(year.Value, 12, 31).ToString("yyyy-MM-dd") : "9999-12-31"));
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Absence
            {
                Id = r.GetInt32(0),
                EmployeeId = r.GetInt32(1),
                EmployeeName = r.GetString(2),
                From = DateTime.Parse(r.GetString(3)),
                To = DateTime.Parse(r.GetString(4)),
                Type = r.GetString(5),
                Note = r.GetString(6)
            });
        return list;
    }

    public static bool AbsenceOverlaps(int employeeId, DateTime from, DateTime to, int ignoreId)
    {
        using var con = Database.Open();
        var n = con.Scalar("""
            SELECT COUNT(*) FROM Absences
            WHERE EmployeeId = $id AND Id <> $ig AND FromDate <= $e AND ToDate >= $s;
            """,
            Database.P("$id", employeeId), Database.P("$ig", ignoreId),
            Database.P("$e", to.Date.ToString("yyyy-MM-dd")), Database.P("$s", from.Date.ToString("yyyy-MM-dd")));
        return Convert.ToInt64(n) > 0;
    }

    public static void AddAbsence(Absence a)
    {
        using var con = Database.Open();
        con.Execute("""
            INSERT INTO Absences(EmployeeId, FromDate, ToDate, Type, Note)
            VALUES($id, $f, $t, $ty, $n);
            """,
            Database.P("$id", a.EmployeeId),
            Database.P("$f", a.From.Date.ToString("yyyy-MM-dd")),
            Database.P("$t", a.To.Date.ToString("yyyy-MM-dd")),
            Database.P("$ty", a.Type), Database.P("$n", a.Note));
    }

    public static void DeleteAbsence(int id)
    {
        using var con = Database.Open();
        con.Execute("DELETE FROM Absences WHERE Id = $id;", Database.P("$id", id));
    }

    public static int GetPauseMinutes()
    {
        using var con = Database.Open();
        var v = con.Scalar("SELECT Value FROM Settings WHERE Key = 'PauseMinuten';");
        return int.TryParse(v?.ToString(), out int m) ? m : 0;
    }

    public static void SetPauseMinutes(int minutes)
    {
        using var con = Database.Open();
        con.Execute("UPDATE Settings SET Value = $v WHERE Key = 'PauseMinuten';", Database.P("$v", minutes.ToString()));
    }
}
