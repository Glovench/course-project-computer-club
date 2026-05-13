using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace computer_bd.Pages.Payments;

public class AdminPaymentsModel : PageModel
{
    private readonly ComputerClubContext _context;
    private readonly ISessionService _sessionService;
    private readonly IDatabaseService _dbService;

    public AdminPaymentsModel(ComputerClubContext context, ISessionService sessionService, IDatabaseService dbService)
    {
        _context = context;
        _sessionService = sessionService;
        _dbService = dbService;
    }

    public List<Models.Payment> Payments { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
        {
            return RedirectToPage("/Auth/Login");
        }

        Payments = await _context.Payments.Include(p => p.AccountCodeNavigation).OrderByDescending(p => p.PaymentDate).ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostApprove(int paymentCode)
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
        {
            return RedirectToPage("/Auth/Login");
        }

        var payment = await _context.Payments.Include(p => p.AccountCodeNavigation).FirstOrDefaultAsync(p => p.PaymentCode == paymentCode);

        if (payment == null || payment.Status != "на рассмотрении")
        {
            TempData["ErrorMessage"] = "Платеж не найден или уже обработан";
            return RedirectToPage();
        }

        try
        {
            await _dbService.AddBalanceAsync(payment.AccountCode, payment.Amount);
            payment.Status = "успешно";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Платеж #{paymentCode} одобрен. Баланс пользователя пополнен.";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Ошибка при начислении средств: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReject(int paymentCode)
    {
        if (!_sessionService.IsUserAuthenticated() || _sessionService.GetUserRole() != "администратор")
        {
            return RedirectToPage("/Auth/Login");
        }

        var payment = await _context.Payments.FirstOrDefaultAsync(p => p.PaymentCode == paymentCode);

        if (payment == null || payment.Status != "на рассмотрении")
        {
            TempData["ErrorMessage"] = "Платеж не найден или уже обработан";
            return RedirectToPage();
        }

        payment.Status = "неудачно";
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Платеж #{paymentCode} отклонен.";
        return RedirectToPage();
    }
}