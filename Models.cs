namespace Zeiterfassung;

public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string WindowsUsername { get; set; } = "";
    public string Pin { get; set; } = "";
    public double WeeklyHours { get; set; } = 40;
    public double VacationDays { get; set; } = 25;
    public bool IsAdmin { get; set; }
    public bool Active { get; set; } = true;
}

public class TimeEntry
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateTime ClockIn { get; set; }
    public DateTime? ClockOut { get; set; }
}

public class Absence
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string Type { get; set; } = "";
    public string Note { get; set; } = "";

    public int Workdays()
    {
        int count = 0;
        for (var d = From.Date; d <= To.Date; d = d.AddDays(1))
            if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                count++;
        return count;
    }
}
