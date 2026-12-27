using System.Net;
using System.Text;
using System.Text.Json;
using AlgoVision.AI.Configuration;
using AlgoVision.AI.Services;
using AlgoVision.Application.Commands;
using AlgoVision.Application.UseCases;
using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AlgoVision.Business.Tests;

/// <summary>Provider behaviour is tested against a fake HTTP handler; no request leaves the machine.</summary>
public class AIServiceTests
{
    private const string Key = "test-key-123";

    private sealed class FakeHandler(Func<CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        public List<(string Url, string Body, string? ApiKeyHeader, string? Authorization)> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.ToString(), await request.Content!.ReadAsStringAsync(cancellationToken),
                request.Headers.TryGetValues("x-goog-api-key", out var keys) ? keys.Single() : null,
                request.Headers.Authorization?.ToString()));
            return await respond(cancellationToken);
        }
    }

    private static FakeHandler Returns(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(_ => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") }));

    private static AIService Create(FakeHandler handler, AIProviderType provider = AIProviderType.Gemini, int timeoutSeconds = 5) =>
        new(new AIConfig { Provider = provider, ApiKey = Key, Endpoint = "https://ai.test", ModelName = "test-model", TimeoutSeconds = timeoutSeconds },
            new HttpClient(handler));

    private const string GeminiOk = """{"candidates":[{"content":{"parts":[{"text":"Merhaba "},{"text":"dünya"}]}}]}""";

    private static AIRequest FollowUp => new()
    {
        Prompt = "Peki en kötü durumu?",
        History = [("user", "Quick Sort nedir?"), ("assistant", "Bölerek sıralar.")]
    };

    [Fact]
    public async Task Gemini_Success_SendsHistoryAndJoinsAnswerParts()
    {
        var handler = Returns(GeminiOk);
        var response = await Create(handler).SendPromptAsync(FollowUp);

        Assert.False(response.IsFallback);
        Assert.Equal("Merhaba dünya", response.Content);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(Key, request.ApiKeyHeader);
        Assert.DoesNotContain(Key, request.Url);
        using var body = JsonDocument.Parse(request.Body);
        var turns = body.RootElement.GetProperty("contents").EnumerateArray()
            .Select(c => (c.GetProperty("role").GetString(), c.GetProperty("parts")[0].GetProperty("text").GetString()));
        Assert.Equal(new (string?, string?)[] { ("user", "Quick Sort nedir?"), ("model", "Bölerek sıralar."), ("user", "Peki en kötü durumu?") }, turns);
    }

    [Fact]
    public async Task OpenAI_Success_SendsHistory()
    {
        var handler = Returns("""{"choices":[{"message":{"content":"Tamam"}}]}""");
        var response = await Create(handler, AIProviderType.OpenAI).SendPromptAsync(FollowUp);

        Assert.Equal(("Tamam", false), (response.Content, response.IsFallback));
        var request = Assert.Single(handler.Requests);
        Assert.Equal($"Bearer {Key}", request.Authorization);
        using var body = JsonDocument.Parse(request.Body);
        Assert.Equal(new[] { "system", "user", "assistant", "user" },
            body.RootElement.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()));
    }

    [Fact]
    public async Task LongHistory_KeepsNewestTurns_StartingWithUser()
    {
        var handler = Returns(GeminiOk);
        var history = Enumerable.Range(0, 31).Select(i => (i % 2 == 0 ? "user" : "assistant", $"m{i}")).ToList();
        await Create(handler).SendPromptAsync(new AIRequest { Prompt = "yeni", History = history });

        using var body = JsonDocument.Parse(handler.Requests[0].Body);
        var texts = body.RootElement.GetProperty("contents").EnumerateArray()
            .Select(c => c.GetProperty("parts")[0].GetProperty("text").GetString()).ToList();
        Assert.Equal(new[] { "m22", "m23", "m24", "m25", "m26", "m27", "m28", "m29", "m30", "yeni" }, texts);
    }

    [Fact]
    public async Task Timeout_FallsBackWithReason()
    {
        var handler = new FakeHandler(async ct => { await Task.Delay(Timeout.Infinite, ct); return new HttpResponseMessage(); });
        var response = await Create(handler, timeoutSeconds: 1).SendPromptAsync(FollowUp);
        Assert.True(response.IsFallback);
        Assert.Contains("zaman aşımına", response.Content);
    }

    [Fact]
    public async Task CallerCancellation_IsNotReportedAsAnAnswer()
    {
        var handler = new FakeHandler(async ct => { await Task.Delay(Timeout.Infinite, ct); return new HttpResponseMessage(); });
        using var cts = new CancellationTokenSource(100);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(handler).SendPromptAsync(FollowUp, cts.Token));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "'test-model' modeli bulunamadı")]
    [InlineData(HttpStatusCode.BadRequest, "API anahtarı geçersiz")]
    [InlineData(HttpStatusCode.Forbidden, "API anahtarı geçersiz")]
    [InlineData(HttpStatusCode.TooManyRequests, "kotası doldu")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "HTTP 503")]
    public async Task HttpErrors_FallBackWithReason_WithoutLeakingKey(HttpStatusCode status, string expected)
    {
        var response = await Create(Returns("{}", status)).SendPromptAsync(FollowUp);
        Assert.True(response.IsFallback);
        Assert.Contains(expected, response.Content);
        Assert.DoesNotContain(Key, response.Content);
    }

    [Fact]
    public async Task ConnectionError_FallsBack()
    {
        var response = await Create(new FakeHandler(_ => throw new HttpRequestException("bağlantı yok"))).SendPromptAsync(FollowUp);
        Assert.True(response.IsFallback);
        Assert.Contains("bağlantı yok", response.Content);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
    public async Task EmptyOrBlockedAnswer_FallsBack(string json)
    {
        var response = await Create(Returns(json)).SendPromptAsync(FollowUp);
        Assert.True(response.IsFallback);
        Assert.Contains("boş yanıt", response.Content);
    }

    [Fact]
    public async Task Advisor_SendsStoredConversation_AndRejectsOtherUsers()
    {
        // In-memory SQLite lives as long as this connection stays open.
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var ctx = new AlgoVisionDbContext(new DbContextOptionsBuilder<AlgoVisionDbContext>().UseSqlite(connection).Options);
        await ctx.Database.EnsureCreatedAsync();
        var uow = new UnitOfWork(ctx);
        var user = await new AuthenticationService(uow).RegisterAsync(new UserRegisterDto("aiuser", "ai@example.com", "Password123!", "AI"));

        var handler = Returns(GeminiOk);
        var useCase = new EngineeringAdvisorUseCase(Create(handler), new ConversationService(uow));
        var finding = new FindingDto { FindingId = "F-1", Title = "Uzun metot" };
        AskAdvisorCommand Ask(int userId, int? conversationId, string prompt) =>
            new(userId, conversationId, prompt, AdvisorContextType.RepositoryFinding, null, null, null, finding, null);

        var (id, _) = await useCase.AskAsync(Ask(user.Id, null, "ilk soru"));
        await useCase.AskAsync(Ask(user.Id, id, "ikinci soru"));

        using var body = JsonDocument.Parse(handler.Requests[1].Body);
        var texts = body.RootElement.GetProperty("contents").EnumerateArray()
            .Select(c => c.GetProperty("parts")[0].GetProperty("text").GetString()!).ToList();
        Assert.Equal(3, texts.Count);
        Assert.Equal(new[] { "ilk soru", "Merhaba dünya" }, texts.Take(2));
        Assert.Contains("ikinci soru", texts[2]);

        await Assert.ThrowsAsync<EntityNotFoundException>(() => useCase.AskAsync(Ask(user.Id + 1, id, "başkasının sohbeti")));
        Assert.Equal(2, handler.Requests.Count);
    }
}
