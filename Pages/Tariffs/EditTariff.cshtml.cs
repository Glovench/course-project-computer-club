using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Pages.Tariffs;

public class EditModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly ISessionService _sessionService;

    public EditModel(ComputerClubContext context, ISessionService sessionService)
    {
        _context = context;
        _sessionService = sessionService;
    }

    public List<Models.Tariff> Tariffs { get; set; } = new();
    public Dictionary<int, bool> CanDelete { get; set; } = new();

    [BindProperty]
    [Required(ErrorMessage = "Введите название тарифа")]
    [Display(Name = "Название тарифа")]
    public string NameTariff { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Укажите стоимость")]
    [Range(0, int.MaxValue, ErrorMessage = "Стоимость не может быть отрицательной")]
    [Display(Name = "Стоиомость")]
    public decimal? Cost { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Укажите количество входящих в тариф минут")]
    [Range(1, int.MaxValue, ErrorMessage = "Тариф не может включать меньше 1 минуты")]
    [Display(Name = "Минуты")]
    public int? IncludedMinutes { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Введите описание")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        Tariffs = await _context.Tariffs.ToListAsync();

        foreach (var tariff in Tariffs)
        {
            var isUsed = _context.Sessions.Any(s => s.TariffCode == tariff.TariffCode);
            CanDelete[tariff.TariffCode] = !isUsed;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        var existingTariff = await _context.Tariffs.AnyAsync(t => t.NameTariff == NameTariff);

        if (existingTariff)
        {
            ModelState.AddModelError("NameTariff", "Тариф с таким названием уже существует");
        }

        if (!ModelState.IsValid)
        {
            Tariffs = await _context.Tariffs.ToListAsync();

            foreach (var tariff1 in Tariffs)
            {
                var isUsed = _context.Sessions.Any(s => s.TariffCode == tariff1.TariffCode);
                CanDelete[tariff1.TariffCode] = !isUsed;
            }

            return Page();
        }

        var tariff = new Models.Tariff
        {
            NameTariff = NameTariff.Trim(),
            Cost = Cost.Value,
            AmountOfTimeIncluded = TimeSpan.FromMinutes(IncludedMinutes.Value),
            Description = Description.Trim()
        };

        _context.Tariffs.Add(tariff);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Тариф '{NameTariff}' создан";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int tariffCode)
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        var tariff = await _context.Tariffs.FindAsync(tariffCode);

        if (tariff == null)
        {
            TempData["ErrorMessage"] = "Тариф не найден";
            return RedirectToPage();
        }

        var isUsed = await _context.Sessions.AnyAsync(s => s.TariffCode == tariffCode);

        if (isUsed)
        {
            TempData["ErrorMessage"] = $"Тариф '{tariff.NameTariff}' нельзя удалить, так как он используется в сессиях";
            return RedirectToPage();
        }

        _context.Tariffs.Remove(tariff);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Тариф '{tariff.NameTariff}' удален";
        return RedirectToPage();
    }
}