using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace MDMS.Frontend.Services.Auth;

public sealed record LoginResultDto(
    string AccessToken,
    DateTime ExpiresAtUtc,
    int UserId,
    string Name,
    string Email,
    string Role,
    int? ZoneId,
    string? ZoneName);

public sealed record ApiAuthOutcome(bool Success, string? ErrorMessage, LoginResultDto? Data = null);

public sealed record DevEmailMessageDto(
    string ToEmail,
    string Subject,
    string Body,
    string EmailType,
    string? ActionPath,
    DateTime SentAtUtc);

public interface IAuthApiClient
{
    Task<ApiAuthOutcome> LoginAsync(string email, string password, CancellationToken ct = default);
    Task LogoutAsync(CancellationToken ct = default);
    Task<ApiAuthOutcome> ForgotPasswordAsync(string email, CancellationToken ct = default);
    Task<ApiAuthOutcome> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default);
    Task<ApiAuthOutcome> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default);
    Task<IReadOnlyList<DevEmailMessageDto>> GetDevMailboxAsync(CancellationToken ct = default);
}

public sealed class AuthApiClient : IAuthApiClient
{
    private readonly HttpClient _httpClient;

    public AuthApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiAuthOutcome> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/login", new { email, password }, ct);
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<LoginResultDto>(cancellationToken: ct);
            return new ApiAuthOutcome(true, null, data);
        }

        var detail = await ExtractProblemDetailAsync(response, ct);
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return new ApiAuthOutcome(false, detail ?? "This account is deactivated.");
        }

        return new ApiAuthOutcome(false, detail ?? "Invalid email or password.");
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        try
        {
            await _httpClient.PostAsync("api/auth/logout", null, ct);
        }
        catch
        {
            // Ignore backend logout network errors while clearing local session
        }
    }

    public async Task<ApiAuthOutcome> ForgotPasswordAsync(string email, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/forgot-password", new { email }, ct);
        if (response.IsSuccessStatusCode)
        {
            return new ApiAuthOutcome(true, null);
        }

        var detail = await ExtractProblemDetailAsync(response, ct);
        return new ApiAuthOutcome(false, detail ?? "Unable to process password reset request.");
    }

    public async Task<ApiAuthOutcome> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/reset-password", new { email, token, newPassword }, ct);
        if (response.IsSuccessStatusCode)
        {
            return new ApiAuthOutcome(true, null);
        }

        var detail = await ExtractProblemDetailAsync(response, ct);
        return new ApiAuthOutcome(false, detail ?? "Unable to reset password.");
    }

    public async Task<ApiAuthOutcome> ChangePasswordAsync(string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/change-password", new { currentPassword, newPassword }, ct);
        if (response.IsSuccessStatusCode)
        {
            return new ApiAuthOutcome(true, null);
        }

        var detail = await ExtractProblemDetailAsync(response, ct);
        return new ApiAuthOutcome(false, detail ?? "Unable to change password.");
    }

    public async Task<IReadOnlyList<DevEmailMessageDto>> GetDevMailboxAsync(CancellationToken ct = default)
    {
        try
        {
            var items = await _httpClient.GetFromJsonAsync<IReadOnlyList<DevEmailMessageDto>>("api/auth/dev-mailbox", ct);
            return items ?? Array.Empty<DevEmailMessageDto>();
        }
        catch
        {
            return Array.Empty<DevEmailMessageDto>();
        }
    }

    private static async Task<string?> ExtractProblemDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(raw)) return null;
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("detail", out var detailProp))
            {
                return detailProp.GetString();
            }
        }
        catch
        {
            // Ignore malformed error body
        }
        return null;
    }
}
