using Basket.API.Dtos;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketRequest(BasketCheckoutDto BasketCheckoutDto);
public record CheckoutBasketResponse(bool IsSuccess);

public class CheckoutBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/basket/checkout", async (
            CheckoutBasketRequest request,
            HttpContext context,
            ISender sender) =>
        {
            var userId = context.User.FindFirst("sub")?.Value;

            var customerName =
                context.User.FindFirst("name")?.Value
                ?? context.User.FindFirst("preferred_username")?.Value;

            var customerEmail =
                context.User.FindFirst("email")?.Value;

            if (!Guid.TryParse(userId, out var customerId) ||
                string.IsNullOrWhiteSpace(customerName) ||
                string.IsNullOrWhiteSpace(customerEmail))
            {
                return Results.BadRequest(
                    "Required customer identity claims are missing or invalid.");
            }

            var command = new CheckoutBasketCommand(
                userId!,
                customerName,
                customerEmail,
                request.BasketCheckoutDto);

            var result = await sender.Send(command);

            var response = result.Adapt<CheckoutBasketResponse>();

            return Results.Ok(response);
        })
        .RequireAuthorization()
        .WithName("CheckoutBasket")
        .Produces<CheckoutBasketResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Checkout Basket")
        .WithDescription("Checkout the authenticated user's basket");
    }
}
