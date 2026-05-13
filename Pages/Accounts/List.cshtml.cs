using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace computer_bd.Pages.Accounts;

public class ListModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly ISessionService _sessionService;

    public ListModel(ComputerClubContext context, ISessionService sessionService)
    {
        _context = context;
        _sessionService = sessionService;
    }

    public List<Models.Account> Users { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        Users = await _context.Accounts.Include(a => a.RoleCodeNavigation).OrderBy(a => a.Surname).ThenBy(a => a.Name).ToListAsync();

        return Page();
    }
}