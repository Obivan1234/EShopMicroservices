namespace Shopping.Web.Authentication;

public interface IKeycloakAuthService
{
    Task<KeycloakTokenResponse> LoginAsync(string userName, string password, CancellationToken cancellationToken = default);

    Task<KeycloakTokenResponse?> RefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task RevokeTokenAsync(string refreshToken, CancellationToken cancellationToken = default);
}
