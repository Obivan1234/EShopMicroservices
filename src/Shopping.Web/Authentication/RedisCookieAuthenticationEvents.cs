using Microsoft.AspNetCore.Authentication.Cookies;

namespace Shopping.Web.Authentication;

public sealed class RedisCookieAuthenticationEvents(
    IAuthSessionStore sessionStore) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(
        CookieValidatePrincipalContext context)
    {
        var sessionId = context.Principal?
            .FindFirst("eshop_session_id")?.Value;

        if (string.IsNullOrWhiteSpace(sessionId))
        {
            context.RejectPrincipal();
            return;
        }

        var session = await sessionStore.GetAsync(
            sessionId,
            context.HttpContext.RequestAborted);

        if (session is null)
        {
            context.RejectPrincipal();
        }
    }
}