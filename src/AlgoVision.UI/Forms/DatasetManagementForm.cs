using System.Text.Json;
using AlgoVision.Business.Services;
using AlgoVision.Business.Validators;
using AlgoVision.Core.Entities;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.Forms;

/// <summary>
/// Create, list, update and delete the user's datasets. DialogResult.OK means SelectedValues should be loaded.
/// </summary>
internal sealed class DatasetManagementForm : XtraForm
{
    private readonly IServiceProvider _services;
    private readonly int _userId;
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly TextEdit _txtName = new();
    private readonly MemoEdit _txtValues = new();
    private readonly SimpleButton _btnUse = new() { Text = "Simülasyona Yükle" };
    private readonly SimpleButton _btnUpdate = new() { Text = "Seçileni Güncelle" };
    private readonly SimpleButton _btnDelete = new() { Text = "Seçileni Sil" };
    private readonly SimpleButton _btnAdd = new() { Text = "Yeni Kaydet" };

    private record DatasetRow(int Id, string Ad, int Eleman, string Değerler, DateTime Tarih);

    public int SelectedDatasetId { get; private set; }
    public int[] SelectedValues { get; private set; } = Array.Empty<int>();

    public DatasetManagementForm(IServiceProvider services, int userId, int[] currentValues)
    {
        _services = services;
        _userId = userId;
        Text = "Kayıtlı Veri Kümeleri";
        ClientSize = new Size(760, 500);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.FocusedRowChanged += (_, _) => ShowSelected();
        _view.RowClick += (_, _) => ShowSelected();
        _view.DoubleClick += (_, _) => UseSelected();

        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 178 };
        bottom.Controls.Add(new LabelControl { Text = "Ad:", Location = new Point(14, 16) });
        _txtName.SetBounds(90, 12, 300, 26);
        bottom.Controls.Add(new LabelControl { Text = "Değerler:", Location = new Point(14, 50) });
        _txtValues.SetBounds(90, 46, 655, 72);
        _btnAdd.SetBounds(90, 130, 130, 32);
        _btnUpdate.SetBounds(230, 130, 150, 32);
        _btnDelete.SetBounds(390, 130, 130, 32);
        _btnUse.SetBounds(585, 130, 160, 32);
        bottom.Controls.AddRange(new Control[] { _txtName, _txtValues, _btnAdd, _btnUpdate, _btnDelete, _btnUse });

        _btnAdd.Click += async (_, _) => await RunAsync(async svc =>
        {
            var values = InputValidators.ParseIntegerList(_txtValues.Text);
            var saved = await svc.SaveDatasetAsync(_userId, _txtName.Text, JsonSerializer.Serialize(values), "Array", values.Length);
            return saved.Id;
        });
        _btnUpdate.Click += async (_, _) =>
        {
            if (Selected is not { } row) return;
            await RunAsync(async svc =>
            {
                var values = InputValidators.ParseIntegerList(_txtValues.Text);
                await svc.UpdateDatasetAsync(row.Id, _txtName.Text, JsonSerializer.Serialize(values), values.Length);
                return row.Id;
            });
        };
        _btnDelete.Click += async (_, _) =>
        {
            if (Selected is not { } row) return;
            if (XtraMessageBox.Show($"'{row.Ad}' veri kümesi kalıcı olarak silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            await RunAsync(async svc =>
            {
                await svc.DeleteDatasetAsync(row.Id);
                return null;
            });
        };
        _btnUse.Click += (_, _) => UseSelected();

        Controls.Add(_grid);
        Controls.Add(bottom);
        Load += async (_, _) =>
        {
            await RunAsync(_ => Task.FromResult<int?>(null));
            // Start with the array on the simulation screen so it can be saved right away.
            _txtName.Text = $"Dizi {DateTime.Now:dd.MM HH.mm}";
            _txtValues.Text = string.Join(", ", currentValues);
        };
    }

    private DatasetRow? Selected => _view.GetFocusedRow() as DatasetRow;

    /// <summary>Runs one dataset operation, then reloads the list and focuses the returned record.</summary>
    private async Task RunAsync(Func<DatasetService, Task<int?>> action)
    {
        try
        {
            using var scope = _services.CreateScope();
            var svc = scope.ServiceProvider.GetRequiredService<DatasetService>();
            var focusId = await action(svc);

            var rows = (await svc.GetUserDatasetsAsync(_userId)).Select(ToRow).ToList();
            _grid.DataSource = rows;
            _view.PopulateColumns();
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;
            if (_view.Columns["Tarih"] != null)
            {
                _view.Columns["Tarih"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                _view.Columns["Tarih"].DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            }
            var index = rows.FindIndex(r => r.Id == focusId);
            if (index >= 0) _view.FocusedRowHandle = _view.GetRowHandle(index);
            _btnUpdate.Enabled = _btnDelete.Enabled = _btnUse.Enabled = rows.Count > 0;
            ShowSelected();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Veri Kümesi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static DatasetRow ToRow(SavedDataset d) =>
        new(d.Id, d.Name, d.ElementCount, d.Data.Trim('[', ']').Replace(",", ", "), HistoryRow.ToLocal(d.CreatedAt));

    private void ShowSelected()
    {
        if (Selected is not { } row) return;
        _txtName.Text = row.Ad;
        _txtValues.Text = row.Değerler;
    }

    private void UseSelected()
    {
        if (Selected is not { } row) return;
        try
        {
            SelectedValues = InputValidators.ParseIntegerList(row.Değerler);
            SelectedDatasetId = row.Id;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Veri Kümesi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
