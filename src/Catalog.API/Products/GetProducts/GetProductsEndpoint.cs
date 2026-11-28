using BuildingBlocks.Authentication;

namespace Catalog.API.Products.GetProducts;

public record GetProductsRequest(int? PageNumber = 1, int? PageSize = 10);
public record GetProductsResponse(IEnumerable<Product> Products);

public class GetProductsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/products", async ([AsParameters] GetProductsRequest request, ISender sender) =>
        {
            var query = request.Adapt<GetProductsQuery>();

            var result = await sender.Send(query);

            var response = result.Adapt<GetProductsResponse>();

            return Results.Ok(response);
        })
        .WithName("GetProducts")
        .Produces<GetProductsResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .WithSummary("Get Products")
        .WithDescription("Get Products");

        app.MapGet("/products/test-auth", (HttpContext context) =>
        {
            var username = context.User.Identity?.Name;

            return Results.Ok(new
            {
                Message = "Authentication successful",
                Username = username,
                UserId = context.User.FindFirst("sub")?.Value,

                IsAdmin = context.User.IsInRole("Admin"),
                IsUser = context.User.IsInRole("User")
            });
        })
        .RequireAuthorization()
        .WithName("TestAuthentication");
    }
}
