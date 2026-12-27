using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace AlgoVision.UI.Forms;

public record HistoryRow(int Id, string Başlık, string Detay, DateTime Tarih)
{
    /// <summary>Timestamps are stored in UTC; the user sees local time.</summary>
    public static DateTime ToLocal(DateTime utc) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
}

/// <summary>
/// Lists saved records and lets the user reopen or delete one. DialogResult.OK means SelectedId should be opened.
/// </summary>
internal sealed class HistoryForm : XtraForm
{
    private readonly Func<Task<IReadOnlyList<HistoryRow>>> _load;
    private readonly Func<int, Task> _delete;
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly GridView _view = new();
    private readonly SimpleButton _btnOpen = new() { Text = "Aç", Location = new Point(14, 12), Size = new Size(110, 32) };
    private readonly SimpleButton _btnDelete = new() { Text = "Sil", Location = new Point(134, 12), Size = new Size(110, 32) };

    public int SelectedId { get; private set; }

    /// <summary>Ids removed while the dialog was open, so the caller can drop state that points at them.</summary>
    public HashSet<int> DeletedIds { get; } = new();

    public HistoryForm(string title, Func<Task<IReadOnlyList<HistoryRow>>> load, Func<int, Task> delete)
    {
        _load = load;
        _delete = delete;
        Text = title;
        ClientSize = new Size(760, 460);
        StartPosition = FormStartPosition.CenterParent;

        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.DoubleClick += (_, _) => OpenSelected();

        _btnOpen.Click += (_, _) => OpenSelected();
        _btnDelete.Click += async (_, _) => await DeleteSelectedAsync();
        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 56 };
        bottom.Controls.AddRange(new Control[] { _btnOpen, _btnDelete });

        Controls.Add(_grid);
        Controls.Add(bottom);
        Load += async (_, _) => await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try
        {
            var rows = await _load();
            _grid.DataSource = rows;
            _view.PopulateColumns();
            if (_view.Columns["Id"] != null) _view.Columns["Id"].Visible = false;
            if (_view.Columns["Tarih"] != null)
            {
                _view.Columns["Tarih"].DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                _view.Columns["Tarih"].DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            }
            _btnOpen.Enabled = _btnDelete.Enabled = rows.Count > 0;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenSelected()
    {
        if (_view.GetFocusedRow() is not HistoryRow row) return;
        SelectedId = row.Id;
        DialogResult = DialogResult.OK;
        Close();
    }

    private async Task DeleteSelectedAsync()
    {
        if (_view.GetFocusedRow() is not HistoryRow row) return;
        if (XtraMessageBox.Show($"'{row.Başlık}' kalıcı olarak silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            await _delete(row.Id);
            DeletedIds.Add(row.Id);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        await ReloadAsync();
    }
}
