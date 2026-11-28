using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using System.Text.Json;

namespace BuildingBlocks.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var keycloakOptions = configuration
            .GetSection(KeycloakOptions.SectionName)
            .Get<KeycloakOptions>()
            ?? throw new InvalidOperationException(
                "Keycloak configuration is missing.");

        if (string.IsNullOrWhiteSpace(keycloakOptions.Authority) ||
            string.IsNullOrWhiteSpace(keycloakOptions.MetadataAddress) ||
            string.IsNullOrWhiteSpace(keycloakOptions.Audience))
        {
            throw new InvalidOperationException(
                "Required Keycloak settings are missing.");
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = keycloakOptions.Authority;
                options.MetadataAddress = keycloakOptions.MetadataAddress;
                options.Audience = keycloakOptions.Audience;
                options.RequireHttpsMetadata =
                    keycloakOptions.RequireHttpsMetadata;

                options.MapInboundClaims = false;

                options.TokenValidationParameters.ValidateIssuer = true;

                options.TokenValidationParameters.IssuerValidator =
                    (issuer, securityToken, validationParameters) =>
                    {
                        if (!string.Equals(
                                issuer,
                                keycloakOptions.Authority,
                                StringComparison.Ordinal))
                        {
                            throw new Microsoft.IdentityModel.Tokens.SecurityTokenInvalidIssuerException(
                                $"Invalid token issuer: {issuer}");
                        }

                        return issuer;
                    };

                options.TokenValidationParameters.NameClaimType =
                    "preferred_username";

                options.TokenValidationParameters.RoleClaimType = ClaimTypes.Role;

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var identity = context.Principal?.Identity as ClaimsIdentity;

                        if (identity is null)
                            return Task.CompletedTask;

                        var realmAccess = context.Principal!
                            .FindFirst("realm_access")?.Value;

                        if (string.IsNullOrWhiteSpace(realmAccess))
                            return Task.CompletedTask;

                        using var document = JsonDocument.Parse(realmAccess);

                        if (!document.RootElement.TryGetProperty("roles", out var roles))
                            return Task.CompletedTask;                      

                        if (roles.ValueKind != JsonValueKind.Array)
                            return Task.CompletedTask;

                        foreach (var role in roles.EnumerateArray())
                        {
                            if (role.ValueKind != JsonValueKind.String)
                                continue;

                            var roleName = role.GetString();

                            if (!string.IsNullOrWhiteSpace(roleName))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.Role, roleName));
                            }
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
                policy.RequireRole("Admin"));

            options.AddPolicy(AuthorizationPolicies.UserOnly, policy =>
                policy.RequireRole("User"));
        });

        return services;
    }
}
