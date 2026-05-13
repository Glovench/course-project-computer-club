using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace computer_bd.Pages.Sessions;

public class EndModel : PageModel
{
    private readonly IDatabaseService _dbService;
    private readonly ISessionService _sessionService;
    private readonly ComputerClubContext _context;

    public EndModel(IDatabaseService dbService, ISessionService sessionService, ComputerClubContext context)
    {
        _dbService = dbService;
        _sessionService = sessionService;
        _context = context;
    }

    [BindProperty(SupportsGet = true)]
    public int SessionCode { get; set; }

    public Models.Session? CurrentSession { get; set; }
    public TimeSpan UsedTime { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated())
        {
            return RedirectToPage("/Auth/Login");
        }

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
        {
            return RedirectToPage("/Auth/Login");
        }

        CurrentSession = await _context.Sessions.Include(s => s.ComputerCodeNavigation).Include(s => s.TariffCodeNavigation).FirstOrDefaultAsync(s => s.SessionCode == SessionCode && s.AccountCode == userId.Value);

        if (CurrentSession == null)
        {
            TempData["ErrorMessage"] = "Сессия не найдена";
            return RedirectToPage("/Sessions/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_sessionService.IsUserAuthenticated())
        {
            return RedirectToPage("/Auth/Login");
        }

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
        {
            return RedirectToPage("/Auth/Login");
        }

        try
        {
            var session = await _context.Sessions.FirstOrDefaultAsync(s => s.SessionCode == SessionCode && s.AccountCode == userId.Value);

            if (session == null)
            {
                TempData["ErrorMessage"] = "Сессия не найдена";
                return RedirectToPage("/Index");
            }

            UsedTime = await _dbService.EndSessionAsync(userId.Value, session.ComputerCode);

            TempData["SuccessMessage"] = $"Сессия завершена. Использовано времени: {(int)UsedTime.TotalMinutes} мин.";
            return RedirectToPage("/Index");
        }
        catch (ApplicationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Ошибка при завершении сессии: {ex.Message}";
            return RedirectToPage("/Index");
        }
    }
}