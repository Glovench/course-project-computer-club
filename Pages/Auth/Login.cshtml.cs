using computer_bd.Models;
using computer_bd.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Pages.Auth;

public class LoginModel : PageModel
{
    private readonly IAuthService _authService;
    private readonly ISessionService _sessionService;

    public LoginModel(IAuthService authService, ISessionService sessionService)
    {
        _authService = authService;
        _sessionService = sessionService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Введите почту")]
        [RegularExpression(@"^[a-zA-Z0-9._-]+@[a-zA-Z0-9]+\.[a-zA-Z]{2,}$", ErrorMessage = "Некорректная почта")]
        [Display(Name = "Почта")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Введите пароль")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен быть от 6 до 100 символов")]
        [Display(Name = "Пароль")]
        public string Password { get; set; } = null!;
    }

    public IActionResult OnGet()
    {
        if (_sessionService.IsUserAuthenticated())
        {
            return RedirectToPage("/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var account = await _authService.AuthenticateAsync(Input.Email, Input.Password);

            if (account == null)
            {
                ModelState.AddModelError(string.Empty, "Неверная почта или пароль");
                return Page();
            }

            _sessionService.SetUserSession(account);

            return RedirectToPage("/Index");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"Ошибка входа: {ex.Message}");
            return Page();
        }
    }
}