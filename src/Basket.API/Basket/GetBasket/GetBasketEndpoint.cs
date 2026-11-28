namespace Basket.API.Basket.GetBasket;

//public record GetBasketRequest(string UserName); 
public record GetBasketResponse(ShoppingCart Cart);

public class GetBasketEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/basket", async (HttpContext context, ISender sender) =>
        {
            var userId = context.User.FindFirst("sub")?.Value;

            if (string.IsNullOrEmpty(userId))
                return Results.Unauthorized();

            var result = await sender.Send(new GetBasketQuery(userId));

            var response = result.Adapt<GetBasketResponse>();

            return Results.Ok(response);
        })
        .RequireAuthorization()
        .WithName("GetBasket")
        .Produces<GetBasketResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .WithSummary("Get Basket")
        .WithDescription("Get authenticated user's basket");
    }
}