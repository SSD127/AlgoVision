using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;

namespace AlgoVision.UI.Forms;

internal sealed class LoginForm : Form
{
    private readonly TextBox _username = new();
    private readonly TextBox _email = new();
    private readonly TextBox _displayName = new();
    private readonly TextBox _password = new();
    private readonly Label _emailLabel = new();
    private readonly Label _displayNameLabel = new();
    private readonly Button _submit = new();
    private readonly Button _switchMode = new();
    private bool _registerMode;

    public UserDto? SignedInUser { get; private set; }

    public LoginForm()
    {
        Text = "AlgoVision - Kullanıcı Girişi";
        ClientSize = new Size(420, 360);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 24, 37);

        var title = new Label { Text = "⚡ ALGOVISION", ForeColor = Color.FromArgb(108, 92, 231), Font = new Font("Segoe UI", 18, FontStyle.Bold), AutoSize = true, Location = new Point(115, 20) };
        AddField("Kullanıcı adı", _username, 85);
        AddField("E-posta", _email, 135, _emailLabel);
        AddField("Görünen ad", _displayName, 185, _displayNameLabel);
        AddField("Parola", _password, 235);
        _password.UseSystemPasswordChar = true;
        _submit.Text = "Giriş Yap";
        _submit.SetBounds(35, 295, 165, 38);
        _submit.Click += async (_, _) => await SubmitAsync();
        _switchMode.Text = "Hesap oluştur";
        _switchMode.SetBounds(215, 295, 170, 38);
        _switchMode.Click += (_, _) => SetMode(!_registerMode);
        Controls.AddRange(new Control[] { title, _submit, _switchMode });
        AcceptButton = _submit;
        SetMode(false);
    }

    private void AddField(string label, TextBox box, int top, Label? existing = null)
    {
        var caption = existing ?? new Label();
        caption.Text = label;
        caption.ForeColor = Color.White;
        caption.SetBounds(35, top, 125, 26);
        box.SetBounds(165, top - 2, 220, 28);
        Controls.Add(caption);
        Controls.Add(box);
    }

    private void SetMode(bool register)
    {
        _registerMode = register;
        _emailLabel.Visible = _email.Visible = register;
        _displayNameLabel.Visible = _displayName.Visible = register;
        _submit.Text = register ? "Hesap Oluştur" : "Giriş Yap";
        _switchMode.Text = register ? "Giriş ekranına dön" : "Hesap oluştur";
        ClientSize = new Size(420, register ? 410 : 360);
        _submit.Top = _switchMode.Top = register ? 345 : 295;
    }

    private async Task SubmitAsync()
    {
        _submit.Enabled = false;
        try
        {
            using var context = new AlgoVisionDbContext();
            var service = new AuthenticationService(new UnitOfWork(context));
            SignedInUser = _registerMode
                ? await service.RegisterAsync(new UserRegisterDto(_username.Text, _email.Text, _password.Text, _displayName.Text))
                : await service.LoginAsync(_username.Text, _password.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Hesap işlemi başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { _submit.Enabled = true; }
    }
}
