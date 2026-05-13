using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Pages.Payments;

public class CreateModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly ISessionService _sessionService;

    public CreateModel(ComputerClubContext context, ISessionService sessionService)
    {
        _context = context;
        _sessionService = sessionService;
    }

    [BindProperty]
    [Required(ErrorMessage = "Введите сумму пополнения")]
    [Range(5, 10000, ErrorMessage = "Сумма должна быть от 5 до 10000 руб.")]
    [Display(Name = "Сумма пополнения")]
    public decimal Amount { get; set; } = 100;

    public decimal CurrentBalance { get; set; }
    public string? UserName { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated())
        {
            return RedirectToPage("/Auth/Login");
        }

        var userId =  _sessionService.GetUserId();
        if (!userId.HasValue)
        {
            return RedirectToPage("/Auth/Login");
        }

        var account = await _context.Accounts.FindAsync(userId.Value);
        if (account == null)
        {
            _sessionService.ClearUserSession();
            return RedirectToPage("/Auth/Login");
        }

        CurrentBalance = account.Balance;
        UserName = account.Name;

        return Page();
    }

    public async Task<IActionResult> OnPost()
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

        if (!ModelState.IsValid)
        {
            var account = await _context.Accounts.FindAsync(userId.Value);
            if (account != null)
            {
                CurrentBalance = account.Balance;
                UserName = account.Name;
            }

            return Page();
        }

        var payment = new Models.Payment
        {
            AccountCode = userId.Value,
            Amount = Amount,
            PaymentType = "начисление денег на баланс",
            Status = "на рассмотрении",
            PaymentDate = DateTime.Now
        };

        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Запрос на пополнение на {Amount}руб. отправлен!";
        return RedirectToPage("/Index");
    }
}