using JasperFx;

namespace Basket.API.Models;

public class ShoppingCart
{
    [Identity]
    public string UserId { get; set; } = default!;

    public List<ShoppingCartItem> Items { get; set; } = new();

    public decimal TotalPrice =>
        Items.Sum(x => x.Price * x.Quantity);

    public ShoppingCart(string userId)
    {
        UserId = userId;
    }

    public ShoppingCart()
    {
    }
}
