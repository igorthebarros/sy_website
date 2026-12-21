using System.Text.Json;
using API.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Service.Domain.Entities;
using Service.Services;

namespace Tests;

public class TelegramControllerTests
{
    private const string Header = "X-Telegram-Bot-Api-Secret-Token";
    private const string Secret = "expected-secret";

    private readonly RecordingTelegramService _service = new();

    private TelegramController CreateController(string? configuredSecret, string? providedSecret)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Telegram:WebhookSecretToken"] = configuredSecret,
            })
            .Build();

        var httpContext = new DefaultHttpContext();
        if (providedSecret is not null)
        {
            httpContext.Request.Headers[Header] = providedSecret;
        }

        return new TelegramController(NullLogger<TelegramController>.Instance, _service, config)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
        };
    }

    private static JsonElement Payload() =>
        JsonDocument.Parse("""
        { "update_id": 1, "message": { "message_id": 2, "from": { "id": 3 }, "chat": { "id": 3 }, "text": "/shoot x" } }
        """).RootElement;

    [Fact]
    public async Task Webhook_ProcessesUpdateWhenSecretMatches()
    {
        var controller = CreateController(Secret, Secret);

        var result = await controller.Webhook(Payload());

        Assert.IsType<OkResult>(result);
        var update = Assert.Single(_service.Updates);
        Assert.Equal("/shoot x", update.Message?.Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("wrong-secret")]
    [InlineData("expected-secreT")]
    public async Task Webhook_RejectsMissingOrInvalidSecret(string? providedSecret)
    {
        var controller = CreateController(Secret, providedSecret);

        var result = await controller.Webhook(Payload());

        Assert.IsType<UnauthorizedResult>(result);
        Assert.Empty(_service.Updates);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Webhook_RejectsEverythingWhenSecretIsNotConfigured(string? configuredSecret)
    {
        var controller = CreateController(configuredSecret, "anything");

        var result = await controller.Webhook(Payload());

        Assert.IsType<UnauthorizedResult>(result);
        Assert.Empty(_service.Updates);
    }

    private sealed class RecordingTelegramService : ITelegramService
    {
        public List<TelegramRequest> Updates { get; } = new();

        public Task Webhook(TelegramRequest update)
        {
            Updates.Add(update);
            return Task.CompletedTask;
        }
    }
}
