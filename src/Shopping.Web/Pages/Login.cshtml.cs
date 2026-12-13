using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Shopping.Web.Authentication;

namespace Shopping.Web.Pages;

public class LoginModel(
    IKeycloakAuthService authService,
    IAuthSessionStore sessionStore) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    public class LoginInput
    {
        [Required]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        var tokens = await authService.LoginAsync(
            Input.UserName,
            Input.Password,
            cancellationToken);

        if (tokens is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid username or password.");

            return Page();
        }

        // Create a cryptographically random session ID.
        var sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        var session = new AuthSession(
            UserName: Input.UserName,
            AccessToken: tokens.AccessToken,
            RefreshToken: tokens.RefreshToken,
            AccessTokenExpiresAt: DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn));

        await sessionStore.SaveAsync(
            sessionId,
            session,
            cancellationToken);

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, Input.UserName),
            new("eshop_session_id", sessionId)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal);

        return RedirectToPage("/Index");
    }
}