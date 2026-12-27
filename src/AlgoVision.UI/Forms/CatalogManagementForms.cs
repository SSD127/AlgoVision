using AlgoVision.UI.Components;
using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.Forms;

internal sealed class AlgorithmEditForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly AlgorithmDto? _existing;
    private readonly ComboBoxEdit _cboCategory = new();
    private readonly ComboBoxEdit _cboType = new();
    private readonly TextEdit _txtName = new();
    private readonly TextEdit _txtBest = new();
    private readonly TextEdit _txtAvg = new();
    private readonly TextEdit _txtWorst = new();
    private readonly TextEdit _txtSpace = new();
    private readonly MemoEdit _txtDescription = new();
    private readonly MemoEdit _txtPseudocode = new();
    private List<AlgorithmCategory> _categories = new();

    public AlgorithmEditForm(IServiceProvider services, AlgorithmDto? existing = null)
    {
        _services = services;
        _existing = existing;
        Text = existing == null ? "Yeni Algoritma Ekle" : $"Algoritma Düzenle — {existing.Name}";
        ClientSize = new Size(560, 510);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _cboCategory.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboType.Properties.Items.AddRange(Enum.GetValues<AlgorithmType>().Cast<object>().ToArray());
        _cboType.SelectedIndex = 0;

        AddField("Kategori", _cboCategory, 18);
        AddField("Algoritma türü", _cboType, 54);
        AddField("Ad", _txtName, 90);
        AddField("En iyi (Ω)", _txtBest, 126);
        AddField("Ortalama (Θ)", _txtAvg, 162);
        AddField("En kötü (O)", _txtWorst, 198);
        AddField("Bellek", _txtSpace, 234);

        var lblDesc = new LabelControl { Text = "Açıklama", Location = new Point(22, 276) };
        _txtDescription.SetBounds(145, 270, 385, 65);
        var lblCode = new LabelControl { Text = "Sözde kod", Location = new Point(22, 348) };
        _txtPseudocode.SetBounds(145, 344, 385, 100);

        var btnSave = new SimpleButton { Text = "Kaydet", Location = new Point(300, 458), Size = new Size(115, 36) }.AsPrimary(Glyph.Save);
        btnSave.Click += async (_, _) => await SaveAsync();
        var btnCancel = new SimpleButton { Text = "İptal", Location = new Point(425, 458), Size = new Size(105, 36) };
        btnCancel.Click += (_, _) => Close();

        Controls.AddRange(new Control[] { lblDesc, _txtDescription, lblCode, _txtPseudocode, btnSave, btnCancel });
        Load += async (_, _) => await LoadCategoriesAsync();
    }

    private void AddField(string label, Control ctrl, int top)
    {
        Controls.Add(new LabelControl { Text = label, Location = new Point(22, top + 6) });
        ctrl.SetBounds(145, top, 385, 28);
        Controls.Add(ctrl);
    }

    private async Task LoadCategoriesAsync()
    {
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
        _categories = (await svc.GetAllCategoriesAsync()).ToList();
        _cboCategory.Properties.Items.Clear();
        foreach (var c in _categories) _cboCategory.Properties.Items.Add(c.Name);
        if (_categories.Count > 0) _cboCategory.SelectedIndex = 0;

        if (_existing != null)
        {
            var catIdx = _categories.FindIndex(c => c.Id == _existing.CategoryId);
            if (catIdx >= 0) _cboCategory.SelectedIndex = catIdx;
            _cboType.SelectedItem = _existing.Type;
            _txtName.Text = _existing.Name;
            _txtBest.Text = _existing.BestCase;
            _txtAvg.Text = _existing.AverageCase;
            _txtWorst.Text = _existing.WorstCase;
            _txtSpace.Text = _existing.SpaceComplexity;
            _txtDescription.Text = _existing.Description;
            _txtPseudocode.Text = _existing.Pseudocode;
        }
    }

    private async Task SaveAsync()
    {
        try
        {
            if (_cboCategory.SelectedIndex < 0) return;
            var catId = _categories[_cboCategory.SelectedIndex].Id;
            var type = (AlgorithmType)_cboType.SelectedItem!;

            using var scope = _services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
            if (_existing == null)
            {
                await svc.AddAlgorithmAsync(catId, _txtName.Text, _txtDescription.Text, _txtPseudocode.Text,
                    _txtBest.Text, _txtAvg.Text, _txtWorst.Text, _txtSpace.Text, type);
            }
            else
            {
                await svc.UpdateAlgorithmAsync(_existing.Id, catId, _txtName.Text, _txtDescription.Text, _txtPseudocode.Text,
                    _txtBest.Text, _txtAvg.Text, _txtWorst.Text, _txtSpace.Text, type);
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Algoritma Kaydetme", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

internal sealed class CategoryManagementForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly TextEdit _txtName = new();
    private readonly TextEdit _txtDesc = new();

    public CategoryManagementForm(IServiceProvider services)
    {
        _services = services;
        Text = "Algoritma Kategorileri Yönetimi";
        ClientSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterParent;

        _grid.MainView = _view;
        _grid.Dock = DockStyle.Fill;
        _view.OptionsBehavior.Editable = false;

        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 96, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        bottom.Controls.Add(new LabelControl { Text = "Kategori adı", Location = new Point(16, 18) });
        _txtName.SetBounds(110, 12, 290, 28);
        bottom.Controls.Add(new LabelControl { Text = "Açıklama", Location = new Point(16, 56) });
        _txtDesc.SetBounds(110, 50, 290, 28);

        var btnAdd = new SimpleButton { Text = "Ekle", Location = new Point(414, 10), Size = new Size(130, 32) }.AsPrimary(Glyph.Add);
        btnAdd.Click += async (_, _) => await AddAsync();
        var btnDelete = new SimpleButton { Text = "Seçileni Sil", Location = new Point(414, 48), Size = new Size(130, 32) }.WithIcon(Glyph.Delete);
        btnDelete.Click += async (_, _) => await DeleteAsync();

        bottom.Controls.AddRange(new Control[] { _txtName, _txtDesc, btnAdd, btnDelete });
        Controls.Add(_grid);
        Controls.Add(bottom);

        Load += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
        _grid.DataSource = await svc.GetAllCategoriesAsync();
        _view.ShowColumns(
            (nameof(AlgorithmCategory.Name), "Kategori", 160),
            (nameof(AlgorithmCategory.Description), "Açıklama", 360));
    }

    private async Task AddAsync()
    {
        try
        {
            using var scope = _services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
            await svc.AddCategoryAsync(_txtName.Text, _txtDesc.Text);
            _txtName.Text = string.Empty;
            _txtDesc.Text = string.Empty;
            await LoadAsync();
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Kategori", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private async Task DeleteAsync()
    {
        if (_view.GetFocusedRow() is not AlgorithmCategory cat) return;
        try
        {
            using var scope = _services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
            await svc.DeleteCategoryAsync(cat.Id);
            await LoadAsync();
        }
        catch (Exception ex) { XtraMessageBox.Show(ex.Message, "Kategori Silme", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
