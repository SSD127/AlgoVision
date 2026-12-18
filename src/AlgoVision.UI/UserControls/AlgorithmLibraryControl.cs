using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.UI.Forms;

namespace AlgoVision.UI.UserControls;

public class AlgorithmLibraryControl : UserControl
{
    private DataGridView _grid = null!;
    private TextBox _txtSearch = null!;
    private ComboBox _cboCategory = null!;
    private RichTextBox _rtbDetails = null!;
    private List<AlgorithmDto> _allAlgorithms = new();

    public AlgorithmLibraryControl()
    {
        InitializeUI();
        LoadDataAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(30, 30, 46);

        // Top Search & Filter Bar
        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        var lblSearch = new Label { Text = "Ara:", ForeColor = Color.White, Location = new Point(12, 18), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _txtSearch = new TextBox
        {
            Location = new Point(50, 15),
            Width = 240,
            Font = new Font("Segoe UI", 9.5f)
        };
        _txtSearch.TextChanged += (s, e) => FilterData();

        var lblCat = new Label { Text = "Kategori:", ForeColor = Color.White, Location = new Point(310, 18), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _cboCategory = new ComboBox
        {
            Location = new Point(375, 15),
            Width = 180,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        _cboCategory.Items.Add("Tüm Kategoriler");
        _cboCategory.SelectedIndex = 0;
        _cboCategory.SelectedIndexChanged += (s, e) => FilterData();

        var btnRefresh = new Button
        {
            Text = "🔄 Yenile",
            Location = new Point(575, 14),
            Size = new Size(90, 29),
            BackColor = Color.FromArgb(52, 152, 219),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += async (s, e) => await LoadDataAsync();

        var btnAdd = new Button { Text = "＋ Ekle", Location = new Point(680, 14), Size = new Size(85, 29), BackColor = Color.FromArgb(46, 204, 113), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var btnEdit = new Button { Text = "Düzenle", Location = new Point(770, 14), Size = new Size(85, 29), BackColor = Color.FromArgb(52, 152, 219), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var btnDelete = new Button { Text = "Sil", Location = new Point(860, 14), Size = new Size(70, 29), BackColor = Color.FromArgb(192, 57, 43), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var btnCategories = new Button { Text = "Kategoriler", Location = new Point(935, 14), Size = new Size(95, 29), BackColor = Color.FromArgb(70, 80, 100), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnAdd.Click += async (_, _) => await EditAlgorithmAsync(null);
        btnEdit.Click += async (_, _) => await EditAlgorithmAsync(GetSelectedAlgorithm());
        btnDelete.Click += async (_, _) => await DeleteSelectedAlgorithmAsync();
        btnCategories.Click += (_, _) => { using var dialog = new CategoryManagementForm(); dialog.ShowDialog(this); _ = LoadDataAsync(); };

        topBar.Controls.AddRange(new Control[] { lblSearch, _txtSearch, lblCat, _cboCategory, btnRefresh, btnAdd, btnEdit, btnDelete, btnCategories });

        // Split container: Left Grid, Right Detail/Pseudocode
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 650,
            BackColor = Color.FromArgb(45, 45, 65)
        };

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.FromArgb(24, 24, 37),
            ForeColor = Color.White,
            GridColor = Color.FromArgb(50, 50, 75),
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false
        };
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(40, 40, 60);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _grid.DefaultCellStyle.BackColor = Color.FromArgb(30, 30, 46);
        _grid.DefaultCellStyle.ForeColor = Color.White;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(108, 92, 231);
        _grid.DefaultCellStyle.SelectionForeColor = Color.White;

        _grid.Columns.Add("Name", "Algoritma Adı");
        _grid.Columns.Add("Category", "Kategori");
        _grid.Columns.Add("BestCase", "En İyi (Ω)");
        _grid.Columns.Add("AverageCase", "Ortalama (Θ)");
        _grid.Columns.Add("WorstCase", "En Kötü (O)");
        _grid.Columns.Add("SpaceComplexity", "Bellek");

        _grid.SelectionChanged += (s, e) => ShowSelectedDetails();

        _rtbDetails = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 20, 32),
            ForeColor = Color.FromArgb(230, 230, 245),
            Font = new Font("Segoe UI", 9.5f),
            ReadOnly = true,
            BorderStyle = BorderStyle.None
        };

        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_rtbDetails);

        Controls.Add(split);
        Controls.Add(topBar);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var uow = new UnitOfWork(context);
            var service = new AlgorithmService(uow);

            var list = await service.GetAllAlgorithmsAsync();
            _allAlgorithms = list.ToList();

            var categories = await service.GetCategoriesAsync();
            _cboCategory.Items.Clear();
            _cboCategory.Items.Add("Tüm Kategoriler");
            foreach (var cat in categories)
            {
                _cboCategory.Items.Add(cat.Name);
            }
            _cboCategory.SelectedIndex = 0;

            FilterData();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Kütüphane yüklenemedi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void FilterData()
    {
        _grid.Rows.Clear();
        var query = _txtSearch.Text.Trim().ToLower();
        var selectedCat = _cboCategory.SelectedItem?.ToString();

        var filtered = _allAlgorithms.Where(a =>
            (string.IsNullOrWhiteSpace(query) || a.Name.ToLower().Contains(query) || a.Description.ToLower().Contains(query)) &&
            (selectedCat == "Tüm Kategoriler" || string.IsNullOrEmpty(selectedCat) || a.CategoryName == selectedCat)
        );

        foreach (var a in filtered)
        {
            _grid.Rows.Add(a.Name, a.CategoryName, a.BestCase, a.AverageCase, a.WorstCase, a.SpaceComplexity);
        }

        if (_grid.Rows.Count > 0)
        {
            _grid.Rows[0].Selected = true;
            ShowSelectedDetails();
        }
    }

    private void ShowSelectedDetails()
    {
        if (_grid.SelectedRows.Count == 0) return;
        var selectedName = _grid.SelectedRows[0].Cells["Name"].Value?.ToString();
        var algo = _allAlgorithms.FirstOrDefault(a => a.Name == selectedName);
        if (algo == null) return;

        _rtbDetails.Text =
            $"═══ {algo.Name.ToUpperInvariant()} ═══\n\n" +
            $"📁 Kategori: {algo.CategoryName}\n\n" +
            $"📖 Açıklama:\n{algo.Description}\n\n" +
            $"⏱ Zaman Karmaşıklığı:\n" +
            $"  • En İyi Durum (Best Case - Ω): {algo.BestCase}\n" +
            $"  • Ortalama Durum (Average Case - Θ): {algo.AverageCase}\n" +
            $"  • En Kötü Durum (Worst Case - O): {algo.WorstCase}\n\n" +
            $"💾 Alan Karmaşıklığı (Space Complexity): {algo.SpaceComplexity}\n\n" +
            $"📝 Sözde Kod (Pseudocode):\n" +
            $"{algo.Pseudocode}\n";
    }

    private AlgorithmDto? GetSelectedAlgorithm()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        var selectedName = _grid.SelectedRows[0].Cells["Name"].Value?.ToString();
        return _allAlgorithms.FirstOrDefault(a => a.Name == selectedName);
    }

    private async Task EditAlgorithmAsync(AlgorithmDto? algorithm)
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var uow = new UnitOfWork(context);
            var categories = await uow.AlgorithmCategories.GetAllAsync();
            if (categories.Count == 0)
            {
                MessageBox.Show("Önce en az bir kategori oluşturulmalıdır.", "Eksik kategori", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using var dialog = new AlgorithmEditForm(categories, algorithm);
            if (dialog.ShowDialog(this) != DialogResult.OK || dialog.Result == null) return;
            var service = new AlgorithmService(uow);
            if (algorithm == null) await service.AddAlgorithmAsync(dialog.Result);
            else await service.UpdateAlgorithmAsync(dialog.Result);
            await LoadDataAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Kayıt başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private async Task DeleteSelectedAlgorithmAsync()
    {
        var algorithm = GetSelectedAlgorithm();
        if (algorithm == null) return;
        if (MessageBox.Show($"'{algorithm.Name}' algoritması silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            using var context = new AlgoVisionDbContext();
            await new AlgorithmService(new UnitOfWork(context)).DeleteAlgorithmAsync(algorithm.Id);
            await LoadDataAsync();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Silme başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
