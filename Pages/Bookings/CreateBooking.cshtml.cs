using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Pages.Bookings;

public class CreateModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly IDatabaseService _dbService;
    private readonly ISessionService _sessionService;

    public CreateModel(ComputerClubContext context, IDatabaseService dbService, ISessionService sessionService)
    {
        _context = context;
        _dbService = dbService;
        _sessionService = sessionService;
    }

    public List<Models.Computer> AvailableComputers { get; set; } = new();

    [BindProperty]
    [Required(ErrorMessage = "Выберите компьютер")]
    [Display(Name = "Компьютер")]
    public int ComputerCode { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Укажите время начала")]
    [Display(Name = "Начало бронирования")]
    public DateTime StartDate { get; set; } = DateTime.Now.AddHours(1);

    [BindProperty]
    [Required(ErrorMessage = "Укажите время конца")]
    [Display(Name = "Конец бронирования")]
    public DateTime EndDate { get; set; } = DateTime.Now.AddHours(2);

    [BindProperty]
    [Display(Name = "Подтверждаю броинрование")]
    public bool Confirm { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated())
            return RedirectToPage("/Auth/Login");

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
            return RedirectToPage("/Auth/Login");

        var activeBookings = await _dbService.GetUserActiveBookingsAsync(userId.Value);
        if (activeBookings.Any())
        {
            TempData["ErrorMessage"] = "У вас уже есть активное бронирование";
            return RedirectToPage("/Index");
        }

        AvailableComputers = await _context.Computers
            .Where(c => c.Status == "свободен")
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!_sessionService.IsUserAuthenticated()) return RedirectToPage("/Auth/Login");
        var userId = _sessionService.GetUserId();
        if (!userId.HasValue) return RedirectToPage("/Auth/Login");

        var activeBookings = await _dbService.GetUserActiveBookingsAsync(userId.Value);
        if (activeBookings.Any())
        {
            ModelState.AddModelError(string.Empty, "У вас уже есть активное бронирование");
        }

        if (StartDate < DateTime.Now.AddMinutes(-1))
        {
            ModelState.AddModelError("StartDate", "Нельзя бронировать в прошлом");
        }

        if (StartDate >= EndDate)
        {
            ModelState.AddModelError("EndDate", "Время окончания должно быть позже начала");
        }

        if (StartDate > DateTime.Now.AddDays(7))
        {
            ModelState.AddModelError("StartDate", "Бронирование возможно только на 7 дней вперёд");
        }

        if ((EndDate - StartDate).TotalHours > 6)
        {
            ModelState.AddModelError("EndDate", "Максимальное время сеанса — 6 часов");
        }

        if (!Confirm)
        {
            ModelState.AddModelError("Confirm", "Подтвердите бронирование");
        }

        if (!ModelState.IsValid)
        {
            AvailableComputers = await _context.Computers
                .Where(c => c.Status == "свободен")
                .ToListAsync();

            return Page();
        }

        try
        {
            var bookingCode = await _dbService.CreateBookingAsync(
                userId.Value,
                ComputerCode,
                StartDate,
                EndDate);

            TempData["SuccessMessage"] = $"Бронирование #{bookingCode} создано";
            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Ошибка: {ex.Message}");

            AvailableComputers = await _context.Computers
                .Where(c => c.Status == "свободен")
                .ToListAsync();

            return Page();
        }
    }
}