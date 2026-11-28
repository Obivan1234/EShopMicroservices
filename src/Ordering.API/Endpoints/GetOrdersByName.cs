using Ordering.Application.Orders.Queries.GetOrderByName;

namespace Ordering.API.Endpoints;

public record GetOrdersByNameResponse(IEnumerable<OrderDto> Orders);

public class GetOrdersByName : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/by-name/{orderName}", async (
                string orderName,
                HttpContext context,
                ISender sender) =>
        {
            var sub = context.User.FindFirst("sub")?.Value;

            if (!Guid.TryParse(sub, out var customerId))
                return Results.Unauthorized();

            var result = await sender.Send(
                new GetOrdersByNameQuery(orderName, customerId));

            var response = result.Adapt<GetOrdersByNameResponse>();

            return Results.Ok(response);
        })
            .RequireAuthorization()
            .WithName("GetOrdersByName")
            .Produces<GetOrdersByNameResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .WithSummary("Get My Orders By Name")
            .WithDescription("Get authenticated customer's orders by name");
    }
}
