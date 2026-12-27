using AlgoVision.Analysis.Contracts.Models;
using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Business.Managers;
using AlgoVision.Business.Validators;
using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Security;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.Engine.Simulation;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AlgoVision.Business.Tests;

public class BusinessTests
{
    private static (AlgoVisionDbContext Ctx, UnitOfWork Uow, string DbFile) CreateTempDb()
    {
        var dbFile = Path.Combine(Path.GetTempPath(), $"algovision_test_{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<AlgoVisionDbContext>()
            .UseSqlite($"Data Source={dbFile}")
            .Options;
        var ctx = new AlgoVisionDbContext(options);
        DbInitializer.InitializeAsync(ctx).GetAwaiter().GetResult();
        return (ctx, new UnitOfWork(ctx), dbFile);
    }

    private static void CleanupDb(AlgoVisionDbContext ctx, string dbFile)
    {
        // Tüm bağlantıları explicit kapatmak için Database connection'u kapat
        ctx.Database.CloseConnection();
        ctx.Dispose();

        // SQLite connection ve WAL files'ı release etmek için biraz zaman ver
        System.Threading.Thread.Sleep(200);

        // Veritabanı file'ı ve ilişkili WAL/SHM files'ları sil
        try
        {
            if (File.Exists(dbFile)) File.Delete(dbFile);

            var walFile = $"{dbFile}-wal";
            if (File.Exists(walFile)) File.Delete(walFile);

            var shmFile = $"{dbFile}-shm";
            if (File.Exists(shmFile)) File.Delete(shmFile);
        }
        catch (IOException)
        {
            // Dosya başka bir process tarafından kullanılıyorsa, silemeyebiliriz.
            // Temp klasöründe olduğu için sistem temizliği sırasında silinecektir.
        }
    }

    [Fact]
    public void PasswordHasher_SaltsAndVerifiesCorrectly()
    {
        var h1 = AuthenticationService.HashPassword("StrongPass!1");
        var h2 = AuthenticationService.HashPassword("StrongPass!1");
        Assert.NotEqual(h1, h2);
        Assert.StartsWith("pbkdf2-sha256$", h1);
        Assert.True(PasswordHasher.Verify("StrongPass!1", h1));
        Assert.False(PasswordHasher.Verify("Wrong", h1));
    }

    [Fact]
    public async Task Auth_AlgorithmCrud_Dataset_And_SimulationPersistence_WorkEndToEnd()
    {
        var (ctx, uow, dbFile) = CreateTempDb();
        try
        {
            var auth = new AuthenticationService(uow);
            var user = await auth.RegisterAsync(new UserRegisterDto("tester", "tester@example.com", "Password123!", "Tester"));
            var loggedIn = await auth.LoginAsync("tester", "Password123!");
            Assert.Equal(user.Id, loggedIn.Id);
            await Assert.ThrowsAsync<ValidationException>(() => auth.LoginAsync("tester", "WrongPass!"));

            var algoSvc = new AlgorithmService(uow);
            var seeded = await algoSvc.GetAllAlgorithmsAsync();
            Assert.True(seeded.Count >= 19);

            var cats = await algoSvc.GetAllCategoriesAsync();
            var added = await algoSvc.AddAlgorithmAsync(cats[0].Id, "Custom Sort", "Desc", "code", "Ω(n)", "Θ(n)", "O(n)", "O(1)", AlgorithmType.BubbleSort);
            Assert.Single(await algoSvc.SearchAlgorithmsAsync("Custom Sort"));
            await algoSvc.DeleteAlgorithmAsync(added.Id);

            var dsSvc = new DatasetService(uow);
            var ds = await dsSvc.SaveDatasetAsync(user.Id, "Sample", "[5,3,1]", "Array", 3);
            Assert.Single(await dsSvc.GetUserDatasetsAsync(user.Id));

            var simEngine = new SimulationEngine();
            var steps = simEngine.SetupSimulation(AlgorithmType.BubbleSort, new[] { 5, 3, 1 });
            var historySvc = new SimulationHistoryService(uow);
            var savedSim = await historySvc.SaveSimulationAsync(user.Id, AlgorithmType.BubbleSort, ds.Id, steps, simEngine.LastPerformance!, "Test Run");

            var replayed = await historySvc.LoadSimulationStepsAsync(savedSim.Id);
            Assert.Equal(steps.Count, replayed.Count);

            var convSvc = new ConversationService(uow);
            var conv = await convSvc.StartConversationAsync(user.Id, "Sohbet");
            await convSvc.AddMessageAsync(conv.Id, "user", "Merhaba");
            var loadedConv = await convSvc.GetConversationWithMessagesAsync(conv.Id);
            Assert.Single(loadedConv!.Messages);
        }
        finally
        {
            CleanupDb(ctx, dbFile);
        }
    }

    [Fact]
    public async Task Datasets_And_History_CanBeUpdatedReopenedAndDeleted()
    {
        var (ctx, uow, dbFile) = CreateTempDb();
        try
        {
            var auth = new AuthenticationService(uow);
            var user = await auth.RegisterAsync(new UserRegisterDto("history", "history@example.com", "Password123!", "History"));
            var otherId = user.Id + 1000;

            // Dataset: update, then delete while a simulation still references it
            var datasets = new DatasetService(uow);
            var ds = await datasets.SaveDatasetAsync(user.Id, "Eski", "[3,1]", "Array", 2);
            await datasets.UpdateDatasetAsync(ds.Id, "Yeni", "[3,1,2]", 3);
            var updated = Assert.Single(await datasets.GetUserDatasetsAsync(user.Id));
            Assert.Equal(("Yeni", "[3,1,2]", 3), (updated.Name, updated.Data, updated.ElementCount));

            var engine = new SimulationEngine();
            var steps = engine.SetupSimulation(AlgorithmType.BstDelete, new[] { 3, 1, 2 });
            var history = new SimulationHistoryService(uow);
            var sim = await history.SaveSimulationAsync(user.Id, AlgorithmType.BstDelete, ds.Id, steps, engine.LastPerformance!);
            await datasets.DeleteDatasetAsync(ds.Id);
            Assert.Null(Assert.Single(await history.GetUserSimulationsAsync(user.Id)).Sim.DatasetId);

            await history.DeleteSimulationAsync(sim.Id);
            Assert.Empty(await history.GetUserSimulationsAsync(user.Id));
            Assert.Empty(await history.LoadSimulationStepsAsync(sim.Id));

            // Conversation
            var conversations = new ConversationService(uow);
            var conv = await conversations.StartConversationAsync(user.Id, "Sohbet");
            await conversations.AddMessageAsync(conv.Id, "user", "Merhaba");
            await Assert.ThrowsAsync<EntityNotFoundException>(() => conversations.DeleteConversationAsync(otherId, conv.Id));
            await conversations.DeleteConversationAsync(user.Id, conv.Id);
            Assert.Empty(await conversations.GetUserConversationsAsync(user.Id));

            // Repository analysis
            var projects = new ProjectAnalysisManager(uow);
            var original = new AnalysisResponse
            {
                EngineVersion = "Test",
                LanguageInventory = { new LanguageInventoryItem { Language = "C#", FileCount = 2 } },
                Warnings = { "ilk", "ikinci" }
            };
            original.Metrics.QualityScore = 71.5;
            original.DependencyGraph.Nodes.Add(new DependencyNodeModel { Id = "UI" });
            original.Findings.Add(new FindingContract
            {
                FindingId = "F-1", Category = "Security", Title = "Bulgu", Severity = "High", Confidence = "Low",
                Location = new FindingLocationModel { FilePath = "a.cs", StartLine = 4 }
            });
            var (project, _, _) = await projects.SaveAnalysisAsync(user.Id, "Proje", AnalysisSourceType.LocalDirectory, "C:/x", original);
            var (_, reopened, findings) = await projects.LoadLatestAnalysisAsync(user.Id, project.Id);
            Assert.Equal(71.5, reopened.Metrics.QualityScore);
            Assert.Equal("C#", Assert.Single(reopened.LanguageInventory).Language);
            Assert.Equal("UI", Assert.Single(reopened.DependencyGraph.Nodes).Id);
            Assert.Equal(original.Warnings, reopened.Warnings);
            Assert.Equal(("Security", "High", 4), (reopened.Findings[0].Category, reopened.Findings[0].Severity, reopened.Findings[0].Location.StartLine));
            Assert.Single(findings);
            await Assert.ThrowsAsync<EntityNotFoundException>(() => projects.LoadLatestAnalysisAsync(otherId, project.Id));
            await projects.DeleteProjectAsync(user.Id, project.Id);
            Assert.Empty(await projects.GetUserProjectsAsync(user.Id));

            // Idea session
            var ideas = new IdeaSessionManager(uow);
            var idea = await ideas.SaveIdeaSessionAsync(user.Id, new IdeaAnalysisResultDto
            {
                Title = "Fikir", ProblemStatement = "Sorun", NeedsClarification = true, FunctionalRequirements = { "FR" },
                Options = { new DesignOptionDto { OptionName = "A", Pros = { "hızlı" } }, new DesignOptionDto { OptionName = "B" } }
            });
            var loadedIdea = await ideas.LoadIdeaSessionAsync(user.Id, idea.IdeaSessionId);
            Assert.True(loadedIdea.NeedsClarification);
            Assert.Equal(new[] { "A", "B" }, loadedIdea.Options.Select(o => o.OptionName));
            Assert.Equal("hızlı", Assert.Single(loadedIdea.Options[0].Pros));
            await ideas.DeleteIdeaSessionAsync(user.Id, idea.IdeaSessionId);
            Assert.Empty(await ideas.GetUserIdeaSessionsAsync(user.Id));
        }
        finally
        {
            // Pooled connections keep the file open after the context is disposed.
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            CleanupDb(ctx, dbFile);
        }
    }

    [Theory]
    [InlineData("5, 3;1 -2", new[] { 5, 3, 1, -2 })]
    [InlineData("[4,2]", new[] { 4, 2 })]
    public void ParseIntegerList_AcceptsCommonSeparators(string text, int[] expected) =>
        Assert.Equal(expected, InputValidators.ParseIntegerList(text));

    [Theory]
    [InlineData("")]
    [InlineData("1, a")]
    [InlineData("99999999999")]
    public void ParseIntegerList_RejectsInvalidInput(string text) =>
        Assert.Throws<ValidationException>(() => InputValidators.ParseIntegerList(text));

    [Fact]
    public void ComparisonService_IdentifiesBestPerformers()
    {
        var svc = new ComparisonService();
        var cmp = svc.Compare(new[]
        {
            new BenchmarkResultItemDto("Bubble Sort", AlgorithmType.BubbleSort, 500, DatasetDistribution.Random, 12.5, 90000, 45000, 135000, 64, "Θ(n²)"),
            new BenchmarkResultItemDto("Merge Sort", AlgorithmType.MergeSort, 500, DatasetDistribution.Random, 0.4, 3800, 4000, 7800, 2000, "Θ(n log n)")
        });
        Assert.Equal("Merge Sort", cmp.FastestAlgorithm);
        Assert.Equal("Merge Sort", cmp.FewestComparisonsAlgorithm);
        Assert.Equal("Bubble Sort", cmp.LowestMemoryAlgorithm);
    }
}
