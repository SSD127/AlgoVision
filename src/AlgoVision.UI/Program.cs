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
                $"Veritabanı başlatılırken bir hata oluştu:\n{ex.Message}\n\nUygulama bellek içi modda çalışmaya devam edecektir.",
                "AlgoVision - Veritabanı Uyarısı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        // 2. Launch Main Application Shell
        Application.Run(new MainForm());
    }
}
