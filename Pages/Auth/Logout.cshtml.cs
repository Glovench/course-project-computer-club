using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace computer_bd.Pages.Auth;

public class LogoutModel : PageModel
{
    private readonly ISessionService _sessionService;

    public LogoutModel(ISessionService sessionService)
    {
        _sessionService = sessionService;
    }

    public IActionResult OnGet()
    {
        _sessionService.ClearUserSession();
        return RedirectToPage("/Index");
    }
}