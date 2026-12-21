using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Service.Domain.Entities;
using Service.Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/telegram")]
    public class TelegramController : ControllerBase
    {
        private const string SecretTokenHeader = "X-Telegram-Bot-Api-Secret-Token";

        private readonly ILogger _logger;
        private readonly ITelegramService _service;
        private readonly IConfiguration _config;

        public TelegramController(
            ILogger<TelegramController> logger,
            ITelegramService service,
            IConfiguration config)
        {
            _logger = logger;
            _service = service;
            _config = config;
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> Webhook([FromBody] JsonElement dto)
        {
            var expectedSecretToken = _config["Telegram:WebhookSecretToken"];

            if (string.IsNullOrWhiteSpace(expectedSecretToken))
            {
                _logger.LogError(
                    "{ConfigKey} is not configured; all webhook requests will be rejected",
                    "Telegram:WebhookSecretToken");

                return Unauthorized();
            }

            var providedSecretToken = Request.Headers[SecretTokenHeader].ToString();

            // Telegram always sends the token registered via setWebhook, so a
            // mismatch means the caller is not Telegram: reject it outright.
            if (!SecretTokensMatch(providedSecretToken, expectedSecretToken))
            {
                _logger.LogWarning(
                    "Rejecting Telegram webhook call with a missing or invalid {Header} header",
                    SecretTokenHeader);

                return Unauthorized();
            }

            try
            {
                var update = dto.Deserialize<TelegramRequest>();

                if (update is null)
                {
                    return Ok();
                }

                await _service.Webhook(update);

                return Ok();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error processing Telegram webhook");
                return Problem(title: "Telegram webhook processing failed.");
            }
        }

        private static bool SecretTokensMatch(string providedToken, string expectedToken)
        {
            if (string.IsNullOrEmpty(providedToken))
            {
                return false;
            }

            var providedBytes = Encoding.UTF8.GetBytes(providedToken);
            var expectedBytes = Encoding.UTF8.GetBytes(expectedToken);

            // FixedTimeEquals returns false for different lengths without
            // comparing contents, so equal-length inputs take constant time.
            return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
        }
    }
}
