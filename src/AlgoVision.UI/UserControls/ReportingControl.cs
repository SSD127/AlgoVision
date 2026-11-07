using AlgoVision.Core.Entities;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.Reporting.Exporters;

namespace AlgoVision.UI.UserControls;

public class ReportingControl : UserControl
{
    private DataGridView _gridSimulations = null!;
    private RichTextBox _rtbReportPreview = null!;
    private readonly ExcelExporter _excelExporter = new();
    private readonly PdfExporter _pdfExporter = new();

    public ReportingControl()
    {
        InitializeUI();
        LoadSimulationsAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(30, 30, 46);

        // Top Action Bar
        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        var lblTitle = new Label { Text = "Geçmiş Simülasyonlar & Raporlar", ForeColor = Color.White, Location = new Point(12, 18), AutoSize = true, Font = new Font("Segoe UI", 11f, FontStyle.Bold) };

        var btnRefresh = new Button
        {
            Text = "🔄 Yenile",
            Location = new Point(320, 14),
            Size = new Size(90, 32),
            BackColor = Color.FromArgb(70, 80, 100),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += async (s, e) => await LoadSimulationsAsync();

        var btnExportExcel = new Button
        {
            Text = "📊 Excel / CSV Aktar",
            Location = new Point(420, 14),
            Size = new Size(150, 32),
            BackColor = Color.FromArgb(46, 204, 113),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnExportExcel.FlatAppearance.BorderSize = 0;
        btnExportExcel.Click += (s, e) => ExportExcel();

        var btnExportPdf = new Button
        {
            Text = "📄 Raporu Kaydet (TXT/PDF)",
            Location = new Point(580, 14),
            Size = new Size(190, 32),
            BackColor = Color.FromArgb(231, 76, 60),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnExportPdf.FlatAppearance.BorderSize = 0;
        btnExportPdf.Click += (s, e) => ExportReport();

        topBar.Controls.AddRange(new Control[] { lblTitle, btnRefresh, btnExportExcel, btnExportPdf });

        // Split: Left Grid, Right Report Preview
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 550,
            BackColor = Color.FromArgb(45, 45, 65)
        };

        _gridSimulations = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.FromArgb(24, 24, 37),
            ForeColor = Color.White,
            GridColor = Color.FromArgb(50, 50, 75),
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false
        };
        _gridSimulations.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(40, 40, 60);
        _gridSimulations.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _gridSimulations.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _gridSimulations.DefaultCellStyle.BackColor = Color.FromArgb(30, 30, 46);
        _gridSimulations.DefaultCellStyle.ForeColor = Color.White;

        _gridSimulations.Columns.Add("Id", "ID");
        _gridSimulations.Columns.Add("Date", "Tarih");
        _gridSimulations.Columns.Add("Note", "Simülasyon Notu");
        _gridSimulations.Columns.Add("Status", "Durum");

        _gridSimulations.SelectionChanged += (s, e) => GenerateReportPreview();

        _rtbReportPreview = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 20, 32),
            ForeColor = Color.FromArgb(220, 230, 245),
            Font = new Font("Consolas", 9.5f),
            ReadOnly = true,
            BorderStyle = BorderStyle.None
        };

        split.Panel1.Controls.Add(_gridSimulations);
        split.Panel2.Controls.Add(_rtbReportPreview);

        Controls.Add(split);
        Controls.Add(topBar);
    }

    public async Task LoadSimulationsAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var uow = new UnitOfWork(context);
            var simulations = await uow.Simulations.GetAllAsync();

            _gridSimulations.Rows.Clear();
            foreach (var sim in simulations.OrderByDescending(s => s.CreatedAt))
            {
                _gridSimulations.Rows.Add(sim.Id, sim.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), sim.Note ?? "Simülasyon", sim.Status);
            }

            if (_gridSimulations.Rows.Count > 0)
            {
                _gridSimulations.Rows[0].Selected = true;
                GenerateReportPreview();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Geçmiş yüklenemedi: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GenerateReportPreview()
    {
        if (_gridSimulations.SelectedRows.Count == 0) return;
        var row = _gridSimulations.SelectedRows[0];
        var id = row.Cells["Id"].Value?.ToString();
        var note = row.Cells["Note"].Value?.ToString() ?? "Simülasyon";
        var date = row.Cells["Date"].Value?.ToString();

        _rtbReportPreview.Text =
            "============================================================\n" +
            $"               ALGOVISION RAPOR ÖNİZLEMESİ\n" +
            "============================================================\n" +
            $"Kayıt ID: {id}\n" +
            $"Tarih: {date}\n" +
            $"Açıklama: {note}\n" +
            "------------------------------------------------------------\n" +
            "Bu simülasyon kaydını yukarıdaki 'Excel / CSV Aktar' veya\n" +
            "'Raporu Kaydet' butonlarına basarak dışa aktarabilirsiniz.\n" +
            "============================================================\n";
    }

    private void ExportExcel()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV Dosyası (*.csv)|*.csv",
            FileName = $"AlgoVision_Simulasyon_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                var content = "Simulasyon ID,Tarih,Not,Durum\n";
                foreach (DataGridViewRow r in _gridSimulations.Rows)
                {
                    content += $"{r.Cells[0].Value},{r.Cells[1].Value},\"{r.Cells[2].Value}\",{r.Cells[3].Value}\n";
                }
                File.WriteAllText(sfd.FileName, content);
                MessageBox.Show("CSV raporu başarıyla kaydedildi!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void ExportReport()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "Metin Raporu (*.txt)|*.txt",
            FileName = $"AlgoVision_Rapor_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                File.WriteAllText(sfd.FileName, _rtbReportPreview.Text);
                MessageBox.Show("Rapor başarıyla kaydedildi!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
