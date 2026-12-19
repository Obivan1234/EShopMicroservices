using Microsoft.AspNetCore.Authentication.Cookies;
using Shopping.Web.Authentication;
using Microsoft.AspNetCore.DataProtection;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";

        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy =
            CookieSecurePolicy.SameAsRequest;

        options.ExpireTimeSpan = TimeSpan.FromHours(1);

        options.EventsType =
            typeof(RedisCookieAuthenticationEvents);
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IAuthSessionStore, RedisAuthSessionStore>();

builder.Services.AddRefitGeneratedClient<ICatalogService>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:GatewayAddress"]!);
    })
    .AddHttpMessageHandler<AuthTokenHandler>();

builder.Services.AddRefitGeneratedClient<IBasketService>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:GatewayAddress"]!);
    })
    .AddHttpMessageHandler<AuthTokenHandler>();

builder.Services.AddRefitGeneratedClient<IOrderService>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:GatewayAddress"]!);
    })
    .AddHttpMessageHandler<AuthTokenHandler>();

builder.Services.AddHttpClient<IKeycloakAuthService, KeycloakAuthService>(
    client =>
    {
        client.BaseAddress = new Uri("http://keycloak:8080/realms/eshop/protocol/openid-connect/");
    });

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration =
        builder.Configuration.GetConnectionString("Redis");

    options.InstanceName = "eshop:auth:";
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<AuthTokenHandler>();
builder.Services.AddSingleton<TokenRefreshCoordinator>();
builder.Services.AddScoped<RedisCookieAuthenticationEvents>();

var redisConnectionString =
    builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException(
        "Redis connection string is missing.");

var redisConnection = ConnectionMultiplexer.Connect(redisConnectionString);

builder.Services.AddSingleton<IConnectionMultiplexer>(redisConnection);

builder.Services.AddDataProtection()
    .SetApplicationName("EShop.ShoppingWeb")
    .PersistKeysToStackExchangeRedis(
        redisConnection,
        "eshop:dataprotection-keys");

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
