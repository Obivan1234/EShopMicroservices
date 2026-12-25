using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;

namespace Shopping.Web.Authentication;

public sealed class RedisTicketStore(
    IDistributedCache cache,
    IDataProtectionProvider dataProtectionProvider)
    : ITicketStore
{
    private readonly IDataProtector _protector =
        dataProtectionProvider.CreateProtector(
            "EShop.ShoppingWeb.OidcTicket.v1");

    public const string TicketKeyProperty = "eshop:ticket-key";

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        ticket.Properties.Items[TicketKeyProperty] = sessionId;

        await RenewAsync(sessionId, ticket);

        return sessionId;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        var expiresAt = ticket.Properties.ExpiresUtc
            ?? throw new InvalidOperationException(
                "Authentication ticket expiration is missing.");

        var remaining = expiresAt - DateTimeOffset.UtcNow;

        if (remaining <= TimeSpan.Zero)
        {
            await RemoveAsync(key);
            return;
        }

        var serialized = TicketSerializer.Default.Serialize(ticket);
        var protectedData = _protector.Protect(serialized);

        await cache.SetAsync(
            $"ticket:{key}",
            protectedData,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = remaining
            });
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var protectedData = await cache.GetAsync($"ticket:{key}");

        if (protectedData is null)
            return null;

        var serialized = _protector.Unprotect(protectedData);

        var ticket = TicketSerializer.Default.Deserialize(serialized);

        if (ticket?.Properties.ExpiresUtc <= DateTimeOffset.UtcNow)
        {
            await RemoveAsync(key);
            return null;
        }

        return ticket;
    }

    public Task RemoveAsync(string key)
    {
        return cache.RemoveAsync($"ticket:{key}");
    }
}