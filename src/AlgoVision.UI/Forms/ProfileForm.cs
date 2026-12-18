using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;

namespace AlgoVision.UI.Forms;

internal sealed class ProfileForm : Form
{
    private readonly TextBox _email = new();
    private readonly TextBox _displayName = new();
    private readonly TextBox _currentPassword = new();
    private readonly TextBox _newPassword = new();
    private readonly UserDto _user;
    public UserDto? UpdatedUser { get; private set; }

    public ProfileForm(UserDto user)
    {
        _user = user;
        Text = "Profil Bilgileri";
        ClientSize = new Size(450, 365);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        var username = new Label { Text = $"Kullanıcı adı: {user.Username}", Location = new Point(25, 20), AutoSize = true };
        var emailLabel = new Label { Text = "E-posta", Location = new Point(25, 65), AutoSize = true };
        var nameLabel = new Label { Text = "Görünen ad", Location = new Point(25, 105), AutoSize = true };
        _email.SetBounds(130, 60, 270, 28);
        _email.Text = user.Email;
        _displayName.SetBounds(130, 100, 270, 28);
        _displayName.Text = user.DisplayName;
        var currentPasswordLabel = new Label { Text = "Mevcut parola", Location = new Point(25, 150), AutoSize = true };
        var newPasswordLabel = new Label { Text = "Yeni parola", Location = new Point(25, 190), AutoSize = true };
        _currentPassword.SetBounds(130, 145, 290, 28);
        _newPassword.SetBounds(130, 185, 290, 28);
        _currentPassword.UseSystemPasswordChar = _newPassword.UseSystemPasswordChar = true;
        var save = new Button { Text = "Bilgileri kaydet", Location = new Point(130, 240), Size = new Size(140, 34) };
        var changePassword = new Button { Text = "Parolayı değiştir", Location = new Point(280, 240), Size = new Size(140, 34) };
        var cancel = new Button { Text = "Kapat", Location = new Point(330, 300), Size = new Size(90, 34), DialogResult = DialogResult.Cancel };
        save.Click += async (_, _) => await SaveAsync();
        changePassword.Click += async (_, _) => await ChangePasswordAsync();
        Controls.AddRange(new Control[] { username, emailLabel, nameLabel, currentPasswordLabel, newPasswordLabel, _email, _displayName, _currentPassword, _newPassword, save, changePassword, cancel });
        CancelButton = cancel;
    }

    private async Task SaveAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            UpdatedUser = await new AuthenticationService(new UnitOfWork(context)).UpdateProfileAsync(_user.Id, _email.Text, _displayName.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Profil güncellenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private async Task ChangePasswordAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            await new AuthenticationService(new UnitOfWork(context)).ChangePasswordAsync(_user.Id, _currentPassword.Text, _newPassword.Text);
            _currentPassword.Clear();
            _newPassword.Clear();
            MessageBox.Show("Parolanız güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Parola değiştirilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
