using Ordering.Application.Orders.Commands.UpdateOrder;

namespace Ordering.API.Endpoints;

public record UpdateOrderRequest(OrderDto Order);
public record UpdateOrderResponse(bool IsSuccess);

public class UpdateOrder : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPut("/orders", async (
               UpdateOrderRequest request,
               HttpContext context,
               ISender sender) =>
        {
            var sub = context.User.FindFirst("sub")?.Value;

            if (!Guid.TryParse(sub, out var customerId))
                return Results.Unauthorized();

            var command = new UpdateOrderCommand(
                customerId,
                request.Order);

            var result = await sender.Send(command);

            var response = result.Adapt<UpdateOrderResponse>();

            return Results.Ok(response);
        })
           .RequireAuthorization()
           .WithName("UpdateOrder")
           .Produces<UpdateOrderResponse>(StatusCodes.Status200OK)
           .Produces(StatusCodes.Status401Unauthorized)
           .ProducesProblem(StatusCodes.Status400BadRequest)
           .WithSummary("Update Order")
           .WithDescription("Update authenticated customer's order");
    }
}
