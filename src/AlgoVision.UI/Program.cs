using AlgoVision.AI.Services;
using AlgoVision.Analysis.Contracts.Client;
using AlgoVision.Application.Orchestration;
using AlgoVision.Application.UseCases;
using AlgoVision.Business.Managers;
using AlgoVision.Business.Services;
using AlgoVision.Core.Interfaces;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.Reporting.Services;
using AlgoVision.UI.Forms;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        WindowsFormsSettings.SetDPIAware();
        ApplicationConfiguration.Initialize();
        SkinManager.EnableFormSkins();
        UserLookAndFeel.Default.SetSkinStyle("Office 2019 Black");

        var services = ConfigureServices();

        // Start PolyMetric while the user signs in; analysis falls back to the local analyzer if this fails.
        _ = Task.Run(() => services.GetRequiredService<IPolyMetricClient>().CheckHealthAsync());

        try
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AlgoVisionDbContext>();
            DbInitializer.InitializeAsync(context).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(
                $"Veritabanı başlatılamadı:\n{ex.Message}\n\nSQLite başlatılamadığı için uygulama kapatılacak.",
                "AlgoVision - Veritabanı Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        using var loginForm = new LoginForm(services);
        if (loginForm.ShowDialog() != DialogResult.OK || loginForm.SignedInUser == null)
        {
            return;
        }

        System.Windows.Forms.Application.Run(new MainForm(services, loginForm.SignedInUser));
    }

    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddScoped<AlgoVisionDbContext>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<AuthenticationService>();
        services.AddScoped<AlgorithmService>();
        services.AddScoped<DatasetService>();
        services.AddScoped<SimulationHistoryService>();
        services.AddScoped<ComparisonService>();
        services.AddScoped<ConversationService>();
        services.AddScoped<ProjectAnalysisManager>();
        services.AddScoped<IdeaSessionManager>();

        // An explicit URL means the user runs the service themselves.
        services.AddSingleton<IPolyMetricClient>(_ =>
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ALGOVISION_POLYMETRIC_URL"))
                ? new ManagedPolyMetricClient()
                : new PolyMetricHttpClient());
        services.AddSingleton<IAssistantService>(_ => new AIService());
        services.AddSingleton<ReportingService>();

        services.AddScoped<AlgorithmLabUseCase>();
        services.AddScoped<IdeaToArchitectureUseCase>();
        services.AddScoped<RepositoryIntelligenceUseCase>();
        services.AddScoped<EngineeringAdvisorUseCase>();
        services.AddScoped<PlatformCoordinator>();

        return services.BuildServiceProvider();
    }
}
