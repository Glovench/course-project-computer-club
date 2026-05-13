using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace computer_bd.Pages;

public class IndexModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly IDatabaseService _dbService;
    private readonly ISessionService _sessionService;

    public IndexModel(ComputerClubContext context, IDatabaseService dbService, ISessionService sessionService)
    {
        _context = context;
        _dbService = dbService;
        _sessionService = sessionService;
    }

    public int ComputersCount { get; set; }
    public int AvailableComputers { get; set; }
    public decimal? UserBalance { get; set; }
    public int? UserAvailableMinutes { get; set; }
    public string? UserFullName { get; set; }
    public string? UserRole { get; set; }

    public List<Models.Session> ActiveSessions { get; set; } = new();
    public List<Models.Booking> ActiveBookings { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        try
        {
            await _dbService.EndExpiredSessionsAsync();
        }
        catch
        {
        }

        ComputersCount = await _context.Computers.CountAsync();
        var freeComputersList = await _dbService.GetAvailableComputersAsync(DateTime.Now, DateTime.Now);
        AvailableComputers = freeComputersList.Count;

        if (!_sessionService.IsUserAuthenticated())
        {
            return Page();
        }

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
        {
            return Page();
        }

        var account = await _context.Accounts
            .Include(a => a.RoleCodeNavigation)
            .FirstOrDefaultAsync(a => a.AccountCode == userId.Value);

        if (account == null)
        {
            _sessionService.ClearUserSession();
            return Page();
        }

        UserBalance = account.Balance;
        UserAvailableMinutes = account.AvailableMinutesInt;
        UserFullName = account.FullName;
        UserRole = account.RoleCodeNavigation?.Designation ?? "клиент";

        ActiveSessions = await _dbService.GetUserActiveSessionsAsync(userId.Value);
        ActiveBookings = await _dbService.GetUserActiveBookingsAsync(userId.Value);

        return Page();
    }

    public async Task<IActionResult> OnPostCancelBookingAsync(int bookingCode)
    {
        if (!_sessionService.IsUserAuthenticated())
            return RedirectToPage("/Auth/Login");

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
            return RedirectToPage("/Auth/Login");

        try
        {
            await _dbService.CancelBookingAsync(bookingCode);
            TempData["SuccessMessage"] = "Бронирование отменено";
        }
        catch (ApplicationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }

        return RedirectToPage();
    }
}