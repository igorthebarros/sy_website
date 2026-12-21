using System.Text.Json;
using Infrastructure.Persistence;
using Infrastructure.Storage;
using Infrastructure.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Service.Domain.Entities;

namespace Service.Services
{
    public interface ITelegramService
    {
        Task Webhook(TelegramRequest update);
    }

    public class TelegramService : ITelegramService
    {
        private const string PhotoSavedReply = "📸 Photo saved.";
        private const string PhotoFailedReply = "⚠️ Failed to save the photo.";
        private const string DocumentSavedReply = "✅ Photo uploaded successfully.";
        private const string DocumentFailedReply = "⚠️ Failed to save the uploaded file.";
        private const string UnsupportedDocumentReply = "⚠️ Only JPG, PNG or WEBP images are accepted.";
        private const string ShootFailedReply = "⚠️ Failed to set the album. Please try again.";

        private static readonly IReadOnlyDictionary<string, string> AcceptedImageTypes =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["image/jpeg"] = ".jpg",
                ["image/png"] = ".png",
                ["image/webp"] = ".webp",
            };

        private readonly ILogger _logger;
        private readonly ITelegramClient _client;
        private readonly IAlbumStore _albumStore;
        private readonly SyDbContext _db;
        private readonly IPhotoStorage _storage;
        private readonly string ALLOWED_USER_ID;
        private readonly string TOKEN;
        private readonly string FILE_URL = "https://api.telegram.org/file/bot{0}/{1}";
        private readonly string GET_FILE_INFO_URL = "https://api.telegram.org/bot{0}/getFile?file_id={1}";
        private readonly string SEND_MESSAGE_URL = "https://api.telegram.org/bot{0}/sendMessage";

        public TelegramService(
            ILogger<TelegramService> logger,
            ITelegramClient client,
            IAlbumStore albumStore,
            SyDbContext db,
            IPhotoStorage storage,
            IConfiguration config)
        {
            _logger = logger;
            _client = client;
            _albumStore = albumStore;
            _db = db;
            _storage = storage;

            ALLOWED_USER_ID = config["Telegram:AllowedUserId"] ?? string.Empty;
            TOKEN = config["Telegram:BotToken"] ?? string.Empty;
        }

        private string Format(string route, params object[] args)
            => string.Format(route, args);

        public async Task Webhook(TelegramRequest update)
        {
            var message = update.Message;

            if (message is null)
            {
                _logger.LogInformation(
                    "Ignoring Telegram update {UpdateId} without a message payload",
                    update.UpdateId);
                return;
            }

            var fromId = message.From?.Id.ToString() ?? string.Empty;
            var chatId = message.Chat?.Id.ToString() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(ALLOWED_USER_ID) ||
                fromId != ALLOWED_USER_ID)
            {
                _logger.LogWarning(
                    "Ignoring Telegram update from unauthorized user id {FromId}",
                    fromId);
                return;
            }

            if (string.IsNullOrWhiteSpace(chatId))
            {
                _logger.LogWarning(
                    "Ignoring Telegram update {UpdateId} without a chat id",
                    update.UpdateId);
                return;
            }

            // Handle commands
            if (!string.IsNullOrEmpty(message.Text) &&
                message.Text.StartsWith("/shoot"))
            {
                var album = message.Text.Replace("/shoot", "").Trim();

                Photoshoot? activeAlbum = null;
                try
                {
                    activeAlbum = await _albumStore.SetActiveAlbumAsync(chatId, album);
                }
                catch (Exception e)
                {
                    _logger.LogError(e, "Failed to set the active album for chat {ChatId}", chatId);
                }

                if (activeAlbum is null)
                {
                    await TrySendReply(chatId, ShootFailedReply, fileId: null);
                }
                else
                {
                    _logger.LogInformation(
                        "Set active album for chat {ChatId} to {Album}", chatId, activeAlbum.Name);

                    await TrySendReply(chatId, $"📷 Album set to: {activeAlbum.Name}", fileId: null);
                }
            }

            // Handle uploaded files
            var document = message.Document;
            if (!string.IsNullOrWhiteSpace(document?.FileId))
            {
                if (string.IsNullOrWhiteSpace(document.MimeType) ||
                    !AcceptedImageTypes.ContainsKey(document.MimeType))
                {
                    _logger.LogInformation(
                        "Rejecting Telegram document {FileId} with unsupported type {MimeType}",
                        document.FileId, document.MimeType);

                    await TrySendReply(chatId, UnsupportedDocumentReply, document.FileId);
                }
                else
                {
                    var savedDocument = await SaveUploadAsync(
                        chatId,
                        document.FileId,
                        document.FileUniqueId,
                        document.MimeType.ToLowerInvariant(),
                        Path.GetFileName(document.FileName));

                    await TrySendReply(chatId, savedDocument ? DocumentSavedReply : DocumentFailedReply, document.FileId);
                }
            }

            // Handle photos
            if (message.Photo != null && message.Photo.Any())
            {
                var photo = message.Photo.Last(); // highest resolution

                var savedPhoto = await SaveUploadAsync(
                    chatId,
                    photo.FileId,
                    photo.FileUniqueId,
                    "image/jpeg",
                    originalFileName: null);

                await TrySendReply(chatId, savedPhoto ? PhotoSavedReply : PhotoFailedReply, photo.FileId);
            }
        }

        /// <summary>
        /// Downloads a Telegram file into the chat's active album and records it.
        /// Returns true when the file is stored (or was already stored by an earlier delivery).
        /// </summary>
        private async Task<bool> SaveUploadAsync(
            string chatId, string fileId, string fileUniqueId, string contentType, string? originalFileName)
        {
            var uniqueId = string.IsNullOrWhiteSpace(fileUniqueId) ? fileId : fileUniqueId;

            byte[] bytes;
            Photoshoot album;
            try
            {
                album = await _albumStore.GetActiveAlbumAsync(chatId);

                // Telegram re-delivers an update when the webhook times out or fails.
                // The same file may still be added to a different album.
                if (await IsStoredInAlbumAsync(album.Id, uniqueId))
                {
                    _logger.LogInformation(
                        "Telegram file {FileUniqueId} already stored in album {AlbumId}; ignoring duplicate delivery",
                        uniqueId, album.Id);
                    return true;
                }

                bytes = await DownloadFile(TOKEN, fileId);
            }
            catch (Exception e)
            {
                _logger.LogError(e,
                    "Failed to download Telegram file {FileId} for chat {ChatId}", fileId, chatId);
                return false;
            }

            var key = $"{album.Name}/{Guid.NewGuid():N}{AcceptedImageTypes[contentType]}";

            try
            {
                await _storage.SaveAsync(key, new MemoryStream(bytes));
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to store Telegram file {FileId} as {Key}", fileId, key);
                return false;
            }

            var photo = new Photo
            {
                PhotoshootId = album.Id,
                StorageKey = key,
                OriginalFileName = string.IsNullOrWhiteSpace(originalFileName) ? null : originalFileName,
                ContentType = contentType,
                SizeBytes = bytes.LongLength,
                UploadedAt = DateTime.UtcNow,
                TelegramFileUniqueId = uniqueId,
            };

            try
            {
                _db.Photos.Add(photo);
                await _db.SaveChangesAsync();
            }
            catch (Exception e)
            {
                _db.Entry(photo).State = EntityState.Detached;

                try
                {
                    await _storage.DeleteAsync(key);
                }
                catch (Exception deleteError)
                {
                    _logger.LogError(deleteError, "Failed to remove unrecorded file {Key}", key);
                }

                // A concurrent re-delivery of the same update may have recorded this file
                // while we were downloading; then the photo is stored and this is a success.
                try
                {
                    if (await IsStoredInAlbumAsync(album.Id, uniqueId))
                    {
                        _logger.LogInformation(
                            "Telegram file {FileUniqueId} was stored by a concurrent delivery; removed duplicate {Key}",
                            uniqueId, key);
                        return true;
                    }
                }
                catch (Exception recheckError)
                {
                    _logger.LogError(recheckError, "Failed to re-check Telegram file {FileUniqueId}", uniqueId);
                }

                _logger.LogError(e, "Failed to record Telegram file {FileId}; removed {Key}", fileId, key);
                return false;
            }

            _logger.LogInformation(
                "Saved Telegram file {FileId} as photo {PhotoId} in album {AlbumId}", fileId, photo.Id, album.Id);
            return true;
        }

        private async Task<byte[]> DownloadFile(string token, string fileId)
        {
            var fileInfoUrl = Format(GET_FILE_INFO_URL, token, fileId);

            var fileInfoResponse = await _client.GetStringAsync(fileInfoUrl);

            var fileInfo = JsonSerializer.Deserialize<TelegramFileResponse>(fileInfoResponse);

            var filePath = fileInfo?.Result.FilePath;

            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new InvalidOperationException("Telegram getFile response did not contain result.file_path.");
            }

            var fileUrl = Format(FILE_URL, token, filePath);

            return await _client.GetByteArrayAsync(fileUrl);
        }

        private Task<bool> IsStoredInAlbumAsync(int albumId, string uniqueId) =>
            _db.Photos.AnyAsync(p => p.PhotoshootId == albumId && p.TelegramFileUniqueId == uniqueId);

        private async Task TrySendReply(string chatId, string text, string? fileId)
        {
            try
            {
                await SendMessage(TOKEN, chatId, text);
            }
            catch (Exception e)
            {
                _logger.LogError(e,
                    "Failed to send Telegram reply for file {FileId} to chat {ChatId}", fileId, chatId);
            }
        }

        private async Task SendMessage(string token, string chatId, string text)
        {
            var url = Format(SEND_MESSAGE_URL, token);

            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string,string>("chat_id", chatId),
                new KeyValuePair<string,string>("text", text)
            });

            await _client.PostAsync(url, content);
        }
    }
}
