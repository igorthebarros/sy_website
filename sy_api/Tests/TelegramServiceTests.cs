using System.Text;
using System.Text.RegularExpressions;
using Infrastructure.Imaging;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Infrastructure.Telegram;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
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

    /// <summary>
    /// Builds a service on fresh DB contexts (like a new request scope or an API restart).
    /// </summary>
    private TelegramService CreateService(
        string? allowedUserId = "111222333",
        SyDbContext? serviceContext = null,
        SyDbContext? storeContext = null,
        IPhotoStorage? storage = null,
        IPhotoProcessor? processor = null)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Telegram:BotToken"] = "test-token",
                ["Telegram:AllowedUserId"] = allowedUserId,
            })
            .Build();

        return new TelegramService(
            NullLogger<TelegramService>.Instance,
            _client,
            new AlbumStore(storeContext ?? _db.CreateContext()),
            serviceContext ?? _db.CreateContext(),
            storage ?? new LocalPhotoStorage(_storagePath),
            processor ?? new SkiaPhotoProcessor(),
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

    private static TelegramRequest PhotoUpdate(
        string largestFileId,
        long fromId = AllowedUserId,
        long chatId = AllowedUserId,
        string? caption = null) =>
        new()
        {
            UpdateId = 2,
            Message = new TelegramMessage
            {
                From = new TelegramUser { Id = fromId },
                Chat = new TelegramChat { Id = chatId },
                Caption = caption,
                Photo = new List<TelegramPhotoSize>
                {
                    new() { FileId = "thumb-" + largestFileId, FileUniqueId = "u-thumb-" + largestFileId, Width = 90, Height = 60 },
                    new() { FileId = largestFileId, FileUniqueId = "u-" + largestFileId, Width = 1280, Height = 853 },
                },
            },
        };

    private static TelegramRequest DocumentUpdate(
        string fileId,
        string fileName,
        string? mimeType = "image/jpeg",
        string? caption = null) =>
        new()
        {
            UpdateId = 3,
            Message = new TelegramMessage
            {
                From = new TelegramUser { Id = AllowedUserId },
                Chat = new TelegramChat { Id = AllowedUserId },
                Caption = caption,
                Document = new TelegramDocument
                {
                    FileId = fileId,
                    FileUniqueId = "u-" + fileId,
                    FileName = fileName,
                    MimeType = mimeType,
                },
            },
        };

    /// <summary>Every file stored for the album (display variants and thumbnails).</summary>
    private string[] AllFilesIn(string album) =>
        Directory.Exists(Path.Combine(_storagePath, album))
            ? Directory.GetFiles(Path.Combine(_storagePath, album))
            : Array.Empty<string>();

    /// <summary>Display variants only: one per stored photo.</summary>
    private string[] FilesIn(string album) =>
        AllFilesIn(album).Where(f => !f.EndsWith("_thumb.jpg", StringComparison.Ordinal)).ToArray();

    private static byte[] ImageBytes(int width, int height, bool png = false) =>
        png ? TestImages.Png(width, height) : TestImages.Jpeg(width, height);

    private static SKSizeI ImageSize(string path) => TestImages.Size(File.ReadAllBytes(path));

    private List<Photo> PhotoRows()
    {
        using var context = _db.CreateContext();
        return context.Photos.OrderBy(p => p.Id).ToList();
    }

    [Fact]
    public async Task Webhook_IgnoresUpdatesFromUnauthorizedUser()
    {
        var service = CreateService();

        await service.Webhook(TextUpdate("/shoot intruder", fromId: OtherUserId));
        await service.Webhook(PhotoUpdate("intruder-photo", fromId: OtherUserId));

        Assert.Empty(_client.Calls);
        Assert.False(Directory.Exists(_storagePath));
        Assert.Empty(PhotoRows());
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
    public async Task Webhook_UpdatesAndClearsSelectedAlbumDescription()
    {
        await CreateService().Webhook(TextUpdate("/shoot album-a"));
        await CreateService().Webhook(TextUpdate("/description Ensaio de família em Curitiba."));

        using (var context = _db.CreateContext())
        {
            Assert.Equal("Ensaio de família em Curitiba.", Assert.Single(context.Photoshoots).Description);
        }

        await CreateService().Webhook(TextUpdate("/description clear"));

        using var verify = _db.CreateContext();
        Assert.Null(Assert.Single(verify.Photoshoots).Description);
        Assert.Contains(_client.SentMessages, message => message.Text == "✅ Album description updated.");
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
        Assert.Equal(new SKSizeI(50, 40), ImageSize(fileA));
        Assert.Equal(new SKSizeI(50, 40), ImageSize(fileB));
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
        Assert.Matches(new Regex("^[0-9a-f]{32}\\.jpg$"), Path.GetFileName(saved));
        Assert.Equal("escape.jpg", Assert.Single(PhotoRows()).OriginalFileName);
        Assert.False(File.Exists(Path.Combine(_storagePath, "..", "escape.jpg")));
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("uploaded successfully"));
    }

    [Fact]
    public async Task Webhook_RepliesWithFailureWhenDownloadFails()
    {
        var service = CreateService();
        _client.FailDownloads = true;

        await service.Webhook(PhotoUpdate("broken"));

        Assert.Empty(AllFilesIn("default"));
        Assert.Empty(PhotoRows());
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    [Fact]
    public async Task Webhook_PhotoCreatesRowInActiveAlbum()
    {
        var service = CreateService();

        await service.Webhook(TextUpdate("/shoot album-a"));
        await service.Webhook(PhotoUpdate("photo-a"));

        var row = Assert.Single(PhotoRows());
        Assert.Equal("image/jpeg", row.ContentType);
        Assert.StartsWith("album-a/", row.StorageKey);
        Assert.Null(row.OriginalFileName);
        Assert.True(row.SizeBytes > 0);
        Assert.Equal("u-photo-a", row.TelegramFileUniqueId);
    }

    [Fact]
    public async Task Webhook_PublishesPhotoAndDocumentCaptionsAsMetadata()
    {
        await CreateService().Webhook(TextUpdate("/shoot captions"));
        await CreateService().Webhook(PhotoUpdate("photo-caption", caption: "Retrato em luz natural."));
        await CreateService().Webhook(DocumentUpdate(
            "document-caption",
            "portrait.jpg",
            caption: "Ensaio de gestação em estúdio."));

        var photos = PhotoRows();
        Assert.Contains(photos, photo => photo.Caption == "Retrato em luz natural.");
        Assert.Contains(photos, photo => photo.Caption == "Ensaio de gestação em estúdio.");
    }

    [Fact]
    public async Task Webhook_DoesNotPublishOversizedCaptionButStillSavesThePhoto()
    {
        await CreateService().Webhook(TextUpdate("/shoot captions"));
        await CreateService().Webhook(PhotoUpdate("long-caption", caption: new string('x', 1025)));

        Assert.Single(FilesIn("captions"));
        Assert.Null(Assert.Single(PhotoRows()).Caption);
        Assert.Contains(
            _client.SentMessages,
            message => message.Text.Contains("caption exceeds 1024 characters"));
    }

    [Fact]
    public async Task Webhook_SameNamedDocumentsDoNotOverwrite()
    {
        var service = CreateService();

        await service.Webhook(DocumentUpdate("doc-1", "same.jpg"));
        await service.Webhook(DocumentUpdate("doc-2", "same.jpg"));

        Assert.Equal(2, FilesIn("default").Length);
        Assert.Equal(2, PhotoRows().Count);
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData(null)]
    public async Task Webhook_RejectsNonImageDocuments(string? mimeType)
    {
        var service = CreateService();

        await service.Webhook(DocumentUpdate("doc-1", "file.pdf", mimeType));

        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Only JPG, PNG or WEBP"));
        Assert.DoesNotContain(_client.Calls, c => c.Contains("getFile"));
        Assert.Empty(PhotoRows());
        Assert.False(Directory.Exists(_storagePath));
    }

    [Fact]
    public async Task Webhook_PngDocumentIsStoredAsJpeg()
    {
        var service = CreateService();
        _client.DownloadBytes = ImageBytes(30, 20, png: true);

        await service.Webhook(DocumentUpdate("doc-1", "picture.png", "image/png"));

        var row = Assert.Single(PhotoRows());
        Assert.EndsWith(".jpg", row.StorageKey);
        Assert.Equal("image/jpeg", row.ContentType);
        Assert.True(TestImages.IsJpeg(File.ReadAllBytes(Path.Combine(_storagePath, row.StorageKey))));
    }

    [Fact]
    public async Task Webhook_PhotoStoresDisplayAndThumbnailOnly()
    {
        await CreateService().Webhook(TextUpdate("/shoot a"));
        await CreateService().Webhook(PhotoUpdate("photo-1"));

        var names = AllFilesIn("a").Select(Path.GetFileName).OrderBy(n => n.Length).ToArray();
        Assert.Equal(2, names.Length);
        Assert.Matches(new Regex("^[0-9a-f]{32}\\.jpg$"), names[0]);
        Assert.Matches(new Regex("^[0-9a-f]{32}_thumb\\.jpg$"), names[1]);
        var row = Assert.Single(PhotoRows());
        Assert.EndsWith("_thumb.jpg", row.ThumbnailKey);
        Assert.Equal(50, row.Width);
        Assert.Equal(40, row.Height);
        Assert.Equal(new FileInfo(Path.Combine(_storagePath, row.StorageKey)).Length, row.SizeBytes);
    }

    [Fact]
    public async Task Webhook_ProcessingFailureRepliesFailureAndStoresNothing()
    {
        await CreateService(processor: new ThrowingProcessor()).Webhook(PhotoUpdate("photo-1"));

        Assert.Empty(AllFilesIn("default"));
        Assert.Empty(PhotoRows());
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    [Theory]
    [InlineData(20L * 1024 * 1024 + 1)]
    public async Task Webhook_DocumentOverTelegramLimitIsRejected(long size)
    {
        var update = DocumentUpdate("doc-big", "big.jpg");
        update.Message!.Document!.FileSize = size;

        await CreateService().Webhook(update);

        var reply = Assert.Single(_client.SentMessages);
        Assert.Equal("⚠️ File too large for the bot (max 20 MB). Please export a smaller version.", reply.Text);
        Assert.DoesNotContain(_client.Calls, c => c.Contains("getFile"));
        Assert.Empty(PhotoRows());
    }

    [Theory]
    [InlineData(20L * 1024 * 1024)]
    [InlineData(null)]
    public async Task Webhook_DocumentAtOrWithoutSizeIsAccepted(long? size)
    {
        var update = DocumentUpdate("doc-ok", "ok.jpg");
        update.Message!.Document!.FileSize = size;

        await CreateService().Webhook(update);

        Assert.Single(PhotoRows());
        Assert.Contains(_client.Calls, c => c.Contains("getFile"));
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("uploaded successfully"));
    }

    [Fact]
    public async Task Webhook_ThumbnailSaveFailureRemovesDisplayFileAndReportsFailure()
    {
        var storage = new ThrowingThumbnailStorage(new LocalPhotoStorage(_storagePath));

        await CreateService(storage: storage).Webhook(PhotoUpdate("photo-1"));

        Assert.Empty(AllFilesIn("default"));
        Assert.Empty(PhotoRows());
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    private sealed class ThrowingThumbnailStorage : IPhotoStorage
    {
        private readonly IPhotoStorage _inner;

        public ThrowingThumbnailStorage(IPhotoStorage inner) => _inner = inner;

        public Task SaveAsync(string key, Stream content, CancellationToken ct = default) =>
            key.EndsWith("_thumb.jpg", StringComparison.Ordinal)
                ? throw new IOException("simulated disk full")
                : _inner.SaveAsync(key, content, ct);

        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default) => _inner.OpenReadAsync(key, ct);

        public Task DeleteAsync(string key, CancellationToken ct = default) => _inner.DeleteAsync(key, ct);
    }

    [Fact]
    public async Task Webhook_DuplicateDeliveryIsStoredOnce()
    {
        await CreateService().Webhook(PhotoUpdate("photo-1"));
        await CreateService().Webhook(PhotoUpdate("photo-1"));

        Assert.Single(PhotoRows());
        Assert.Single(FilesIn("default"));
        Assert.Single(_client.Calls, c => c.Contains("getFile"));
        Assert.Equal(2, _client.SentMessages.Count(m => m.Text.Contains("Photo saved.")));
    }

    [Fact]
    public async Task Webhook_DatabaseFailureRemovesFileAndReportsFailure()
    {
        await CreateService().Webhook(TextUpdate("/shoot failing"));
        var failingContext = _db.CreateContext(new ThrowingSaveInterceptor());

        await CreateService(serviceContext: failingContext).Webhook(PhotoUpdate("photo-1"));

        Assert.Empty(AllFilesIn("failing"));
        Assert.DoesNotContain(AllFilesIn("failing"), f => f.EndsWith("_thumb.jpg"));
        Assert.Empty(PhotoRows());
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    [Fact]
    public async Task Webhook_PhotoAfterRestartLandsInChosenAlbum()
    {
        await CreateService().Webhook(TextUpdate("/shoot keep"));

        await CreateService().Webhook(PhotoUpdate("photo-1"));

        Assert.Single(FilesIn("keep"));
        Assert.Empty(AllFilesIn("default"));
    }

    [Fact]
    public async Task Webhook_ConcurrentDuplicateDeliveryRepliesSaved()
    {
        // While the first delivery is still downloading, a re-delivered copy of the same
        // update finishes first and records the photo.
        _client.OnDownload = () =>
        {
            _client.OnDownload = null;
            using var competing = _db.CreateContext();
            var album = competing.Photoshoots.SingleOrDefault(a => a.Name == AlbumNames.Default)
                ?? new Photoshoot { Name = AlbumNames.Default, CreatedAt = DateTime.UtcNow };
            competing.Photos.Add(new Photo
            {
                Photoshoot = album,
                StorageKey = "default/competing.jpg",
                ContentType = "image/jpeg",
                SizeBytes = 1,
                UploadedAt = DateTime.UtcNow,
                TelegramFileUniqueId = "u-photo-1",
            });
            competing.SaveChanges();
        };

        await CreateService().Webhook(PhotoUpdate("photo-1"));

        Assert.Single(PhotoRows());
        Assert.Empty(AllFilesIn("default"));
        var reply = Assert.Single(_client.SentMessages);
        Assert.Contains("Photo saved.", reply.Text);
    }

    [Fact]
    public async Task Webhook_ShootDatabaseFailureRepliesInsteadOfThrowing()
    {
        var failingStore = _db.CreateContext(new ThrowingSaveInterceptor());

        await CreateService(storeContext: failingStore).Webhook(TextUpdate("/shoot novo"));

        var reply = Assert.Single(_client.SentMessages);
        Assert.Contains("Failed to set the album.", reply.Text);
    }

    [Fact]
    public async Task Webhook_DuplicateCheckDatabaseFailureRepliesInsteadOfThrowing()
    {
        var failingReads = _db.CreateContext(new ThrowingReaderInterceptor());

        await CreateService(serviceContext: failingReads).Webhook(PhotoUpdate("photo-1"));

        Assert.Empty(AllFilesIn("default"));
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    [Fact]
    public async Task Webhook_CleanupFailureRepliesInsteadOfThrowing()
    {
        await CreateService().Webhook(TextUpdate("/shoot failing"));
        var failingContext = _db.CreateContext(new ThrowingSaveInterceptor());
        var storage = new ThrowingDeleteStorage(new LocalPhotoStorage(_storagePath));

        await CreateService(serviceContext: failingContext, storage: storage).Webhook(PhotoUpdate("photo-1"));

        Assert.Empty(PhotoRows());
        Assert.Contains(_client.SentMessages, m => m.Text.Contains("Failed to save the photo."));
    }

    [Fact]
    public async Task Webhook_SamePhotoSentToAnotherAlbumIsAddedThere()
    {
        await CreateService().Webhook(TextUpdate("/shoot portfolio"));
        await CreateService().Webhook(PhotoUpdate("photo-x"));
        await CreateService().Webhook(TextUpdate("/shoot destaques"));
        await CreateService().Webhook(PhotoUpdate("photo-x"));

        Assert.Single(FilesIn("portfolio"));
        Assert.Single(FilesIn("destaques"));
        Assert.Equal(2, PhotoRows().Count);
    }

    private sealed class ThrowingReaderInterceptor : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command,
            CommandEventData eventData,
            InterceptionResult<System.Data.Common.DbDataReader> result,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("simulated database read failure");
    }

    private sealed class ThrowingDeleteStorage : IPhotoStorage
    {
        private readonly IPhotoStorage _inner;

        public ThrowingDeleteStorage(IPhotoStorage inner) => _inner = inner;

        public Task SaveAsync(string key, Stream content, CancellationToken ct = default) => _inner.SaveAsync(key, content, ct);

        public Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default) => _inner.OpenReadAsync(key, ct);

        public Task DeleteAsync(string key, CancellationToken ct = default) =>
            throw new IOException("simulated locked file");
    }

    private sealed class ThrowingProcessor : IPhotoProcessor
    {
        public ProcessedPhoto Process(byte[] input) => throw new PhotoProcessingException("simulated processing failure");
    }

    private sealed class ThrowingSaveInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("simulated database failure");
    }

    private sealed class FakeTelegramClient : ITelegramClient
    {
        public List<string> Calls { get; } = new();
        public List<(string ChatId, string Text)> SentMessages { get; } = new();
        public bool FailDownloads { get; set; }
        public Action? OnDownload { get; set; }
        public byte[] DownloadBytes { get; set; } = ImageBytes(50, 40);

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
            OnDownload?.Invoke();
            return Task.FromResult(DownloadBytes);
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
