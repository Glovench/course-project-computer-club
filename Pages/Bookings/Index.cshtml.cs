using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace computer_bd.Pages.Bookings;

public class IndexModel : PageModel
{
    private readonly IDatabaseService _dbService;
    private readonly ISessionService _sessionService;

    public IndexModel(
        IDatabaseService dbService,
        ISessionService sessionService)
    {
        _dbService = dbService;
        _sessionService = sessionService;
    }

    public List<Models.Booking> UserBookings { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated())
            return RedirectToPage("/Auth/Login");

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
            return RedirectToPage("/Auth/Login");

        UserBookings = await _dbService.GetUserActiveBookingsAsync(userId.Value);

        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(int bookingCode)
    {
        if (!_sessionService.IsUserAuthenticated())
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