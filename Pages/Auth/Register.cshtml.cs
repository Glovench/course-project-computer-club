using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace computer_bd.Pages.Auth;

public class RegisterModel : PageModel
{
    private readonly IAuthService _authService;
    private readonly ComputerClubContext _context;

    public RegisterModel(IAuthService authService, ComputerClubContext context)
    {
        _authService = authService;
        _context = context;
    }

    [BindProperty]
    public Models.Account Account { get; set; } = new();

    public IActionResult OnGet()
    {
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (await _context.Accounts.AnyAsync(a => a.Email == Account.Email))
        {
            ModelState.AddModelError("Account.Email", "Пользователь с такой почтой уже существует");
        }

        if (await _context.Accounts.AnyAsync(a => a.Number == Account.Number))
        {
            ModelState.AddModelError("Account.Number", "Пользователь с таким телефоном уже существует");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _authService.RegisterAsync(Account);
            TempData["SuccessMessage"] = "Регистрация успешно завершена! Теперь вы можете войти в систему.";
            return RedirectToPage("/Auth/Login");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Ошибка регистрации: {ex.Message}");
            return Page();
        }
    }
}