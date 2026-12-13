using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace Shopping.Web.Authentication;

public class RedisAuthSessionStore(IDistributedCache cache, IDataProtectionProvider dataProtectionProvider) : IAuthSessionStore
{
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("EShop.ShoppingWeb.AuthSession.v1");

    public async Task SaveAsync(string sessionId, AuthSession session, CancellationToken cancellationToken = default)
    {
        var key = $"session:{sessionId}";

        var json = JsonSerializer.Serialize(session);
        var protectedData = _protector.Protect(json);

        await cache.SetStringAsync(
            key,
            protectedData,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow =
                    TimeSpan.FromHours(1)
            },
            cancellationToken);
    }
    public async Task<AuthSession?> GetAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var key = $"session:{sessionId}";

        var protectedData = await cache.GetStringAsync(
            key,
            cancellationToken);

        if (protectedData is null)
            return null;

        var json = _protector.Unprotect(protectedData);

        return JsonSerializer.Deserialize<AuthSession>(json);
    }

    public async Task DeleteAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        await cache.RemoveAsync(
            $"session:{sessionId}",
            cancellationToken);
    }
}
