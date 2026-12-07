namespace Zeiterfassung;

public class LoginForm : Form
{
    private readonly ListBox _list = new();
    private readonly TextBox _pin = new();
    private readonly Label _pinLabel = new();
    private readonly Button _btnLogin = new();
    private List<Employee> _employees = new();

    public MainForm? StartMain { get; private set; }

    public LoginForm()
    {
        Text = "Zeiterfassung – Anmeldung";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(360, 330);

        var lblTitle = new Label
        {
            Text = "Bitte Mitarbeiter auswählen",
            Location = new Point(20, 15),
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold)
        };

        _list.Location = new Point(20, 45);
        _list.Size = new Size(320, 160);

        _pinLabel.Text = "PIN:";
        _pinLabel.Location = new Point(20, 215);
        _pinLabel.AutoSize = true;
        _pinLabel.Visible = false;

        _pin.Location = new Point(60, 212);
        _pin.Width = 120;
        _pin.PasswordChar = '•';
        _pin.Visible = false;

        _btnLogin.Text = "Anmelden";
        _btnLogin.Location = new Point(20, 260);
        _btnLogin.Size = new Size(320, 40);

        Controls.Add(lblTitle);
        Controls.Add(_list);
        Controls.Add(_pinLabel);
        Controls.Add(_pin);
        Controls.Add(_btnLogin);

        AcceptButton = _btnLogin;
        _list.SelectedIndexChanged += OnSelected;
        _list.DoubleClick += (s, e) => TryLogin();
        _btnLogin.Click += (s, e) => TryLogin();

        Load += (s, e) => LoadEmployees();
    }

    private void LoadEmployees()
    {
        try
        {
            _employees = Repository.GetEmployees(includeInactive: false);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Datenbankfehler: " + ex.Message, "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _list.Items.Clear();
        foreach (var emp in _employees)
            _list.Items.Add(emp.Name);

        var auto = _employees.FirstOrDefault(x =>
            x.WindowsUsername.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase) &&
            x.Pin.Length == 0);
        if (auto != null)
        {
            OpenMain(auto);
            return;
        }

        var known = _employees.FirstOrDefault(x =>
            x.WindowsUsername.Equals(Environment.UserName, StringComparison.OrdinalIgnoreCase));
        if (known != null)
            _list.SelectedIndex = _employees.IndexOf(known);
        else if (_list.Items.Count == 1)
            _list.SelectedIndex = 0;
    }

    private void OnSelected(object? sender, EventArgs e)
    {
        var emp = Selected();
        bool needsPin = emp != null && emp.Pin.Length > 0;
        _pinLabel.Visible = needsPin;
        _pin.Visible = needsPin;
        if (needsPin) _pin.Focus();
    }

    private Employee? Selected()
    {
        int i = _list.SelectedIndex;
        return i >= 0 && i < _employees.Count ? _employees[i] : null;
    }

    private void TryLogin()
    {
        var emp = Selected();
        if (emp == null) return;

        if (emp.Pin.Length > 0 && _pin.Text != emp.Pin)
        {
            MessageBox.Show("Die PIN ist nicht korrekt.", "Zeiterfassung",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _pin.SelectAll();
            _pin.Focus();
            return;
        }
        OpenMain(emp);
    }

    private void OpenMain(Employee emp)
    {
        StartMain = new MainForm(emp);
        DialogResult = DialogResult.OK;
    }
}
