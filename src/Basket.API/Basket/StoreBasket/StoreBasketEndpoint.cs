namespace Basket.API.Basket.StoreBasket;

public record StoreBasketRequest(ShoppingCart Cart);
public record StoreBasketResponse(string UserName);

public class StoreBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/test-auth-basket", (HttpContext context) =>
        {
            return Results.Ok(new
            {
                Username = context.User.Identity?.Name,
                UserId = context.User.FindFirst("sub")?.Value
            });
        })
        .RequireAuthorization()
        .WithName("TestAuthentication");

        app.MapPost("/basket", async (StoreBasketRequest request, HttpContext context, ISender sender) =>
        {
            var userId = context.User.FindFirst("sub")?.Value;

            if (string.IsNullOrWhiteSpace(userId))
                return Results.Unauthorized();

            var cart = request.Cart;
            cart.UserId = userId;

            var result = await sender.Send(
                new StoreBasketCommand(cart));

            var response = result.Adapt<StoreBasketResponse>();

            return Results.Created("/basket", response);
        })
        .WithName("CreateProduct")
        .Produces<StoreBasketResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Create Product")
        .WithDescription("Create Product");
    }
}
