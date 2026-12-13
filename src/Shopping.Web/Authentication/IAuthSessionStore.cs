namespace Shopping.Web.Authentication;

public interface IAuthSessionStore
{
    Task SaveAsync(
        string sessionId,
        AuthSession session,
        CancellationToken cancellationToken = default);

    Task<AuthSession?> GetAsync(
        string sessionId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string sessionId,
        CancellationToken cancellationToken = default);
}
