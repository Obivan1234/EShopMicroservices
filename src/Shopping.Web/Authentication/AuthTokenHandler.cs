using System.Net.Http.Headers;

namespace Shopping.Web.Authentication;

public sealed class AuthTokenHandler(
    IHttpContextAccessor httpContextAccessor,
    IAuthSessionStore sessionStore,
    IKeycloakAuthService keycloakAuthService,
    TokenRefreshCoordinator refreshCoordinator)
    : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var user = httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
            return await base.SendAsync(request, cancellationToken);

        var sessionId = user.FindFirst("eshop_session_id")?.Value;

        if (string.IsNullOrWhiteSpace(sessionId))
            return await base.SendAsync(request, cancellationToken);

        var session = await sessionStore.GetAsync(
            sessionId, cancellationToken);

        if (session is null)
            return await base.SendAsync(request, cancellationToken);

        // Refresh a little before the token expires.
        if (DateTimeOffset.UtcNow >=
            session.AccessTokenExpiresAt.AddSeconds(-30))
        {
            await refreshCoordinator.Lock.WaitAsync(
                cancellationToken);

            try
            {
                // Another request might have refreshed it already.
                session = await sessionStore.GetAsync(
                    sessionId, cancellationToken);

                if (session is null)
                    return await base.SendAsync(
                        request, cancellationToken);

                if (DateTimeOffset.UtcNow >=
                    session.AccessTokenExpiresAt.AddSeconds(-30))
                {
                    var tokens = await keycloakAuthService
                        .RefreshTokenAsync(
                            session.RefreshToken,
                            cancellationToken);

                    if (tokens is null)
                    {
                        // Do not send an expired access token.
                        await sessionStore.DeleteAsync(
                            sessionId, cancellationToken);

                        return await base.SendAsync(
                            request, cancellationToken);
                    }

                    session = session with
                    {
                        AccessToken = tokens.AccessToken,
                        RefreshToken = tokens.RefreshToken,
                        AccessTokenExpiresAt =
                            DateTimeOffset.UtcNow.AddSeconds(
                                tokens.ExpiresIn)
                    };

                    await sessionStore.SaveAsync(
                        sessionId,
                        session,
                        cancellationToken);
                }
            }
            finally
            {
                refreshCoordinator.Lock.Release();
            }
        }

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                session.AccessToken);

        return await base.SendAsync(
            request,
            cancellationToken);
    }
}