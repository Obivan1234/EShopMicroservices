using Ordering.Application.Orders.Commands.CreateOrder;
namespace Ordering.API.Endpoints;

public record CreateOrderRequest(OrderDto Order);
public record CreateOrderResponse(Guid Id);

public class CreateOrder : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", async (
            CreateOrderRequest request,
            HttpContext context,
            ISender sender) =>
                {
                    var principal = context.User;

                    var sub = principal.FindFirst("sub")?.Value;
                    var name = principal.FindFirst("name")?.Value
                        ?? principal.Identity?.Name;
                    var email = principal.FindFirst("email")?.Value;

                    if (!Guid.TryParse(sub, out var customerId) ||
                        string.IsNullOrWhiteSpace(name) ||
                        string.IsNullOrWhiteSpace(email))
                    {
                        return Results.Unauthorized();
                    }

                    var command = new CreateOrderCommand(
                        customerId,
                        name,
                        email,
                        request.Order with { CustomerId = customerId });

                    var result = await sender.Send(command);

                    return Results.Created(
                        $"/orders/{result.Id}",
                        new CreateOrderResponse(result.Id));
                })
        .RequireAuthorization()
        .WithName("CreateOrder")
        .Produces<CreateOrderResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}