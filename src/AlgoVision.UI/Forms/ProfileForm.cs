using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.UI.Components;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.Forms;

internal sealed class ProfileForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly UserDto _user;
    private readonly TextEdit _txtEmail = new();
    private readonly TextEdit _txtDisplayName = new();
    private readonly TextEdit _txtCurrentPassword = new();
    private readonly TextEdit _txtNewPassword = new();

    public UserDto? UpdatedUser { get; private set; }

    public ProfileForm(IServiceProvider services, UserDto user)
    {
        _services = services;
        _user = user;
        Text = $"Profil Ayarları — {user.Username}";
        ClientSize = new Size(440, 284);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _txtEmail.Text = user.Email;
        _txtDisplayName.Text = user.DisplayName ?? user.Username;
        _txtCurrentPassword.Properties.UseSystemPasswordChar = true;
        _txtNewPassword.Properties.UseSystemPasswordChar = true;

        AddRow("E-posta", _txtEmail, 24);
        AddRow("Görünen ad", _txtDisplayName, 66);
        AddRow("Mevcut parola", _txtCurrentPassword, 122);
        AddRow("Yeni parola", _txtNewPassword, 164);

        var btnSave = new SimpleButton { Text = "Kaydet", Location = new Point(155, 224), Size = new Size(125, 36) }.AsPrimary(Glyph.Save);
        btnSave.Click += async (_, _) => await SaveAsync();
        var btnClose = new SimpleButton { Text = "İptal", Location = new Point(290, 224), Size = new Size(110, 36) };
        btnClose.Click += (_, _) => Close();
        Controls.AddRange(new Control[] { btnSave, btnClose });
    }

    private void AddRow(string label, TextEdit edit, int top)
    {
        var lbl = new LabelControl { Text = label, Location = new Point(24, top + 6) };
        edit.SetBounds(155, top, 245, 28);
        Controls.Add(lbl);
        Controls.Add(edit);
    }

    private async Task SaveAsync()
    {
        try
        {
            using var scope = _services.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthenticationService>();
            UpdatedUser = await auth.UpdateProfileAsync(_user.Id, _txtEmail.Text, _txtDisplayName.Text);
            if (!string.IsNullOrWhiteSpace(_txtNewPassword.Text))
            {
                await auth.ChangePasswordAsync(_user.Id, _txtCurrentPassword.Text, _txtNewPassword.Text);
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Profil Güncelleme", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
