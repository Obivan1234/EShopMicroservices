using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Shopping.Web.Authentication;

public sealed class OidcCookieEvents(
    IKeycloakTokenService tokenService,
    RedisTicketStore ticketStore,
    TokenRefreshLock refreshLock)
    : CookieAuthenticationEvents
{

    public override async Task ValidatePrincipal(
        CookieValidatePrincipalContext context)
    {
        var properties = context.Properties;

        properties.Items.TryGetValue(
            RedisTicketStore.TicketKeyProperty,
            out var ticketKey);

        if (string.IsNullOrWhiteSpace(ticketKey))
        {
            await RejectSessionAsync(context);
            return;
        }

        if (string.IsNullOrWhiteSpace(ticketKey))
        {
            await RejectSessionAsync(context);
            return;
        }

        if (!NeedsRefresh(properties))
            return;

        await refreshLock.Semaphore.WaitAsync(
            context.HttpContext.RequestAborted);

        try
        {
            // Reload the latest ticket AFTER acquiring the lock.
            var latestTicket = await ticketStore.RetrieveAsync(ticketKey);

            if (latestTicket is null)
            {
                await RejectSessionAsync(context);
                return;
            }

            var latestProperties = latestTicket.Properties;

            // Another request may already have refreshed the tokens.
            if (!NeedsRefresh(latestProperties))
            {
                CopyTokens(latestProperties, properties);
                return;
            }

            var refreshToken =
                latestProperties.GetTokenValue("refresh_token");

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                await RejectSessionAsync(context);
                return;
            }

            var tokens = await tokenService.RefreshAsync(
                refreshToken,
                context.HttpContext.RequestAborted);

            if (tokens is null)
            {
                await ticketStore.RemoveAsync(ticketKey);
                await RejectSessionAsync(context);
                return;
            }

            var expiresAt = DateTimeOffset.UtcNow
                .AddSeconds(tokens.ExpiresIn)
                .ToString("o", CultureInfo.InvariantCulture);

            latestProperties.UpdateTokenValue(
                "access_token", tokens.AccessToken);

            latestProperties.UpdateTokenValue(
                "refresh_token", tokens.RefreshToken);

            latestProperties.UpdateTokenValue(
                "expires_at", expiresAt);

            // Persist the new tokens BEFORE releasing the lock.
            await ticketStore.RenewAsync(ticketKey, latestTicket);

            // Update the current request's authentication properties.
            CopyTokens(latestProperties, properties);
        }
        finally
        {
            refreshLock.Semaphore.Release();
        }
    }

    private static bool NeedsRefresh(AuthenticationProperties properties)
    {
        var expiresAtString =
            properties.GetTokenValue("expires_at");

        if (!DateTimeOffset.TryParse(
            expiresAtString,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var expiresAt))
        {
            return true;
        }

        return DateTimeOffset.UtcNow >=
               expiresAt.AddSeconds(-30);
    }

    private static void CopyTokens(
        AuthenticationProperties source,
        AuthenticationProperties destination)
    {
        foreach (var name in new[]
        {
        "access_token",
        "refresh_token",
        "expires_at"
    })
        {
            var value = source.GetTokenValue(name);

            if (value is not null)
                destination.UpdateTokenValue(name, value);
        }
    }


    private static async Task RejectSessionAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();

        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
