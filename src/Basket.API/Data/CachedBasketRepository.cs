using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace Basket.API.Data;

public class CachedBasketRepository(IBasketRepository repository, IDistributedCache cache) : IBasketRepository
{
    public async Task<ShoppingCart> GetBasket(string UserId, CancellationToken cancellationToken = default)
    {
        var cachedBasket = await cache.GetStringAsync(UserId, cancellationToken);
        if (!string.IsNullOrEmpty(cachedBasket))
            return JsonSerializer.Deserialize<ShoppingCart>(cachedBasket)!;

        var basket  = await repository.GetBasket(UserId, cancellationToken);
        await cache.SetStringAsync(UserId, JsonSerializer.Serialize(basket), cancellationToken);

        return basket;
    }

    public async Task<ShoppingCart> StoreBasket(ShoppingCart basket, CancellationToken cancellationToken = default)
    {
        await repository.StoreBasket(basket, cancellationToken);

        await cache.SetStringAsync(basket.UserId, JsonSerializer.Serialize(basket), cancellationToken);

        return basket;
    }
    public async Task<bool> DeleteBasket(string userId, CancellationToken cancellationToken = default)
    {
        await repository.DeleteBasket(userId, cancellationToken);

        await cache.RemoveAsync(userId, cancellationToken);

        return true;
    }

}
