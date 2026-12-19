using System.Security.Claims;

namespace Shopping.Web.Pages;

[Microsoft.AspNetCore.Authorization.Authorize]
public class OrderListModel
    (IOrderService orderService, ILogger<OrderListModel> logger)
    : PageModel
{
    public IEnumerable<OrderModel> Orders { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync()
    {
        var response = await orderService.GetMyOrders();

        Orders = response.Orders;

        return Page();
    }
}
