namespace Shopping.Web.Authentication;

public interface IKeycloakTokenService
{
    Task<RefreshedTokens?> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}

public sealed record RefreshedTokens(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn);