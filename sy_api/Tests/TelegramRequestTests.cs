using System.Text.Json;
using Service.Domain.Entities;

namespace Tests;

public class TelegramRequestTests
{
    [Fact]
    public void TelegramRequest_DeserializesRealUpdateSchema()
    {
        var payload = """
        {
          "update_id": 123456789,
          "message": {
            "message_id": 42,
            "from": { "id": 111222333 },
            "chat": { "id": 111222333 },
            "text": "/shoot wedding-2026",
            "caption": "Ensaio de família em Curitiba.",
            "photo": [
              { "file_id": "small-file-id", "width": 90, "height": 60 },
              { "file_id": "large-file-id", "file_unique_id": "large-unique", "width": 1280, "height": 853 }
            ],
            "document": { "file_id": "doc-file-id", "file_unique_id": "doc-unique", "file_name": "photo.jpg", "mime_type": "image/png" }
          }
        }
        """;

        var update = JsonSerializer.Deserialize<TelegramRequest>(payload);

        Assert.NotNull(update);
        Assert.Equal(123456789, update.UpdateId);
        Assert.NotNull(update.Message);
        Assert.Equal(42, update.Message.MessageId);
        Assert.Equal(111222333, update.Message.From?.Id);
        Assert.Equal(111222333, update.Message.Chat?.Id);
        Assert.Equal("/shoot wedding-2026", update.Message.Text);
        Assert.Equal("Ensaio de família em Curitiba.", update.Message.Caption);
        Assert.Equal(2, update.Message.Photo?.Count);
        Assert.Equal("large-file-id", update.Message.Photo?.Last().FileId);
        Assert.Equal("doc-file-id", update.Message.Document?.FileId);
        Assert.Equal("photo.jpg", update.Message.Document?.FileName);
        Assert.Equal("large-unique", update.Message.Photo?.Last().FileUniqueId);
        Assert.Equal("doc-unique", update.Message.Document?.FileUniqueId);
        Assert.Equal("image/png", update.Message.Document?.MimeType);
    }

    [Fact]
    public void TelegramRequest_DeserializesUpdateWithoutMessage()
    {
        var payload = """{ "update_id": 987654321 }""";

        var update = JsonSerializer.Deserialize<TelegramRequest>(payload);

        Assert.NotNull(update);
        Assert.Equal(987654321, update.UpdateId);
        Assert.Null(update.Message);
    }

    [Fact]
    public void TelegramFileResponse_DeserializesSnakeCaseFilePath()
    {
        var payload = """{ "ok": true, "result": { "file_path": "photos/file_1.jpg" } }""";

        var response = JsonSerializer.Deserialize<TelegramFileResponse>(payload);

        Assert.NotNull(response);
        Assert.Equal("photos/file_1.jpg", response.Result.FilePath);
    }

    [Fact]
    public void TelegramRequest_DeserializesDocumentFileSize()
    {
        var payload = """{ "update_id": 1, "message": { "message_id": 2, "document": { "file_id": "d", "file_size": 123 } } }""";

        var update = JsonSerializer.Deserialize<TelegramRequest>(payload);

        Assert.Equal(123, update?.Message?.Document?.FileSize);
    }
}
