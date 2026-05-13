using computer_bd.Models;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace computer_bd.Services;

public interface IAuthService
{
    Task<Account?> AuthenticateAsync(string email, string password);
    Task<Account> RegisterAsync(Account account);
}

public class AuthService : IAuthService
{
    private readonly ComputerClubContext _context;

    public AuthService(ComputerClubContext context)
    {
        _context = context;
    }

    public async Task<Account?> AuthenticateAsync(string email, string password)
    {
        var account = await _context.Accounts.Include(a => a.RoleCodeNavigation).FirstOrDefaultAsync(a => a.Email == email);

        if (account == null)
            return null;

        if (!BCrypt.Net.BCrypt.Verify(password, account.Password))
            return null;

        return account;
    }

    public async Task<Account> RegisterAsync(Account account)
    {
        account.Password = BCrypt.Net.BCrypt.HashPassword(account.Password);

        account.Balance = 0;
        account.AvailableMinutes = TimeSpan.Zero;
        account.RoleCode = 2;

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();

        return account;
    }
}