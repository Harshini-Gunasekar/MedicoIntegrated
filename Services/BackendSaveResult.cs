using System.Net;
using System.Text.Json;

namespace Booking.Services
{
    public sealed record BackendSaveResult(bool Success, HttpStatusCode StatusCode, string? Message)
    {
        public bool IsValidationFailure =>
            StatusCode == HttpStatusCode.BadRequest ||
            StatusCode == HttpStatusCode.Conflict ||
            StatusCode == HttpStatusCode.UnprocessableEntity;

        public static async Task<BackendSaveResult> FromResponseAsync(HttpResponseMessage response)
        {
            var message = response.IsSuccessStatusCode
                ? null
                : ExtractMessage(await response.Content.ReadAsStringAsync());

            return new BackendSaveResult(response.IsSuccessStatusCode, response.StatusCode, message);
        }

        public static string? ExtractMessage(string? responseBody)
        {
            if (string.IsNullOrWhiteSpace(responseBody))
            {
                return null;
            }

            var body = responseBody.Trim();
            try
            {
                using var document = JsonDocument.Parse(body);
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in document.RootElement.EnumerateObject())
                    {
                        if (string.Equals(property.Name, "message", StringComparison.OrdinalIgnoreCase))
                        {
                            return property.Value.ValueKind == JsonValueKind.String
                                ? property.Value.GetString()
                                : property.Value.ToString();
                        }
                    }
                }
            }
            catch (JsonException)
            {
                return body;
            }

            return body;
        }

        public void ShowFailure(ToastService toastService, string fallbackMessage)
        {
            var message = string.IsNullOrWhiteSpace(Message) ? fallbackMessage : Message;
            if (IsValidationFailure)
            {
                toastService.ShowWarning(message);
            }
            else
            {
                toastService.ShowError(message);
            }
        }

        public static bool IsValidationException(Exception exception)
        {
            return exception is BackendResponseException responseException &&
                (responseException.StatusCode == HttpStatusCode.BadRequest ||
                 responseException.StatusCode == HttpStatusCode.Conflict ||
                 responseException.StatusCode == HttpStatusCode.UnprocessableEntity);
        }
    }

    public sealed class BackendResponseException : Exception
    {
        public HttpStatusCode StatusCode { get; }

        public BackendResponseException(string message, HttpStatusCode statusCode)
            : base(message)
        {
            StatusCode = statusCode;
        }
    }
}
