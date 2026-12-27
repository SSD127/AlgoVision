using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.UI.Components;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.Forms;

internal sealed class LoginForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly TextEdit _username = new();
    private readonly TextEdit _email = new();
    private readonly TextEdit _displayName = new();
    private readonly TextEdit _password = new();
    private readonly LabelControl _emailLabel = new();
    private readonly LabelControl _displayNameLabel = new();
    private readonly LabelControl _passwordLabel = new();
    private readonly SimpleButton _submit = new();
    private readonly SimpleButton _switchMode = new();
    private bool _registerMode;

    public UserDto? SignedInUser { get; private set; }

    public LoginForm(IServiceProvider services)
    {
        _services = services;
        Text = "AlgoVision — Kullanıcı Girişi";
        ClientSize = new Size(440, 355);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        var title = Centered("AlgoVision", 16, 46, new Font("Segoe UI Semibold", 19f), Theme.Accent);
        var subtitle = Centered("Yazılım mühendisliği öğrenme, analiz ve tasarım platformu", 62, 22, new Font("Segoe UI", 9f), Theme.TextMuted);

        AddField("Kullanıcı adı", _username, 104);
        AddField("E-posta", _email, 146, _emailLabel);
        AddField("Görünen ad", _displayName, 188, _displayNameLabel);
        AddField("Parola", _password, 230, _passwordLabel);
        _password.Properties.UseSystemPasswordChar = true;

        _submit.Text = "Giriş Yap";
        _submit.AsPrimary(Glyph.User).SetBounds(36, 282, 177, 38);
        _submit.Click += async (_, _) => await SubmitAsync();

        _switchMode.Text = "Hesap Oluştur";
        _switchMode.SetBounds(223, 282, 177, 38);
        _switchMode.Click += (_, _) => SetMode(!_registerMode);

        Controls.AddRange(new Control[] { title, subtitle, _submit, _switchMode });
        AcceptButton = _submit;
        SetMode(false);
    }

    private LabelControl Centered(string text, int top, int height, Font font, Color color)
    {
        var label = new LabelControl { Text = text, AutoSizeMode = LabelAutoSizeMode.None, Bounds = new Rectangle(0, top, ClientSize.Width, height) };
        label.Appearance.Font = font;
        label.Appearance.ForeColor = color;
        label.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        return label;
    }

    private void AddField(string captionText, TextEdit edit, int top, LabelControl? existing = null)
    {
        var label = existing ?? new LabelControl();
        label.Text = captionText;
        label.SetBounds(36, top + 6, 110, 20);
        edit.SetBounds(155, top, 245, 28);
        Controls.Add(label);
        Controls.Add(edit);
    }

    private void SetMode(bool register)
    {
        _registerMode = register;
        _emailLabel.Visible = _email.Visible = register;
        _displayNameLabel.Visible = _displayName.Visible = register;
        _submit.Text = register ? "Kaydı Tamamla" : "Giriş Yap";
        _switchMode.Text = register ? "Girişe Dön" : "Hesap Oluştur";
        _password.Top = register ? 230 : 146;
        _passwordLabel.Top = _password.Top + 6;
        _submit.Top = _switchMode.Top = _password.Top + 54;
        ClientSize = new Size(440, _submit.Bottom + 28);
    }

    private async Task SubmitAsync()
    {
        _submit.Enabled = false;
        try
        {
            using var scope = _services.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthenticationService>();
            SignedInUser = _registerMode
                ? await auth.RegisterAsync(new UserRegisterDto(_username.Text, _email.Text, _password.Text, _displayName.Text))
                : await auth.LoginAsync(_username.Text, _password.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Hesap İşlemi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _submit.Enabled = true;
        }
    }
}
