using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace computer_bd.Pages.Tariffs;

public class IndexModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly ISessionService _sessionService;
    private readonly IDatabaseService _dbService;

    public IndexModel(ComputerClubContext context, ISessionService sessionService, IDatabaseService dbService)
    {
        _context = context;
        _sessionService = sessionService;
        _dbService = dbService;
    }

    public List<Models.Tariff> Tariffs { get; set; } = new();
    public decimal UserBalance { get; set; }
    public string UserName { get; set; } = "";
    public string? UserRole { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {

        if (!_sessionService.IsUserAuthenticated())
        {
            return RedirectToPage("/Auth/Login");
        }

        Tariffs = await _dbService.GetAvailableTariffsAsync();
        LoadUserData();

        return Page();
    }
    public async Task<IActionResult> OnPostAsync([FromForm] int tariffCode)
    {
        if (tariffCode == 0)
        {
            TempData["ErrorMessage"] = "Ошибка: не указан тариф";
            return RedirectToPage();
        }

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
            var tariff = await _context.Tariffs.FindAsync(tariffCode);
            if (tariff == null)
            {
                TempData["ErrorMessage"] = $"Тариф с ID {tariffCode} не найден";
                return RedirectToPage();
            }

            await _dbService.BuyTariffAsync(userId.Value, tariffCode);

            TempData["SuccessMessage"] = $"Тариф '{tariff.NameTariff}' успешно куплен! Добавлено {tariff.IncludedMinutes} минут.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }

        return RedirectToPage();
    }

    private void LoadUserData()
    {
        if (!_sessionService.IsUserAuthenticated())
            return;

        var userId = _sessionService.GetUserId();
        if (!userId.HasValue)
            return;

        var account = _context.Accounts.Find(userId.Value);
        if (account != null)
        {
            UserBalance = account.Balance;
            UserName = account.Name;
            UserRole = _sessionService.GetUserRole();
        }
    }
}