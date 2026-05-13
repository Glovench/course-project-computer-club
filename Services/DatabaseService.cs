using computer_bd.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace computer_bd.Services;

public interface IDatabaseService
{
    Task<bool> IsComputerAvailableAsync(int computerCode, DateTime startTime, DateTime endTime);
    Task StartSessionAsync(int accountCode, int computerCode, int tariffCode);
    Task<TimeSpan> EndSessionAsync(int accountCode, int computerCode);
    Task BuyTariffAsync(int accountCode, int tariffCode);
    Task AddBalanceAsync(int accountCode, decimal amount);
    Task<int> CreateBookingAsync(int accountCode, int computerCode, DateTime startDate, DateTime endDate);
    Task CancelBookingAsync(int bookingCode);
    Task EndExpiredSessionsAsync();

    Task<List<Computer>> GetAvailableComputersAsync(DateTime startTime, DateTime endTime);
    Task<List<Tariff>> GetAvailableTariffsAsync();
    Task<List<Session>> GetUserActiveSessionsAsync(int accountCode);
    Task<List<Booking>> GetUserActiveBookingsAsync(int accountCode);
}

public class DatabaseService : IDatabaseService
{
    private readonly ComputerClubContext _context;
    private readonly ILogger<DatabaseService> _logger;

    public DatabaseService(ComputerClubContext context, ILogger<DatabaseService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> IsComputerAvailableAsync(int computerCode, DateTime startTime, DateTime endTime)
    {
        try
        {
            var result = await _context.Database.SqlQueryRaw<bool>($"SELECT club_stuff.is_computer_available({{0}}, {{1}}, {{2}}) AS \"Value\"", computerCode, startTime, endTime).FirstOrDefaultAsync();
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке доступности компьютера {ComputerCode}", computerCode);
            throw;
        }
    }

    public async Task StartSessionAsync(int accountCode, int computerCode, int tariffCode)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync($"SELECT club_stuff.start_session({{0}}, {{1}}, {{2}})", accountCode, computerCode, tariffCode);
        }
        catch (PostgresException ex) when (ex.SqlState == "P0001")
        {
            throw new ApplicationException(ex.MessageText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при начале сессии для аккаунта {AccountCode}", accountCode);
            throw;
        }
    }

    public async Task<TimeSpan> EndSessionAsync(int accountCode, int computerCode)
    {
        try
        {
            var result = await _context.Database.SqlQueryRaw<TimeSpan>($"SELECT club_stuff.end_session({{0}}, {{1}}) AS \"Value\"", accountCode, computerCode).FirstOrDefaultAsync();

            return result;
        }
        catch (PostgresException ex) when (ex.SqlState == "P0001")
        {
            throw new ApplicationException(ex.MessageText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при завершении сессии для аккаунта {AccountCode}", accountCode);
            throw;
        }
    }

    public async Task BuyTariffAsync(int accountCode, int tariffCode)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync($"SELECT club_stuff.buy_tariff({{0}}, {{1}});", accountCode, tariffCode);
        }
        catch (PostgresException ex) when (ex.SqlState == "P0001")
        {
            throw new ApplicationException(ex.MessageText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при покупке тарифа");
            throw;
        }
    }

    public async Task AddBalanceAsync(int accountCode, decimal amount)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync($"SELECT club_stuff.add_balance({{0}}, {{1}})", accountCode, amount);
        }
        catch (PostgresException ex) when (ex.SqlState == "P0001")
        {
            throw new ApplicationException(ex.MessageText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при пополнении баланса для аккаунта {AccountCode}", accountCode);
            throw;
        }
    }

    public async Task<int> CreateBookingAsync(int accountCode, int computerCode, DateTime startDate, DateTime endDate)
    {
        try
        {
            var result = await _context.Database.SqlQueryRaw<int>("SELECT club_stuff.create_booking({0}, {1}, {2}, {3}) AS \"Value\"", accountCode, computerCode, startDate, endDate).FirstOrDefaultAsync();

            return result;
        }
        catch (PostgresException ex) when (ex.SqlState == "P0001")
        {
            throw new ApplicationException(ex.MessageText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании бронирования для аккаунта {AccountCode}", accountCode);
            throw;
        }
    }

    public async Task CancelBookingAsync(int bookingCode)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync($"SELECT club_stuff.cancel_booking({{0}})", bookingCode);
        }
        catch (PostgresException ex) when (ex.SqlState == "P0001")
        {
            throw new ApplicationException(ex.MessageText);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отмене бронирования {BookingCode}", bookingCode);
            throw;
        }
    }

    public async Task EndExpiredSessionsAsync()
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync($"SELECT club_stuff.end_expired_sessions();");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при завершении просроченных сессий");
            throw;
        }
    }

    public async Task<List<Computer>> GetAvailableComputersAsync(DateTime startTime, DateTime endTime)
    {
        var computers = await _context.Computers.ToListAsync();
        var availableComputers = new List<Computer>();

        foreach (var computer in computers)
        {
            if (await IsComputerAvailableAsync(computer.ComputerCode, startTime, endTime))
            {
                availableComputers.Add(computer);
            }
        }

        return availableComputers;
    }

    public async Task<List<Tariff>> GetAvailableTariffsAsync()
    {
        return await _context.Tariffs.ToListAsync();
    }

    public async Task<List<Session>> GetUserActiveSessionsAsync(int accountCode)
    {
        return await _context.Sessions
            .Include(s => s.ComputerCodeNavigation)
            .Include(s => s.TariffCodeNavigation)
            .Where(s => s.AccountCode == accountCode && s.EndOfCurrentSession == null)
            .ToListAsync();
    }

    public async Task<List<Booking>> GetUserActiveBookingsAsync(int accountCode)
    {
        return await _context.Bookings
            .Include(b => b.ComputerCodeNavigation)
            .Where(b => b.AccountCode == accountCode && b.EndDate > DateTime.Now)
            .OrderBy(b => b.StartDate)
            .ToListAsync();
    }
}