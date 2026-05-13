using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Pages.Computers;

public class CreateModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly ISessionService _sessionService;

    public CreateModel(ComputerClubContext context, ISessionService sessionService)
    {
        _context = context;
        _sessionService = sessionService;
    }

    public List<Models.Computer> Computers { get; set; } = new();
    public Dictionary<int, bool> CanDelete { get; set; } = new();

    [BindProperty]
    [Required(ErrorMessage = "Введите характеристики компьютера")]
    [Display(Name = "Характеристики")]
    public string Specifications { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        Computers = await _context.Computers.ToListAsync();

        foreach (var computer in Computers)
        {
            var hasSessions = _context.Sessions.Any(s => s.ComputerCode == computer.ComputerCode);
            var hasBookings = _context.Bookings.Any(b => b.ComputerCode == computer.ComputerCode);

            CanDelete[computer.ComputerCode] = !hasSessions && !hasBookings;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        if (!ModelState.IsValid)
        {
            Computers = _context.Computers.ToList();

            foreach (var computer1 in Computers)
            {
                var hasSessions = _context.Sessions.Any(s => s.ComputerCode == computer1.ComputerCode);
                var hasBookings = _context.Bookings.Any(b => b.ComputerCode == computer1.ComputerCode);

                CanDelete[computer1.ComputerCode] = !hasSessions && !hasBookings;
            }

            return Page();
        }

        var computer = new Models.Computer
        {
            Specifications = Specifications.Trim(),
            Status = "свободен"
        };

        _context.Computers.Add(computer);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Компьютер #{computer.ComputerCode} добавлен";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int computerCode)
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
            return RedirectToPage("/Auth/Login");

        var computer = await _context.Computers.FindAsync(computerCode);

        if (computer == null)
        {
            TempData["ErrorMessage"] = "Компьютер не найден";
            return RedirectToPage();
        }

        var hasSessions = await _context.Sessions.AnyAsync(s => s.ComputerCode == computerCode);

        if (hasSessions)
        {
            TempData["ErrorMessage"] = $"Компьютер #{computerCode} нельзя удалить, так как он использовался в сессиях";
            return RedirectToPage();
        }

        var hasBookings = await _context.Bookings.AnyAsync(b => b.ComputerCode == computerCode);

        if (hasBookings)
        {
            TempData["ErrorMessage"] = $"Компьютер #{computerCode} нельзя удалить, так как он есть в бронированиях";
            return RedirectToPage();
        }

        _context.Computers.Remove(computer);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Компьютер #{computerCode} удален";
        return RedirectToPage();
    }
}