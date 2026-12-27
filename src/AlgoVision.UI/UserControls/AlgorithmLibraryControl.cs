using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.UI.Forms;
using DevExpress.XtraBars.Navigation;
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
    private readonly AccordionControl _accordion = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly MemoEdit _memoDetails = new();
    private List<AlgorithmDto> _all = new();
    private int? _selectedCategoryId;

    public AlgorithmLibraryControl(IServiceProvider services)
    {
        _services = services;
        InitializeUI();
        Load += async (_, _) => await LoadDataAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var topBar = new PanelControl { Dock = DockStyle.Top, Height = 54, Padding = new Padding(10) };
        _search.SetBounds(12, 12, 260, 26);
        _search.Properties.NullValuePrompt = "Algoritma ara...";
        _search.TextChanged += (_, _) => ApplyFilter();

        var btnRefresh = new SimpleButton { Text = "Yenile", Location = new Point(284, 11), Size = new Size(85, 28) };
        var btnAdd = new SimpleButton { Text = "+ Ekle", Location = new Point(378, 11), Size = new Size(85, 28) };
        var btnEdit = new SimpleButton { Text = "Düzenle", Location = new Point(472, 11), Size = new Size(85, 28) };
        var btnDelete = new SimpleButton { Text = "Sil", Location = new Point(566, 11), Size = new Size(75, 28) };
        var btnCats = new SimpleButton { Text = "Kategoriler", Location = new Point(650, 11), Size = new Size(105, 28) };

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

        topBar.Controls.AddRange(new Control[] { _search, btnRefresh, btnAdd, btnEdit, btnDelete, btnCats });

        _accordion.Dock = DockStyle.Left;
        _accordion.Width = 200;
        _accordion.ViewType = AccordionControlViewType.HamburgerMenu;

        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.FocusedRowChanged += (_, _) => ShowSelectedDetails();

        var rightDetail = new PanelControl { Dock = DockStyle.Right, Width = 360, Padding = new Padding(8) };
        var lblDetail = new LabelControl { Text = "Algoritma Açıklaması & Sözde Kod", Dock = DockStyle.Top, Height = 26 };
        _memoDetails.Dock = DockStyle.Fill;
        _memoDetails.Properties.ReadOnly = true;
        _memoDetails.Font = new Font("Consolas", 9.5f);
        rightDetail.Controls.Add(_memoDetails);
        rightDetail.Controls.Add(lblDetail);

        Controls.Add(_grid);
        Controls.Add(rightDetail);
        Controls.Add(_accordion);
        Controls.Add(topBar);
    }

    public async Task LoadDataAsync()
    {
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<AlgorithmService>();
        var categories = await svc.GetAllCategoriesAsync();
        _all = (await svc.GetAllAlgorithmsAsync()).ToList();

        BuildAccordion(categories);
        ApplyFilter();
    }

    private void BuildAccordion(IReadOnlyList<AlgorithmCategory> categories)
    {
        _accordion.Elements.Clear();
        var root = new AccordionControlElement { Text = "Kategoriler", Style = ElementStyle.Group, Expanded = true };
        var allItem = new AccordionControlElement { Text = "Tüm Kategoriler", Style = ElementStyle.Item };
        allItem.Click += (_, _) => { _selectedCategoryId = null; ApplyFilter(); };
        root.Elements.Add(allItem);

        foreach (var cat in categories)
        {
            var el = new AccordionControlElement { Text = cat.Name, Style = ElementStyle.Item };
            int catId = cat.Id;
            el.Click += (_, _) => { _selectedCategoryId = catId; ApplyFilter(); };
            root.Elements.Add(el);
        }
        _accordion.Elements.Add(root);
    }

    private void ApplyFilter()
    {
        var q = _search.Text.Trim();
        var filtered = _all.Where(a =>
            (!_selectedCategoryId.HasValue || a.CategoryId == _selectedCategoryId.Value) &&
            (string.IsNullOrWhiteSpace(q) ||
             a.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
             a.Description.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        _grid.DataSource = filtered;
        _view.ShowColumns(
            (nameof(AlgorithmDto.CategoryName), "Kategori", 120),
            (nameof(AlgorithmDto.Name), "Algoritma", 150),
            (nameof(AlgorithmDto.Description), "Açıklama", 180),
            (nameof(AlgorithmDto.BestCase), "En İyi", 70),
            (nameof(AlgorithmDto.AverageCase), "Ortalama", 70),
            (nameof(AlgorithmDto.WorstCase), "En Kötü", 70),
            (nameof(AlgorithmDto.SpaceComplexity), "Bellek", 60));
        ShowSelectedDetails();
    }

    private AlgorithmDto? GetSelected() => _view.GetFocusedRow() as AlgorithmDto;

    private void ShowSelectedDetails()
    {
        var dto = GetSelected();
        if (dto == null)
        {
            _memoDetails.Text = "Detayları görmek için tablodan bir algoritma seçin.";
            return;
        }

        _memoDetails.Text =
            $"{dto.Name} ({dto.CategoryName})\r\n" +
            $"Best: {dto.BestCase} | Avg: {dto.AverageCase} | Worst: {dto.WorstCase} | Space: {dto.SpaceComplexity}\r\n\r\n" +
            $"{dto.Description}\r\n\r\n" +
            $"--- Pseudocode ---\r\n{dto.Pseudocode}";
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
