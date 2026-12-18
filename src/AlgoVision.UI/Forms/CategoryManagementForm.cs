using AlgoVision.Business.Services;
using AlgoVision.Core.Entities;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;

namespace AlgoVision.UI.Forms;

internal sealed class CategoryManagementForm : Form
{
    private readonly ListBox _list = new() { Dock = DockStyle.Left, Width = 260, DisplayMember = nameof(AlgorithmCategory.Name) };
    private readonly TextBox _name = new();
    private readonly TextBox _description = new();
    private List<AlgorithmCategory> _categories = new();

    public CategoryManagementForm()
    {
        Text = "Kategori Yönetimi";
        ClientSize = new Size(660, 340);
        StartPosition = FormStartPosition.CenterParent;
        _name.SetBounds(290, 35, 340, 28);
        _description.SetBounds(290, 90, 340, 100);
        _description.Multiline = true;
        var lblName = new Label { Text = "Kategori adı", Location = new Point(290, 12), AutoSize = true };
        var lblDescription = new Label { Text = "Açıklama", Location = new Point(290, 67), AutoSize = true };
        var add = new Button { Text = "Yeni ekle", Location = new Point(290, 220), Size = new Size(100, 34) };
        var update = new Button { Text = "Seçileni güncelle", Location = new Point(398, 220), Size = new Size(125, 34) };
        var delete = new Button { Text = "Sil", Location = new Point(531, 220), Size = new Size(100, 34) };
        var close = new Button { Text = "Kapat", Location = new Point(531, 270), Size = new Size(100, 34) };
        add.Click += async (_, _) => await SaveAsync(null);
        update.Click += async (_, _) => await SaveAsync(_list.SelectedItem as AlgorithmCategory);
        delete.Click += async (_, _) => await DeleteAsync();
        close.Click += (_, _) => Close();
        _list.SelectedIndexChanged += (_, _) =>
        {
            if (_list.SelectedItem is not AlgorithmCategory category) return;
            _name.Text = category.Name;
            _description.Text = category.Description;
        };
        Controls.AddRange(new Control[] { _list, _name, _description, lblName, lblDescription, add, update, delete, close });
        Load += async (_, _) => await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        using var context = new AlgoVisionDbContext();
        _categories = (await new UnitOfWork(context).AlgorithmCategories.GetAllAsync()).ToList();
        _list.DataSource = null;
        _list.DataSource = _categories;
    }

    private async Task SaveAsync(AlgorithmCategory? selected)
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var service = new AlgorithmService(new UnitOfWork(context));
            if (selected == null) await service.AddCategoryAsync(_name.Text, _description.Text);
            else await service.UpdateCategoryAsync(selected.Id, _name.Text, _description.Text);
            await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Kategori kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private async Task DeleteAsync()
    {
        if (_list.SelectedItem is not AlgorithmCategory category) return;
        if (MessageBox.Show($"'{category.Name}' kategorisi silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            using var context = new AlgoVisionDbContext();
            await new AlgorithmService(new UnitOfWork(context)).DeleteCategoryAsync(category.Id);
            await RefreshAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Kategori silinemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
