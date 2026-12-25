using Microsoft.AspNetCore.DataProtection;
using StackExchange.Redis;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Shopping.Web.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddWebAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddAuthentication(options =>
            {
                options.DefaultScheme =
                    CookieAuthenticationDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.LoginPath = "/Login";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;

                options.EventsType = typeof(OidcCookieEvents);
            })
            .AddOpenIdConnect(options =>
            {
                options.Authority =
                    configuration["KeycloakOidc:Authority"]!;

                options.ClientId =
                    configuration["KeycloakOidc:ClientId"]!;

                options.ClientSecret =
                    configuration["KeycloakOidc:ClientSecret"]
                    ?? throw new InvalidOperationException(
                        "OIDC client secret is missing.");

                options.BackchannelHttpHandler =
                    new KeycloakDockerBackchannelHandler();

                options.ResponseType =
                    OpenIdConnectResponseType.Code;

                options.UsePkce = true;

                options.PushedAuthorizationBehavior =
                    PushedAuthorizationBehavior.Disable;

                options.CallbackPath = "/signin-oidc";
                options.SignedOutCallbackPath =
                    "/signout-callback-oidc";

                options.RequireHttpsMetadata = false;

                options.SaveTokens = true;
            });

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis");

            options.InstanceName = "eshop:oidc:";
        });

        services.AddSingleton<RedisTicketStore>();

        services
            .AddOptions<CookieAuthenticationOptions>(
                CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<RedisTicketStore>((options, ticketStore) =>
            {
                options.SessionStore = ticketStore;
            });

        services.AddAuthorization();

        services.AddHttpContextAccessor();

        services.AddTransient<OidcAccessTokenHandler>();
        services.AddSingleton<TokenRefreshLock>();

        services.AddHttpClient<IKeycloakTokenService, KeycloakTokenService>((sp, client) =>
            {
                var configuration = sp.GetRequiredService<IConfiguration>();

                client.BaseAddress = new Uri(configuration["KeycloakOidc:InternalTokenBaseUrl"]!);
            });

        services.AddScoped<OidcCookieEvents>();

        var redisConnectionString = configuration.GetConnectionString("Redis") ?? throw new InvalidOperationException("Redis connection string is missing.");

        var redisConnection = ConnectionMultiplexer.Connect(redisConnectionString);

        services.AddSingleton<IConnectionMultiplexer>(redisConnection);

        services.AddDataProtection()
            .SetApplicationName("EShop.ShoppingWeb.Oidc")
            .PersistKeysToStackExchangeRedis(
                redisConnection,
                "eshop:oidc:dataprotection-keys");

        return services;
    }
}
