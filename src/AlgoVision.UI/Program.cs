using AlgoVision.DataAccess.Context;
using AlgoVision.UI.Forms;

namespace AlgoVision.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // 1. Initialize SQLite Database & Seed initial categories & algorithms
        try
        {
            using var context = new AlgoVisionDbContext();
            DbInitializer.InitializeAsync(context).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Veritabanı başlatılamadı:\n{ex.Message}\n\nAlgoVision kullanıcı verileri için SQLite gerektirdiğinden uygulama kapatılacak.",
                "AlgoVision - Veritabanı Uyarısı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        using var login = new LoginForm();
        if (login.ShowDialog() != DialogResult.OK || login.SignedInUser == null)
            return;

        // 2. Launch Main Application Shell
        Application.Run(new MainForm(login.SignedInUser));
    }
}
