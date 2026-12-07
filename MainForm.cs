namespace Zeiterfassung;

public class MainForm : Form
{
    private readonly Employee _me;

    private readonly Button _btnClock = new();
    private readonly Label _lblStatus = new();
    private readonly Label _lblUser = new();
    private readonly Label _lblClock = new();

    private readonly DataGridView _dgvToday = NewGrid();
    private readonly DataGridView _dgvAbs = NewGrid();
    private readonly DataGridView _dgvReport = NewGrid();
    private readonly DataGridView _dgvEmp = NewGrid();

    private readonly DateTimePicker _dtpMonth = new();
    private readonly ComboBox _cmbEmp = new();
    private readonly Label _lblSummary = new();
    private readonly Label _lblVacation = new();
    private readonly NumericUpDown _numPause = new();

    private readonly List<TimeEntry> _todayEntries = new();
    private readonly List<Absence> _absences = new();
    private readonly List<Employee> _reportEmployees = new();
    private readonly List<Employee> _employees = new();

    private readonly Timer _timer = new();

    public MainForm(Employee me)
    {
        _me = me;
        Text = "Zeiterfassung";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(900, 640);
        MinimumSize = new Size(760, 560);

        BuildHeader();
        BuildTabs();

        _timer.Interval = 30000;
        _timer.Tick += (s, e) => { RefreshClockLabel(); RefreshStatus(); };
        _timer.Start();

        Load += (s, e) => RefreshAll();
    }

    private static DataGridView NewGrid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            EditMode = DataGridViewEditMode.EditProgrammatically
        };
    }

    private static DataGridViewTextBoxColumn Col(string header, double fillWeight)
    {
        return new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            FillWeight = (float)fillWeight,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
    }

    private static Button Btn(string text, int x, int y, int w)
    {
        return new Button { Text = text, Location = new Point(x, y), Size = new Size(w, 28) };
    }

    private void BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 100 };

        _lblUser.Text = "Angemeldet: " + _me.Name + (_me.IsAdmin ? "  (Administrator)" : "");
        _lblUser.Location = new Point(16, 12);
        _lblUser.AutoSize = true;
        _lblUser.Font = new Font(Font, FontStyle.Bold);

        _lblClock.Location = new Point(16, 34);
        _lblClock.AutoSize = true;
        RefreshClockLabel();

        _btnClock.Text = "Kommen";
        _btnClock.Location = new Point(16, 8);
        _btnClock.Size = new Size(170, 80);
        _btnClock.Font = new Font(Font.FontFamily, 16, FontStyle.Bold);
        _btnClock.Click += (s, e) => ClockToggle();

        _lblStatus.Location = new Point(210, 34);
        _lblStatus.AutoSize = true;
        _lblStatus.Font = new Font(Font.FontFamily, 12);

        header.Controls.Add(_btnClock);
        header.Controls.Add(_lblStatus);
        header.Controls.Add(_lblUser);
        header.Controls.Add(_lblClock);
        Controls.Add(header);
    }

    private void RefreshClockLabel()
    {
        _lblClock.Text = DateTime.Now.ToString("dddd, dd.MM.yyyy  HH:mm");
    }

    private void BuildTabs()
    {
        _tabs.Dock = DockStyle.Fill;

        var tabToday = new TabPage("Heute");
        var topToday = new Panel { Dock = DockStyle.Top, Height = 40 };
        var btnEdit = Btn("Anpassen…", 12, 6, 110);
        var btnDelete = Btn("Löschen", 130, 6, 90);
        btnEdit.Click += (s, e) => EditEntry();
        btnDelete.Click += (s, e) => DeleteEntry();
        topToday.Controls.Add(btnEdit);
        topToday.Controls.Add(btnDelete);
        _dgvToday.Columns.Add(Col("Kommen", 25));
        _dgvToday.Columns.Add(Col("Gehen", 25));
        _dgvToday.Columns.Add(Col("Dauer (Std.)", 25));
        _dgvToday.Columns.Add(Col("Status", 25));
        tabToday.Controls.Add(_dgvToday);
        tabToday.Controls.Add(topToday);

        var tabAbs = new TabPage("Abwesenheiten");
        var topAbs = new Panel { Dock = DockStyle.Top, Height = 40 };
        var btnNewAbs = Btn("Neu…", 12, 6, 110);
        var btnDelAbs = Btn("Löschen", 130, 6, 90);
        btnNewAbs.Click += (s, e) => NewAbsence();
        btnDelAbs.Click += (s, e) => DeleteAbsence();
        topAbs.Controls.Add(btnNewAbs);
        topAbs.Controls.Add(btnDelAbs);
        _lblVacation.Dock = DockStyle.Bottom;
        _lblVacation.Height = 30;
        _lblVacation.TextAlign = ContentAlignment.MiddleLeft;
        _lblVacation.Padding = new Padding(12, 0, 0, 0);
        _dgvAbs.Columns.Add(Col("Von", 15));
        _dgvAbs.Columns.Add(Col("Bis", 15));
        _dgvAbs.Columns.Add(Col("Art", 15));
        _dgvAbs.Columns.Add(Col("Werktage", 12));
        _dgvAbs.Columns.Add(Col("Anmerkung", 43));
        tabAbs.Controls.Add(_dgvAbs);
        tabAbs.Controls.Add(topAbs);
        tabAbs.Controls.Add(_lblVacation);

        var tabReport = new TabPage("Auswertung");
        var topReport = new Panel { Dock = DockStyle.Top, Height = 40 };
        _dtpMonth.Location = new Point(12, 8);
        _dtpMonth.Width = 130;
        _dtpMonth.Format = DateTimePickerFormat.Custom;
        _dtpMonth.CustomFormat = "MMMM yyyy";
        _dtpMonth.ShowUpDown = true;
        _dtpMonth.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        _cmbEmp.Location = new Point(152, 8);
        _cmbEmp.Width = 200;
        _cmbEmp.DropDownStyle = ComboBoxStyle.DropDownList;
        var btnRefresh = Btn("Aktualisieren", 362, 6, 110);
        var btnCsv = Btn("CSV-Export…", 480, 6, 120);
        btnRefresh.Click += (s, e) => RefreshReport();
        btnCsv.Click += (s, e) => ExportCsv();
        topReport.Controls.Add(_dtpMonth);
        topReport.Controls.Add(_cmbEmp);
        topReport.Controls.Add(btnRefresh);
        topReport.Controls.Add(btnCsv);
        _lblSummary.Dock = DockStyle.Bottom;
        _lblSummary.Height = 76;
        _lblSummary.TextAlign = ContentAlignment.MiddleLeft;
        _lblSummary.Padding = new Padding(12, 0, 0, 0);
        _dgvReport.Columns.Add(Col("Datum", 16));
        _dgvReport.Columns.Add(Col("Wochentag", 16));
        _dgvReport.Columns.Add(Col("Art", 14));
        _dgvReport.Columns.Add(Col("Kommen", 13));
        _dgvReport.Columns.Add(Col("Gehen", 13));
        _dgvReport.Columns.Add(Col("Stunden", 12));
        tabReport.Controls.Add(_dgvReport);
        tabReport.Controls.Add(topReport);
        tabReport.Controls.Add(_lblSummary);

        _tabs.TabPages.Add(tabToday);
        _tabs.TabPages.Add(tabAbs);
        _tabs.TabPages.Add(tabReport);

        if (_me.IsAdmin)
        {
            var tabAdmin = new TabPage("Verwaltung");
            var topAdmin = new Panel { Dock = DockStyle.Top, Height = 40 };
            var btnNewEmp = Btn("Neu…", 12, 6, 90);
            var btnEditEmp = Btn("Bearbeiten…", 110, 6, 110);
            var btnDelEmp = Btn("Löschen", 228, 6, 90);
            btnNewEmp.Click += (s, e) => EditEmployee(null);
            btnEditEmp.Click += (s, e) => EditEmployee(SelectedEmployee());
            btnDelEmp.Click += (s, e) => DeleteEmployee();
            topAdmin.Controls.Add(btnNewEmp);
            topAdmin.Controls.Add(btnEditEmp);
            topAdmin.Controls.Add(btnDelEmp);

            var settings = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            var lblPause = new Label
            {
                Text = "Tägliche Pausenabzug pro Tag (Minuten, 0 = aus):",
                Location = new Point(12, 12),
                AutoSize = true
            };
            _numPause.Location = new Point(300, 9);
            _numPause.Width = 60;
            _numPause.Minimum = 0;
            _numPause.Maximum = 240;
            var btnSavePause = Btn("Übernehmen", 370, 7, 110);
            btnSavePause.Click += (s, e) => SavePause();
            settings.Controls.Add(lblPause);
            settings.Controls.Add(_numPause);
            settings.Controls.Add(btnSavePause);

            _dgvEmp.Columns.Add(Col("Name", 25));
            _dgvEmp.Columns.Add(Col("Windows-Benutzer", 20));
            _dgvEmp.Columns.Add(Col("Wochenstunden", 14));
            _dgvEmp.Columns.Add(Col("Urlaubstage", 13));
            _dgvEmp.Columns.Add(Col("Admin", 8));
            _dgvEmp.Columns.Add(Col("Aktiv", 8));
            tabAdmin.Controls.Add(_dgvEmp);
            tabAdmin.Controls.Add(topAdmin);
            tabAdmin.Controls.Add(settings);
            _tabs.TabPages.Add(tabAdmin);
        }

        Controls.Add(_tabs);
        _tabs.BringToFront();
    }

    private void RefreshAll()
    {
        RefreshStatus();
        RefreshToday();
        RefreshAbsences();
        LoadReportEmployees();
        RefreshReport();
        if (_me.IsAdmin)
        {
            RefreshEmployees();
            _numPause.Value = Repository.GetPauseMinutes();
        }
    }

    private void ClockToggle()
    {
        try
        {
            var open = Repository.GetOpenEntry(_me.Id);
            if (open == null)
                Repository.ClockIn(_me.Id);
            else
                Repository.ClockOut(open.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshStatus();
        RefreshToday();
    }

    private void RefreshStatus()
    {
        try
        {
            var open = Repository.GetOpenEntry(_me.Id);
            if (open == null)
            {
                _btnClock.Text = "Kommen";
                _btnClock.BackColor = Color.FromArgb(0xCC, 0xFF, 0xCC);
                _lblStatus.Text = "Nicht anwesend.";
            }
            else
            {
                _btnClock.Text = "Gehen";
                _btnClock.BackColor = Color.FromArgb(0xFF, 0xCC, 0xCC);
                var mins = (int)(DateTime.Now - open.ClockIn).TotalMinutes;
                _lblStatus.Text = $"Anwesend seit {open.ClockIn:HH:mm}  ({mins / 60:d2}:{mins % 60:d2} Std.)";
            }
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "Datenbankfehler: " + ex.Message;
        }
    }

    private void RefreshToday()
    {
        try
        {
            _todayEntries.Clear();
            _dgvToday.Rows.Clear();
            var today = DateTime.Today;
            _todayEntries.AddRange(Repository.GetEntries(_me.Id, today, today));
            var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
            foreach (var e in _todayEntries)
            {
                string dauer = e.ClockOut.HasValue
                    ? (e.ClockOut.Value - e.ClockIn).TotalHours.ToString("0.00", de)
                    : (DateTime.Now - e.ClockIn).TotalHours.ToString("0.00", de) + " (offen)";
                _dgvToday.Rows.Add(
                    e.ClockIn.ToString("HH:mm"),
                    e.ClockOut.HasValue ? e.ClockOut.Value.ToString("HH:mm") : "–",
                    dauer,
                    e.ClockOut.HasValue ? "beendet" : "läuft");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void EditEntry()
    {
        int i = _dgvToday.SelectedRows.Count > 0 ? _dgvToday.SelectedRows[0].Index : -1;
        if (i < 0 || i >= _todayEntries.Count) return;
        var entry = _todayEntries[i];
        using var dlg = new EntryDialog(entry);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Repository.UpdateEntry(entry.Id, entry.ClockIn, (DateTime?)dlg.Tag);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshToday();
        RefreshStatus();
    }

    private void DeleteEntry()
    {
        int i = _dgvToday.SelectedRows.Count > 0 ? _dgvToday.SelectedRows[0].Index : -1;
        if (i < 0 || i >= _todayEntries.Count) return;
        if (MessageBox.Show("Diesen Zeiteintrag wirklich löschen?", "Zeiterfassung",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            Repository.DeleteEntry(_todayEntries[i].Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshToday();
        RefreshStatus();
    }

    private void RefreshAbsences()
    {
        try
        {
            _absences.Clear();
            _dgvAbs.Rows.Clear();
            int year = DateTime.Today.Year;
            _absences.AddRange(Repository.GetAbsences(_me.Id, year));
            var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
            double taken = 0;
            foreach (var a in _absences)
            {
                _dgvAbs.Rows.Add(
                    a.From.ToString("dd.MM.yyyy"),
                    a.To.ToString("dd.MM.yyyy"),
                    a.Type,
                    a.Workdays().ToString(),
                    a.Note);
                if (a.Type == "Urlaub") taken += a.Workdays();
            }
            _lblVacation.Text = $"Urlaub {year}:  Kontingent {_me.VacationDays:0.#} Tage   |   genommen: {taken:0.#}   |   übrig: {Math.Max(0, _me.VacationDays - taken):0.#}";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void NewAbsence()
    {
        using var dlg = new AbsenceDialog();
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Tag is not Absence a) return;
        a.EmployeeId = _me.Id;
        try
        {
            if (Repository.AbsenceOverlaps(_me.Id, a.From, a.To, 0))
            {
                MessageBox.Show("Für diesen Zeitraum existiert bereits eine Abwesenheit.", "Zeiterfassung",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Repository.AddAbsence(a);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshAbsences();
    }

    private void DeleteAbsence()
    {
        int i = _dgvAbs.SelectedRows.Count > 0 ? _dgvAbs.SelectedRows[0].Index : -1;
        if (i < 0 || i >= _absences.Count) return;
        if (MessageBox.Show("Diese Abwesenheit wirklich löschen?", "Zeiterfassung",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            Repository.DeleteAbsence(_absences[i].Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshAbsences();
    }

    private void LoadReportEmployees()
    {
        try
        {
            _reportEmployees.Clear();
            _cmbEmp.Items.Clear();
            if (_me.IsAdmin)
                _reportEmployees.AddRange(Repository.GetEmployees(includeInactive: true));
            else
                _reportEmployees.Add(_me);
            foreach (var e in _reportEmployees)
                _cmbEmp.Items.Add(e.Name);
            int idx = _reportEmployees.FindIndex(x => x.Id == _me.Id);
            _cmbEmp.SelectedIndex = idx >= 0 ? idx : 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Employee? SelectedReportEmployee()
    {
        int i = _cmbEmp.SelectedIndex;
        return i >= 0 && i < _reportEmployees.Count ? _reportEmployees[i] : null;
    }

    private void RefreshReport()
    {
        var emp = SelectedReportEmployee();
        if (emp == null) return;
        try
        {
            var month = _dtpMonth.Value;
            var report = Reporting.BuildMonth(emp.Id, month.Year, month.Month, emp.WeeklyHours, Repository.GetPauseMinutes());
            var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
            _dgvReport.Rows.Clear();
            foreach (var d in report.Days)
            {
                if (d.Art == "Wochenende" && d.Kommen.Length == 0) continue;
                if (d.Art.Length == 0 && d.Stunden == 0 && d.Kommen.Length == 0) continue;
                _dgvReport.Rows.Add(
                    d.Date.ToString("dd.MM.yyyy"),
                    d.Date.ToString("dddd", de),
                    string.IsNullOrEmpty(d.Art) ? "frei" : d.Art,
                    d.Kommen,
                    d.Gehen,
                    d.Stunden > 0 ? d.Stunden.ToString("0.00", de) : "");
            }
            _lblSummary.Text =
                $"Summe Arbeitsstunden: {report.IstStunden:0.00}\n" +
                $"Urlaubstage: {report.Urlaubstage:0.#}    Kranktage: {report.Kranktage:0.#}\n" +
                $"Soll (verbleibende Arbeitstage × {emp.WeeklyHours / 5:0.0} Std.): {report.SollReststunden:0.00}    " +
                $"Differenz: {report.Differenz:+0.00;-0.00;0.00}";
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportCsv()
    {
        var emp = SelectedReportEmployee();
        if (emp == null) return;
        using var dlg = new SaveFileDialog
        {
            Filter = "CSV-Datei (*.csv)|*.csv",
            FileName = $"Zeiten_{emp.Name}_{_dtpMonth.Value:yyyy-MM}.csv".Replace(" ", "_")
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Reporting.ExportCsv(dlg.FileName, emp.Id, emp.Name, _dtpMonth.Value.Year, _dtpMonth.Value.Month);
            MessageBox.Show("Export abgeschlossen:\n" + dlg.FileName, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Export fehlgeschlagen:\n" + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Employee? SelectedEmployee()
    {
        int i = _dgvEmp.SelectedRows.Count > 0 ? _dgvEmp.SelectedRows[0].Index : -1;
        return i >= 0 && i < _employees.Count ? _employees[i] : null;
    }

    private void RefreshEmployees()
    {
        try
        {
            _employees.Clear();
            _dgvEmp.Rows.Clear();
            _employees.AddRange(Repository.GetEmployees(includeInactive: true));
            foreach (var e in _employees)
            {
                _dgvEmp.Rows.Add(
                    e.Name,
                    e.WindowsUsername,
                    e.WeeklyHours.ToString("0.#"),
                    e.VacationDays.ToString("0.#"),
                    e.IsAdmin ? "Ja" : "",
                    e.Active ? "Ja" : "Nein");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void EditEmployee(Employee? existing)
    {
        var emp = existing ?? new Employee();
        using var dlg = new EmployeeDialog(emp);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Repository.SaveEmployee(emp);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshEmployees();
        LoadReportEmployees();
    }

    private void DeleteEmployee()
    {
        var emp = SelectedEmployee();
        if (emp == null) return;
        if (emp.Id == _me.Id)
        {
            MessageBox.Show("Der eigene Benutzer kann nicht gelöscht werden.", "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(
                $"„{emp.Name}“ wirklich löschen?\nAlle Zeit- und Abwesenheitsdaten dieses Mitarbeiters werden mitgelöscht.",
                "Zeiterfassung", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            Repository.DeleteEmployee(emp.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        RefreshEmployees();
        LoadReportEmployees();
    }

    private void SavePause()
    {
        try
        {
            Repository.SetPauseMinutes((int)_numPause.Value);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
