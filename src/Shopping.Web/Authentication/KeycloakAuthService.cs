using System.Net;
using System.Net.Http.Json;

namespace Shopping.Web.Authentication;

public class KeycloakAuthService(HttpClient httpClient, IConfiguration configuration) : IKeycloakAuthService
{
    public async Task<KeycloakTokenResponse> LoginAsync(string userName, string password, CancellationToken cancellationToken = default)
    {
        var clientId = configuration["KeycloakLogin:ClientId"]!;
        var clientSecret = configuration["KeycloakLogin:ClientSecret"]!;

        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["username"] = userName,
                ["password"] = password,
                ["scope"] = "openid profile email"
            });

        using var response = await httpClient.PostAsync("token", content, cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // For this initial prototype, treat rejected
            // login requests as authentication failures.
            return null;
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<KeycloakTokenResponse>(
            cancellationToken);
    }

    public async Task<KeycloakTokenResponse?> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var clientId = configuration["KeycloakLogin:ClientId"]!;
        var clientSecret = configuration["KeycloakLogin:ClientSecret"]!;

        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["refresh_token"] = refreshToken
            });

        using var response = await httpClient.PostAsync(
            "token",
            content,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<KeycloakTokenResponse>(
                cancellationToken);
    }

    public async Task RevokeTokenAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var clientId = configuration["KeycloakLogin:ClientId"]!;
        var clientSecret = configuration["KeycloakLogin:ClientSecret"]!;

        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["token"] = refreshToken,
                ["token_type_hint"] = "refresh_token"
            });

        using var response = await httpClient.PostAsync(
            "revoke",
            content,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }
}
