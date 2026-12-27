using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.UI.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using AlgoVision.UI.Components;

namespace AlgoVision.UI.UserControls;

public class AlgorithmLibraryControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly SearchControl _search = new();
    private readonly ComboBoxEdit _cboCategory = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly ChatView _details = new() { Dock = DockStyle.Fill };
    private List<AlgorithmDto> _all = new();
    private IReadOnlyList<AlgorithmCategory> _categories = Array.Empty<AlgorithmCategory>();

    public AlgorithmLibraryControl(IServiceProvider services)
    {
        _services = services;
        InitializeUI();
        Load += async (_, _) => await LoadDataAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var topBar = new PanelControl { Dock = DockStyle.Top, Height = 60, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _search.SetBounds(22, 15, 230, 28);
        _search.Properties.NullValuePrompt = "Algoritma ara...";
        _search.TextChanged += (_, _) => ApplyFilter();
        _cboCategory.SetBounds(262, 15, 190, 28);
        _cboCategory.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboCategory.SelectedIndexChanged += (_, _) => ApplyFilter();

        var btnRefresh = new SimpleButton { Text = "Yenile", Location = new Point(925, 13), Size = new Size(100, 32) }.WithIcon(Glyph.Restart);
        var btnAdd = new SimpleButton { Text = "Ekle", Location = new Point(472, 13), Size = new Size(95, 32) }.AsPrimary(Glyph.Add);
        var btnEdit = new SimpleButton { Text = "Düzenle", Location = new Point(577, 13), Size = new Size(105, 32) }.WithIcon(Glyph.Edit);
        var btnDelete = new SimpleButton { Text = "Sil", Location = new Point(692, 13), Size = new Size(85, 32) }.WithIcon(Glyph.Delete);
        var btnCats = new SimpleButton { Text = "Kategoriler", Location = new Point(787, 13), Size = new Size(128, 32) }.WithIcon(Glyph.List);

        btnRefresh.Click += async (_, _) => await LoadDataAsync();
        btnAdd.Click += async (_, _) => await OpenEditorAsync(null);
        btnEdit.Click += async (_, _) => await OpenEditorAsync(GetSelected());
        btnDelete.Click += async (_, _) => await DeleteSelectedAsync();
        btnCats.Click += async (_, _) =>
        {
            using var dlg = new CategoryManagementForm(_services);
            dlg.ShowDialog(this);
            await LoadDataAsync();
        };

        topBar.Controls.AddRange(new Control[] { _search, _cboCategory, btnRefresh, btnAdd, btnEdit, btnDelete, btnCats });

        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.FocusedRowChanged += (_, _) => ShowSelectedDetails();

        var split = new SplitContainerControl { Dock = DockStyle.Fill, FixedPanel = SplitFixedPanel.Panel2, SplitterPosition = 400 };
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_details);

        Controls.Add(split);
        Controls.Add(topBar);
    }

    public async Task LoadDataAsync()
    {
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
        var categories = await svc.GetAllCategoriesAsync();
        _all = (await svc.GetAllAlgorithmsAsync()).ToList();

        // Keeps the chosen category when the list is reloaded after an edit.
        var selectedId = SelectedCategoryId;
        _categories = categories;
        _cboCategory.Properties.Items.Clear();
        _cboCategory.Properties.Items.Add("Tüm kategoriler");
        foreach (var category in categories) _cboCategory.Properties.Items.Add(category.Name);
        _cboCategory.SelectedIndex = categories.Select((c, i) => (c.Id, Index: i + 1)).FirstOrDefault(x => x.Id == selectedId).Index;
        ApplyFilter();
    }

    private int? SelectedCategoryId => _cboCategory.SelectedIndex > 0 && _cboCategory.SelectedIndex <= _categories.Count ? _categories[_cboCategory.SelectedIndex - 1].Id : null;

    private void ApplyFilter()
    {
        var q = _search.Text.Trim();
        var categoryId = SelectedCategoryId;
        var filtered = _all.Where(a =>
            (categoryId == null || a.CategoryId == categoryId) &&
            (string.IsNullOrWhiteSpace(q) ||
             a.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             a.Description.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        _grid.DataSource = filtered;
        _view.ShowColumns(
            (nameof(AlgorithmDto.CategoryName), "Kategori", 130),
            (nameof(AlgorithmDto.Name), "Algoritma", 160),
            (nameof(AlgorithmDto.BestCase), "En İyi", 105),
            (nameof(AlgorithmDto.AverageCase), "Ortalama", 105),
            (nameof(AlgorithmDto.WorstCase), "En Kötü", 105),
            (nameof(AlgorithmDto.SpaceComplexity), "Bellek", 75));
        ShowSelectedDetails();
    }

    private AlgorithmDto? GetSelected() => _view.GetFocusedRow() as AlgorithmDto;

    private void ShowSelectedDetails()
    {
        var dto = GetSelected();
        if (dto == null)
        {
            _details.Reset("Detayları görmek için tablodan bir algoritma seçin.");
            return;
        }

        _details.ShowMarkdown(
            $"### {ChatView.Escape(dto.Name)}\n\n{ChatView.Escape(dto.Description)}\n\n" +
            $"**En iyi:** {ChatView.Escape(dto.BestCase)}  \n**Ortalama:** {ChatView.Escape(dto.AverageCase)}  \n" +
            $"**En kötü:** {ChatView.Escape(dto.WorstCase)}  \n**Bellek:** {ChatView.Escape(dto.SpaceComplexity)}\n\n" +
            $"#### Sözde kod\n\n~~~~~~\n{dto.Pseudocode}\n~~~~~~");
    }

    private async Task OpenEditorAsync(AlgorithmDto? dto)
    {
        using var form = new AlgorithmEditForm(_services, dto);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            await LoadDataAsync();
        }
    }

    private async Task DeleteSelectedAsync()
    {
        var dto = GetSelected();
        if (dto == null) return;
        if (XtraMessageBox.Show($"'{dto.Name}' algoritmasını silmek istiyor musunuz?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        try
        {
            using var scope = _services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
            await svc.DeleteAlgorithmAsync(dto.Id);
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
