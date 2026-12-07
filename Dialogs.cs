namespace Zeiterfassung;

public class EmployeeDialog : Form
{
    private readonly TextBox _name = new();
    private readonly TextBox _windowsUser = new();
    private readonly TextBox _pin = new();
    private readonly NumericUpDown _hours = new();
    private readonly NumericUpDown _vacation = new();
    private readonly CheckBox _admin = new();
    private readonly CheckBox _active = new();
    private readonly Button _ok = new();
    private readonly Button _cancel = new();

    public EmployeeDialog(Employee emp)
    {
        Text = emp.Id == 0 ? "Mitarbeiter anlegen" : "Mitarbeiter bearbeiten";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(380, 300);

        AddLabel("Name:", 20, 20);
        _name.Location = new Point(140, 17);
        _name.Width = 210;
        _name.Text = emp.Name;

        AddLabel("Windows-Benutzer\n(optional):", 20, 48);
        _windowsUser.Location = new Point(140, 55);
        _windowsUser.Width = 210;
        _windowsUser.Text = emp.WindowsUsername;

        AddLabel("PIN (optional):", 20, 95);
        _pin.Location = new Point(140, 92);
        _pin.Width = 120;
        _pin.PasswordChar = '•';
        _pin.MaxLength = 8;
        _pin.Text = emp.Pin;

        AddLabel("Wochenstunden:", 20, 130);
        _hours.Location = new Point(140, 127);
        _hours.Minimum = 0;
        _hours.Maximum = 80;
        _hours.DecimalPlaces = 1;
        _hours.Increment = 0.5m;
        _hours.Value = (decimal)emp.WeeklyHours;

        AddLabel("Urlaubstage/Jahr:", 20, 165);
        _vacation.Location = new Point(140, 162);
        _vacation.Minimum = 0;
        _vacation.Maximum = 365;
        _vacation.DecimalPlaces = 1;
        _vacation.Value = (decimal)emp.VacationDays;

        _admin.Text = "Administrator";
        _admin.Location = new Point(140, 197);
        _admin.AutoSize = true;
        _admin.Checked = emp.IsAdmin;

        _active.Text = "Aktiv";
        _active.Location = new Point(260, 197);
        _active.AutoSize = true;
        _active.Checked = emp.Active;

        _ok.Text = "Speichern";
        _ok.Location = new Point(190, 250);
        _ok.Size = new Size(90, 30);

        _cancel.Text = "Abbrechen";
        _cancel.Location = new Point(290, 250);
        _cancel.Size = new Size(70, 30);
        _cancel.DialogResult = DialogResult.Cancel;

        Controls.AddRange(new Control[]
        {
            _name, _windowsUser, _pin, _hours, _vacation, _admin, _active, _ok, _cancel
        });

        AcceptButton = _ok;
        CancelButton = _cancel;
        _ok.Click += (s, e) => OnOk(emp);
    }

    private void AddLabel(string text, int x, int y)
    {
        var lbl = new Label { Text = text, Location = new Point(x, y), AutoSize = true };
        if (text.Contains('\n')) lbl.Height = 32;
        Controls.Add(lbl);
    }

    private void OnOk(Employee emp)
    {
        if (_name.Text.Trim().Length == 0)
        {
            MessageBox.Show("Bitte einen Namen eingeben.", "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        emp.Name = _name.Text.Trim();
        emp.WindowsUsername = _windowsUser.Text.Trim();
        emp.Pin = _pin.Text.Trim();
        emp.WeeklyHours = (double)_hours.Value;
        emp.VacationDays = (double)_vacation.Value;
        emp.IsAdmin = _admin.Checked;
        emp.Active = _active.Checked;
        DialogResult = DialogResult.OK;
    }
}

public class AbsenceDialog : Form
{
    private readonly DateTimePicker _from = new();
    private readonly DateTimePicker _to = new();
    private readonly ComboBox _type = new();
    private readonly TextBox _note = new();
    private readonly Button _ok = new();
    private readonly Button _cancel = new();

    public AbsenceDialog()
    {
        Text = "Neue Abwesenheit";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(340, 210);

        var lblFrom = new Label { Text = "Von:", Location = new Point(20, 23), AutoSize = true };
        _from.Location = new Point(110, 20);
        _from.Format = DateTimePickerFormat.Custom;
        _from.CustomFormat = "dd.MM.yyyy";

        var lblTo = new Label { Text = "Bis:", Location = new Point(20, 58), AutoSize = true };
        _to.Location = new Point(110, 55);
        _to.Format = DateTimePickerFormat.Custom;
        _to.CustomFormat = "dd.MM.yyyy";

        var lblType = new Label { Text = "Art:", Location = new Point(20, 93), AutoSize = true };
        _type.Location = new Point(110, 90);
        _type.Width = 150;
        _type.DropDownStyle = ComboBoxStyle.DropDownList;
        _type.Items.AddRange(new object[] { "Urlaub", "Krank" });
        _type.SelectedIndex = 0;

        var lblNote = new Label { Text = "Anmerkung:", Location = new Point(20, 128), AutoSize = true };
        _note.Location = new Point(110, 125);
        _note.Width = 200;

        _ok.Text = "Speichern";
        _ok.Location = new Point(160, 165);
        _ok.Size = new Size(90, 30);

        _cancel.Text = "Abbrechen";
        _cancel.Location = new Point(260, 165);
        _cancel.Size = new Size(70, 30);
        _cancel.DialogResult = DialogResult.Cancel;

        Controls.AddRange(new Control[] { lblFrom, _from, lblTo, _to, lblType, _type, lblNote, _note, _ok, _cancel });

        AcceptButton = _ok;
        CancelButton = _cancel;
        _ok.Click += OnOk;
    }

    private void OnOk(object? sender, EventArgs e)
    {
        if (_to.Value.Date < _from.Value.Date)
        {
            MessageBox.Show("„Bis“ liegt vor „Von“.", "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        Tag = new Absence
        {
            From = _from.Value.Date,
            To = _to.Value.Date,
            Type = (string)_type.SelectedItem!,
            Note = _note.Text.Trim()
        };
        DialogResult = DialogResult.OK;
    }
}

public class EntryDialog : Form
{
    private readonly DateTimePicker _in = new();
    private readonly DateTimePicker _out = new();
    private readonly CheckBox _open = new();
    private readonly Button _ok = new();
    private readonly Button _cancel = new();

    public EntryDialog(TimeEntry entry)
    {
        Text = "Zeiteintrag anpassen";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(360, 160);

        var lblIn = new Label { Text = "Kommen:", Location = new Point(20, 23), AutoSize = true };
        _in.Location = new Point(120, 20);
        _in.Format = DateTimePickerFormat.Custom;
        _in.CustomFormat = "dd.MM.yyyy  HH:mm";
        _in.ShowUpDown = true;
        _in.Value = entry.ClockIn;

        var lblOut = new Label { Text = "Gehen:", Location = new Point(20, 58), AutoSize = true };
        _out.Location = new Point(120, 55);
        _out.Format = DateTimePickerFormat.Custom;
        _out.CustomFormat = "dd.MM.yyyy  HH:mm";
        _out.ShowUpDown = true;
        _out.Value = entry.ClockOut ?? DateTime.Now;

        _open.Text = "noch offen";
        _open.Location = new Point(120, 88);
        _open.AutoSize = true;
        _open.Checked = !entry.ClockOut.HasValue;
        _open.CheckedChanged += (s, e) => _out.Enabled = !_open.Checked;

        _ok.Text = "Speichern";
        _ok.Location = new Point(180, 120);
        _ok.Size = new Size(90, 30);

        _cancel.Text = "Abbrechen";
        _cancel.Location = new Point(280, 120);
        _cancel.Size = new Size(70, 30);
        _cancel.DialogResult = DialogResult.Cancel;

        Controls.AddRange(new Control[] { lblIn, _in, lblOut, _out, _open, _ok, _cancel });

        AcceptButton = _ok;
        CancelButton = _cancel;

        _ok.Click += (s, e) =>
        {
            DateTime? outValue = _open.Checked ? null : _out.Value;
            if (outValue.HasValue && outValue.Value <= _in.Value)
            {
                MessageBox.Show("„Gehen“ muss nach „Kommen“ liegen.", "Zeiterfassung",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Tag = outValue;
            DialogResult = DialogResult.OK;
        };
    }
}
