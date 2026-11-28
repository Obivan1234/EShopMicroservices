using Ordering.Application.Orders.Queries.GetOrdersByCustomer;

namespace Ordering.API.Endpoints;

public record GetOrdersByCustomerResponse(IEnumerable<OrderDto> Orders);

public class GetOrdersByCustomer : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/orders/my", async (
                    HttpContext context,
                    ISender sender) =>
        {
            var sub = context.User.FindFirst("sub")?.Value;

            if (!Guid.TryParse(sub, out var customerId))
                return Results.Unauthorized();

            var result = await sender.Send(
                new GetOrdersByCustomerQuery(customerId));

            var response = result.Adapt<GetOrdersByCustomerResponse>();

            return Results.Ok(response);
        })
                .RequireAuthorization()
                .WithName("GetOrdersByCustomer")
                .Produces<GetOrdersByCustomerResponse>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status401Unauthorized)
                .WithSummary("Get My Orders")
                .WithDescription("Get orders for the authenticated customer");
    }
}