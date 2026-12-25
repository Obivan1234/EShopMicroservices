
using Shopping.Web.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

builder.Services.AddRefitGeneratedClient<ICatalogService>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:GatewayAddress"]!);
    })
     .AddHttpMessageHandler<OidcAccessTokenHandler>();

builder.Services.AddRefitGeneratedClient<IBasketService>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:GatewayAddress"]!);
    })
     .AddHttpMessageHandler<OidcAccessTokenHandler>();

builder.Services.AddRefitGeneratedClient<IOrderService>()
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri(
            builder.Configuration["ApiSettings:GatewayAddress"]!);
    })
    .AddHttpMessageHandler<OidcAccessTokenHandler>();

builder.Services.AddWebAuthentication(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
