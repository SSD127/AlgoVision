using AlgoVision.Core.Entities;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.Reporting.Exporters;
using AlgoVision.UI.Forms;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AlgoVision.UI.UserControls;

public class ReportingControl : UserControl
{
    private readonly UserDto _currentUser;
    private DataGridView _gridSimulations = null!;
    private RichTextBox _rtbReportPreview = null!;
    private readonly ExcelExporter _excelExporter = new();
    private readonly PdfExporter _pdfExporter = new();

    public ReportingControl(UserDto currentUser)
    {
        _currentUser = currentUser;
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
        btnExportExcel.Click += async (s, e) => await ExportExcelAsync();

        var btnExportPdf = new Button
        {
            Text = "📄 Raporu Kaydet (PDF)",
            Location = new Point(580, 14),
            Size = new Size(190, 32),
            BackColor = Color.FromArgb(231, 76, 60),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnExportPdf.FlatAppearance.BorderSize = 0;
        btnExportPdf.Click += async (s, e) => await ExportReportAsync();

        var btnReplay = new Button
        {
            Text = "▶ Kaydı yeniden aç",
            Location = new Point(780, 14),
            Size = new Size(160, 32),
            BackColor = Color.FromArgb(108, 92, 231),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnReplay.Click += async (_, _) => await ReplaySelectedAsync();

        topBar.Controls.AddRange(new Control[] { lblTitle, btnRefresh, btnExportExcel, btnExportPdf, btnReplay });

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
        _gridSimulations.Columns.Add("Algorithm", "Algoritma");
        _gridSimulations.Columns.Add("Comparisons", "Karşılaştırma");
        _gridSimulations.Columns.Add("Swaps", "Yer Değiştirme");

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
            var simulations = (await uow.Simulations.FindAsync(s => s.UserId == _currentUser.Id)).OrderByDescending(s => s.CreatedAt);

            _gridSimulations.Rows.Clear();
            foreach (var sim in simulations.OrderByDescending(s => s.CreatedAt))
            {
                var algo = (await uow.Algorithms.GetByIdAsync(sim.AlgorithmId))?.Name ?? "Bilinmeyen algoritma";
                var performance = (await uow.PerformanceResults.FindAsync(p => p.SimulationId == sim.Id)).FirstOrDefault();
                _gridSimulations.Rows.Add(sim.Id, sim.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), sim.Note ?? "Simülasyon", sim.Status,
                    algo, performance?.Comparisons ?? 0, performance?.Swaps ?? 0);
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
            $"Algoritma: {row.Cells["Algorithm"].Value}\n" +
            $"Karşılaştırma: {row.Cells["Comparisons"].Value}\n" +
            $"Yer değiştirme: {row.Cells["Swaps"].Value}\n" +
            "------------------------------------------------------------\n" +
            "Bu simülasyon kaydını yukarıdaki 'Excel / CSV Aktar' veya\n" +
            "'Raporu Kaydet' butonlarına basarak dışa aktarabilirsiniz.\n" +
            "============================================================\n";
    }

    private async Task ExportExcelAsync()
    {
        var report = await GetSelectedReportAsync();
        if (report == null) return;
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV Dosyası (*.csv)|*.csv",
            FileName = $"AlgoVision_Simulasyon_{report.Value.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
        };

        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                var metrics = report.Value.Performance is { } p
                    ? new MetricsSnapshot(p.Comparisons, p.Swaps, p.Comparisons + p.Swaps, p.ExecutionTimeMs, p.MemoryMetricBytes)
                    : new MetricsSnapshot(0, 0, 0, 0);
                var bytes = _excelExporter.ExportSimulationReport(report.Value.AlgorithmName, report.Value.Steps, metrics);
                File.WriteAllBytes(sfd.FileName, bytes);
                MessageBox.Show("CSV raporu başarıyla kaydedildi!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private async Task ExportReportAsync()
    {
        var report = await GetSelectedReportAsync();
        if (report == null) return;
        using var sfd = new SaveFileDialog
        {
            Filter = "PDF Raporu (*.pdf)|*.pdf",
            FileName = $"AlgoVision_Rapor_{report.Value.Id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
        };

        if (sfd.ShowDialog() == DialogResult.OK)
        {
            try
            {
                var metrics = report.Value.Performance is { } p
                    ? new MetricsSnapshot(p.Comparisons, p.Swaps, p.Comparisons + p.Swaps, p.ExecutionTimeMs, p.MemoryMetricBytes)
                    : new MetricsSnapshot(0, 0, 0, 0);
                File.WriteAllBytes(sfd.FileName, _pdfExporter.ExportSimulationReport(report.Value.AlgorithmName, report.Value.Steps, metrics));
                MessageBox.Show("Rapor başarıyla kaydedildi!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private async Task<(int Id, string AlgorithmName, List<AlgoVision.Core.DTOs.SimulationStep> Steps, PerformanceResult? Performance)?> GetSelectedReportAsync()
    {
        if (_gridSimulations.SelectedRows.Count == 0)
        {
            MessageBox.Show("Önce raporlanacak bir simülasyon seçin.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }
        try
        {
            var id = Convert.ToInt32(_gridSimulations.SelectedRows[0].Cells["Id"].Value);
            using var context = new AlgoVisionDbContext();
            var simulation = await context.Simulations.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id && s.UserId == _currentUser.Id);
            if (simulation == null) return null;
            var algorithm = await context.Algorithms.AsNoTracking().FirstOrDefaultAsync(a => a.Id == simulation.AlgorithmId);
            var storedSteps = await context.SimulationSteps.AsNoTracking().Where(s => s.SimulationId == id).OrderBy(s => s.StepNumber).ToListAsync();
            var performance = await context.PerformanceResults.AsNoTracking().FirstOrDefaultAsync(p => p.SimulationId == id);
            var steps = storedSteps.Select(s => new AlgoVision.Core.DTOs.SimulationStep(
                s.StepNumber, s.Operation,
                string.IsNullOrWhiteSpace(s.AffectedIndices) ? Array.Empty<int>() : JsonSerializer.Deserialize<int[]>(s.AffectedIndices) ?? Array.Empty<int>(),
                s.StateData, s.Description, new MetricsSnapshot(0, 0, 0, 0))).ToList();
            return (id, algorithm?.Name ?? "Algoritma", steps, performance);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Rapor verisi alınamadı: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }
    }

    private async Task ReplaySelectedAsync()
    {
        var report = await GetSelectedReportAsync();
        if (report == null) return;
        if (report.Value.Steps.Count == 0)
        {
            MessageBox.Show("Bu simülasyon kaydında yeniden oynatılabilecek adım yok.", "Kayıt bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var replay = new SimulationReplayForm(report.Value.AlgorithmName, report.Value.Steps);
        replay.ShowDialog(this);
    }
}
