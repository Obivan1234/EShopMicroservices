using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Shopping.Web.Authentication;

namespace Shopping.Web.Pages;

public class LogoutModel(
    IAuthSessionStore sessionStore,
    IKeycloakAuthService keycloakAuthService,
    ILogger<LogoutModel> logger) : PageModel
{
    public async Task<IActionResult> OnPostAsync()
    {
        var sessionId = User.FindFirst("eshop_session_id")?.Value;

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            try
            {
                var session = await sessionStore.GetAsync(sessionId);

                if (session is not null)
                {
                    await keycloakAuthService.RevokeTokenAsync(
                        session.RefreshToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Unable to revoke the Keycloak refresh token during logout.");
            }
            finally
            {
                try
                {
                    await sessionStore.DeleteAsync(sessionId);
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Unable to delete the Redis authentication session.");
                }
            }
        }

        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToPage("/Login");
    }
}