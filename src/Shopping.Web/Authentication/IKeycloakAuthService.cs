namespace Shopping.Web.Authentication;

public interface IKeycloakAuthService
{
    Task<KeycloakTokenResponse> LoginAsync(string userName, string password, CancellationToken cancellationToken = default);
}
