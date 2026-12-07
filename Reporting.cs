using System.Globalization;
using System.Text;

namespace Zeiterfassung;

public class DayRow
{
    public DateTime Date { get; set; }
    public string Art { get; set; } = "";
    public string Kommen { get; set; } = "";
    public string Gehen { get; set; } = "";
    public double Stunden { get; set; }
    public bool IsOpen { get; set; }
}

public class MonthReport
{
    public List<DayRow> Days { get; set; } = new();
    public double IstStunden { get; set; }
    public double Urlaubstage { get; set; }
    public double Kranktage { get; set; }
    public double SollReststunden { get; set; }
    public double Differenz { get; set; }
}

public static class Reporting
{
    public static MonthReport BuildMonth(int employeeId, int year, int month, double weeklyHours, int pauseMinutes)
    {
        var report = new MonthReport();
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);

        var entries = Repository.GetEntries(employeeId, from, to);
        var absences = Repository.GetAbsences(employeeId, year);

        var workdays = 0.0;

        for (var d = from; d <= to; d = d.AddDays(1))
        {
            var row = new DayRow { Date = d };
            var dayEntries = entries.Where(e => e.ClockIn.Date == d.Date).ToList();
            var absence = absences.FirstOrDefault(a => d.Date >= a.From.Date && d.Date <= a.To.Date);

            if (dayEntries.Count > 0)
            {
                row.Art = "Arbeit";
                row.Kommen = dayEntries[0].ClockIn.ToString("HH:mm");
                var last = dayEntries[^1];
                row.Gehen = last.ClockOut.HasValue ? last.ClockOut.Value.ToString("HH:mm") : "offen";
                row.IsOpen = !last.ClockOut.HasValue;

                double total = 0;
                foreach (var e in dayEntries)
                {
                    if (e.ClockOut.HasValue)
                        total += (e.ClockOut.Value - e.ClockIn).TotalHours;
                    else if (d.Date == DateTime.Today)
                        total += (DateTime.Now - e.ClockIn).TotalHours;
                }
                if (pauseMinutes > 0 && total > 0)
                    total = Math.Max(0, total - pauseMinutes / 60.0);
                row.Stunden = Math.Round(total, 2);
                report.IstStunden += total;
            }
            else if (absence != null)
            {
                row.Art = absence.Type;
                if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                {
                    if (absence.Type == "Urlaub") report.Urlaubstage += 1;
                    else if (absence.Type == "Krank") report.Kranktage += 1;
                }
            }
            else if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
            {
                row.Art = "Wochenende";
            }

            if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                workdays += 1;

            report.Days.Add(row);
        }

        double dailyHours = weeklyHours / 5.0;
        report.SollReststunden = Math.Round(Math.Max(0, workdays - report.Urlaubstage - report.Kranktage) * dailyHours, 2);
        report.IstStunden = Math.Round(report.IstStunden, 2);
        report.Differenz = Math.Round(report.IstStunden - report.SollReststunden, 2);
        return report;
    }

    public static void ExportCsv(string filePath, int employeeId, string employeeLabel, int year, int month)
    {
        var emp = Repository.GetEmployeeById(employeeId);
        var report = BuildMonth(employeeId, year, month, emp?.WeeklyHours ?? 40, Repository.GetPauseMinutes());
        var de = CultureInfo.GetCultureInfo("de-DE");
        var sb = new StringBuilder();
        sb.AppendLine("Mitarbeiter;Datum;Wochentag;Art;Kommen;Gehen;Stunden");
        foreach (var d in report.Days)
        {
            if (d.Art == "Wochenende" && d.Kommen.Length == 0) continue;
            sb.AppendLine(string.Join(";",
                Csv(employeeLabel),
                d.Date.ToString("dd.MM.yyyy", de),
                d.Date.ToString("dddd", de),
                Csv(string.IsNullOrEmpty(d.Art) ? "frei" : d.Art),
                d.Kommen,
                d.Gehen,
                d.Stunden.ToString("0.00", de)));
        }
        sb.AppendLine();
        sb.AppendLine($"Summe Arbeitsstunden;{report.IstStunden.ToString("0.00", de)}");
        sb.AppendLine($"Urlaubstage;{report.Urlaubstage.ToString("0.0", de)}");
        sb.AppendLine($"Kranktage;{report.Kranktage.ToString("0.0", de)}");
        sb.AppendLine($"Soll (Rest) Stunden;{report.SollReststunden.ToString("0.00", de)}");
        sb.AppendLine($"Differenz Stunden;{report.Differenz.ToString("0.00", de)}");
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
    }

    private static string Csv(string s)
    {
        if (s.Contains(';') || s.Contains('"') || s.Contains('\n'))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }
}
