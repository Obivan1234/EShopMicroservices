
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Shopping.Web.Authentication;

public sealed class KeycloakTokenService(
    HttpClient httpClient,
    IConfiguration configuration) : IKeycloakTokenService
{
    public async Task<RefreshedTokens?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] =
                    configuration["KeycloakOidc:ClientId"]!,
                ["client_secret"] =
                    configuration["KeycloakOidc:ClientSecret"]!,
                ["refresh_token"] = refreshToken
            });

        using var response = await httpClient.PostAsync(
            "token",
            content,
            cancellationToken);

        if (response.StatusCode is HttpStatusCode.BadRequest
            or HttpStatusCode.Unauthorized)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var tokens = await response.Content
            .ReadFromJsonAsync<TokenResponse>(
                cancellationToken);

        if (tokens is null ||
            string.IsNullOrWhiteSpace(tokens.AccessToken) ||
            string.IsNullOrWhiteSpace(tokens.RefreshToken) ||
            tokens.ExpiresIn <= 0)
        {
            throw new InvalidOperationException(
                "Keycloak returned an invalid refresh response.");
        }

        return new RefreshedTokens(
            tokens.AccessToken,
            tokens.RefreshToken,
            tokens.ExpiresIn);
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = "";

        [JsonPropertyName("refresh_token")]
        public string RefreshToken { get; set; } = "";

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}
