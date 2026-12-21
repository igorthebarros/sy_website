using System.Text;
using Infrastructure.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Service.Domain.Entities;
using Service.Services;

namespace Tests;

public class TelegramServiceTests : IDisposable
{
    private const long AllowedUserId = 111222333;
    private const long OtherUserId = 999888777;

    private readonly string _storagePath =
        Path.Combine(Path.GetTempPath(), "sy-telegram-tests", Guid.NewGuid().ToString("N"));

    private readonly FakeTelegramClient _client = new();
    private readonly TestDatabase _db = new();

    public void Dispose()
    {
        _db.Dispose();

        if (Directory.Exists(_storagePath))
        {
            Directory.Delete(_storagePath, recursive: true);
        }
    }

    private TelegramService CreateService(string? allowedUserId = "111222333", IAlbumStore? store = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Telegram:BotToken"] = "test-token",
                ["Telegram:AllowedUserId"] = allowedUserId,
                ["Telegram:PhotoStoragePath"] = _storagePath,
            })
            .Build();

        return new TelegramService(
            NullLogger<TelegramService>.Instance,
            _client,
            store ?? new AlbumStore(_db.CreateContext()),
            config);
    }

    private static TelegramRequest TextUpdate(string text, long fromId = AllowedUserId, long chatId = AllowedUserId) =>
        new()
        {
            UpdateId = 1,
            Message = new TelegramMessage
            {
                From = new TelegramUser { Id = fromId },
                Chat = new TelegramChat { Id = chatId },
                Text = text,
            },
        };

    private static TelegramRequest PhotoUpdate(string largestFileId, long fromId = AllowedUserId, long chatId = AllowedUserId) =>
        new()
        {
            UpdateId = 2,
            Message = new TelegramMessage
            {
                From = new TelegramUser { Id = fromId },
                Chat = new TelegramChat { Id = chatId },
                Photo = new List<TelegramPhotoSize>
                {
                    new() { FileId = "thumb-" + largestFileId, Width = 90, Height = 60 },
                    new() { FileId = largestFileId, Width = 1280, Height = 853 },
                },
            },
        };

    private static TelegramRequest DocumentUpdate(string fileId, string fileName) =>
        new()
        {
            UpdateId = 3,
            Message = new TelegramMessage
            {
                From = new TelegramUser { Id = AllowedUserId },
                Chat = new TelegramChat { Id = AllowedUserId },
                Document = new TelegramDocument { FileId = fileId, FileName = fileName },
            },
        };

    private string[] FilesIn(string album) =>
        Directory.Exists(Path.Combine(_storagePath, album))
            ? Directory.GetFiles(Path.Combine(_storagePath, album))
            : Array.Empty<string>();

    [Fact]
    public async Task Webhook_IgnoresUpdatesFromUnauthorizedUser()
    {
        var service = CreateService();

        await service.Webhook(TextUpdate("/shoot intruder", fromId: OtherUserId));
        await service.Webhook(PhotoUpdate("intruder-photo", fromId: OtherUserId));

        Assert.Empty(_client.Calls);
        Assert.False(Directory.Exists(_storagePath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Webhook_IgnoresAllUpdatesWhenAllowedUserIdIsNotConfigured(string? allowedUserId)
    {
        var service = CreateService(allowedUserId);

        await service.Webhook(PhotoUpdate("photo-1"));

        Assert.Empty(_client.Calls);
        Assert.False(Directory.Exists(_storagePath));
    }

    [Fact]
    public async Task Webhook_ShootCommandRepliesWithSanitizedAlbumName()
    {
        var service = CreateService();

        await service.Webhook(TextUpdate("/shoot ../wedding"));

        var reply = Assert.Single(_client.SentMessages);
        Assert.Equal(AllowedUserId.ToString(), reply.ChatId);
        Assert.Contains("Album set to: -wedding", reply.Text);
    }

    [Fact]
    public async Task Webhook_SavesPhotosIntoTheActiveAlbumAndSwitchesAlbums()
    {
        var service = CreateService();

        await service.Webhook(TextUpdate("/shoot album-a"));
        await service.Webhook(PhotoUpdate("photo-a"));
        await service.Webhook(TextUpdate("/shoot album-b"));
        await service.Webhook(PhotoUpdate("photo-b"));

        var fileA = Assert.Single(FilesIn("album-a"));
        var fileB = Assert.Single(FilesIn("album-b"));
        Assert.Equal("bytes:photos/photo-a.jpg", File.ReadAllText(fileA));
        Assert.Equal("bytes:photos/photo-b.jpg", File.ReadAllText(fileB));
        Assert.Equal(2, _client.SentMessages.Count(m => m.Text.Contains("Photo saved.")));
    }

    [Fact]
    public async Task Webhook_KeepsActiveAlbumsSeparatePerChat()
    {
        var service = CreateService();
        const long otherChatId = 444555666;

        await service.Webhook(TextUpdate("/shoot chat-one"));
        await service.Webhook(TextUpdate("/shoot chat-two", chatId: otherChatId));
        await service.Webhook(PhotoUpdate("photo-1"));
        await service.Webhook(PhotoUpdate("photo-2", chatId: otherChatId));

        Assert.Single(FilesIn("chat-one"));
        Assert.Single(FilesIn("chat-two"));
    }

    [Fact]
    public async Task Webhook_SavesPhotoToDefaultAlbumWhenNoShootCommandWasSent()
    {
        var service = CreateService();

        await service.Webhook(PhotoUpdate("photo-1"));

        Assert.Single(FilesIn("default"));
    }

    [Fact]
    public async Task Webhook_DownloadsTheLargestPhotoSize()
    {
        var service = CreateService();

        await service.Webhook(PhotoUpdate("large-photo"));

        Assert.Contains(_client.Calls, c => c.Contains("getFile?file_id=large-photo"));
        Assert.DoesNotContain(_client.Calls, c => c.Contains("file_id=thumb-large-photo"));
    }

    [Fact]
    public async Task Webhook_SavesDocumentWithPathStrippedFromItsFileName()
    {
        var service = CreateService();

        await service.Webhook(TextUpdate("/shoot docs"));
        await service.Webhook(DocumentUpdate("doc-1", "../../escape.jpg"));

        var saved = Assert.Single(FilesIn("docs"));
        Assert.Equal("escape.jpg", Path.GetFileName(saved));
        Assert.False(File.Exists(Path.Combine(_storagePath, "..", "escape.jpg")));
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("uploaded successfully"));
    }

    [Fact]
    public async Task Webhook_RepliesWithFailureWhenDownloadFails()
    {
        var service = CreateService();
        _client.FailDownloads = true;

        await service.Webhook(PhotoUpdate("broken"));

        Assert.Empty(FilesIn("default"));
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    private sealed class FakeTelegramClient : ITelegramClient
    {
        public List<string> Calls { get; } = new();
        public List<(string ChatId, string Text)> SentMessages { get; } = new();
        public bool FailDownloads { get; set; }

        public Task<string> GetStringAsync(string url)
        {
            Calls.Add(url);

            if (FailDownloads)
            {
                throw new HttpRequestException("getFile failed");
            }

            var fileId = url[(url.IndexOf("file_id=", StringComparison.Ordinal) + "file_id=".Length)..];
            return Task.FromResult($$"""{ "ok": true, "result": { "file_path": "photos/{{fileId}}.jpg" } }""");
        }

        public Task<byte[]> GetByteArrayAsync(string url)
        {
            Calls.Add(url);
            var filePath = url[(url.IndexOf("test-token/", StringComparison.Ordinal) + "test-token/".Length)..];
            return Task.FromResult(Encoding.UTF8.GetBytes("bytes:" + filePath));
        }

        public async Task PostAsync(string url, HttpContent content)
        {
            Calls.Add(url);
            var form = await content.ReadAsStringAsync();
            var fields = form.Split('&')
                .Select(pair => pair.Split('=', 2))
                .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1].Replace('+', ' ')));
            SentMessages.Add((fields["chat_id"], fields["text"]));
        }
    }
}
