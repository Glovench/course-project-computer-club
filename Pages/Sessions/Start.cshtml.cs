using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Pages.Sessions;

public class StartModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly IDatabaseService _dbService;
    private readonly ISessionService _sessionService;

    public StartModel(ComputerClubContext context, IDatabaseService dbService, ISessionService sessionService)
    {
        _context = context;
        _dbService = dbService;
        _sessionService = sessionService;
    }

    public List<Models.Computer> AvailableComputers { get; set; } = new();
    public List<Models.Computer> BookedComputers { get; set; } = new();
    public List<Models.Tariff> AvailableTariffs { get; set; } = new();
    public decimal? UserBalance { get; set; }
    public int UserAvailableMinutes { get; set; }
    public bool HasActiveSession { get; set; }

    [BindProperty]
    public StartSessionForm Input { get; set; } = new();

    public class StartSessionForm
    {
        [Required(ErrorMessage = "Выберите компьютер")]
        [Display(Name = "Компьютер")]
        public int? ComputerCode { get; set; }

        [Required(ErrorMessage = "Выберите тариф")]
        [Display(Name = "Тариф")]
        public int? TariffCode { get; set; }

        [Display(Name = "Подтверждение")]
        public bool Confirm { get; set; }
    }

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

        var account = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountCode == userId.Value);

        if (account == null)
        {
            _sessionService.ClearUserSession();
            return RedirectToPage("/Auth/Login");
        }

        var activeSessions = await _dbService.GetUserActiveSessionsAsync(userId.Value);
        HasActiveSession = activeSessions.Any();

        if (HasActiveSession)
        {
            TempData["ErrorMessage"] = "У вас уже есть активная сессия";
            return RedirectToPage("/Index");
        }

        UserBalance = account.Balance;
        UserAvailableMinutes = account.AvailableMinutesInt;

        BookedComputers = await GetBookedComputersAsync(userId.Value);

        if (BookedComputers.Any())
        {
            AvailableComputers = BookedComputers;
        }
        else
        {
            AvailableComputers = await _dbService.GetAvailableComputersAsync(DateTime.Now, DateTime.Now);
        }

        AvailableTariffs = await _dbService.GetAvailableTariffsAsync();

        return Page();
    }

    private async Task<List<Models.Computer>> GetBookedComputersAsync(int userId)
    {
        var now = DateTime.Now;

        return await _context.Bookings.Include(b => b.ComputerCodeNavigation).Where(b => b.AccountCode == userId && b.StartDate <= now && b.EndDate > now && b.ComputerCodeNavigation != null).Select(b => b.ComputerCodeNavigation!).Distinct().ToListAsync();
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

        var activeSessions = await _dbService.GetUserActiveSessionsAsync(userId.Value);
        if (activeSessions.Any())
        {
            TempData["ErrorMessage"] = "У вас уже есть активная сессия!";
            return RedirectToPage("/Index");
        }

        if (!Input.Confirm)
        {
            ModelState.AddModelError("Input.Confirm", "Необходимо подтвердить начало сессии");
        }

        if (!ModelState.IsValid)
        {
            await LoadDataAsync(userId.Value);
            return Page();
        }

        try
        {
            await _dbService.StartSessionAsync(userId.Value, Input.ComputerCode.Value, Input.TariffCode.Value);

            TempData["SuccessMessage"] = "Сессия успешно начата!";
            return RedirectToPage("/Index");
        }
        catch (ApplicationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            await LoadDataAsync(userId.Value);
            return Page();
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Ошибка при начале сессии: {ex.Message}");

            await LoadDataAsync(userId.Value);
            return Page();
        }
    }

    private async Task LoadDataAsync(int userId)
    {
        var account = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountCode == userId);

        if (account != null)
        {
            UserBalance = account.Balance;
            UserAvailableMinutes = account.AvailableMinutesInt;
        }

        BookedComputers = await GetBookedComputersAsync(userId);

        if (BookedComputers.Any())
        {
            AvailableComputers = BookedComputers;
        }
        else
        {
            AvailableComputers = await _dbService.GetAvailableComputersAsync(DateTime.Now, DateTime.Now);
        }

        AvailableTariffs = await _dbService.GetAvailableTariffsAsync();
    }
}