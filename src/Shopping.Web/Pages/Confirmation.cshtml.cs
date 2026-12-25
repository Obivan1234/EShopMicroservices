namespace Shopping.Web.Pages;

[Microsoft.AspNetCore.Authorization.Authorize]
public class ConfirmationModel : PageModel
{
    public string Message { get; set; } = string.Empty;

    public void OnGetContact()
    {
        Message = "Your email was sent.";
    }

    public void OnGetOrderSubmitted()
    {
        Message = "Your order submitted successfully.";
    }
}
