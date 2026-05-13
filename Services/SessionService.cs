using computer_bd.Models;
using Microsoft.AspNetCore.Http;

namespace computer_bd.Services;

public interface ISessionService
{
    void SetUserSession(Account account);
    void ClearUserSession();
    bool IsUserAuthenticated();
    int? GetUserId();
    string? GetUserName();
    string? GetUserRole();
}

public class SessionService : ISessionService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public SessionService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void SetUserSession(Account account)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session != null)
        {
            session.SetInt32("UserId", account.AccountCode);
            session.SetString("UserEmail", account.Email);
            session.SetString("UserName", account.FullName);
            session.SetString("UserRole", account.RoleCodeNavigation?.Designation ?? "клиент");
        }
    }

    public void ClearUserSession()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        session?.Clear();
    }

    public bool IsUserAuthenticated()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        return session?.GetInt32("UserId") != null;
    }

    public int? GetUserId()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        return session?.GetInt32("UserId");
    }

    public string? GetUserName()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        return session?.GetString("UserName");
    }

    public string? GetUserRole()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        return session?.GetString("UserRole");
    }
}