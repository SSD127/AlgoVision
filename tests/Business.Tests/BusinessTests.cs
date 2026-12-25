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
        ctx.Dispose();
        if (File.Exists(dbFile)) File.Delete(dbFile);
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
