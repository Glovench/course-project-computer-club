using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace computer_bd.Models;

public partial class ComputerClubContext : DbContext
{
    public ComputerClubContext()
    {
    }

    public ComputerClubContext(DbContextOptions<ComputerClubContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<Booking> Bookings { get; set; }

    public virtual DbSet<Computer> Computers { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

    public virtual DbSet<Tariff> Tariffs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql("Server=localhost;Database=computer_club;Username=postgres;Password=;Persist Security Info=True");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.AccountCode).HasName("account_pkey");

            entity.ToTable("account", "club_stuff");

            entity.HasIndex(e => e.Email, "account_email_key").IsUnique();

            entity.HasIndex(e => e.Number, "account_number_key").IsUnique();

            entity.Property(e => e.AccountCode).HasColumnName("account_code");
            entity.Property(e => e.AvailableMinutes).HasColumnName("available_minutes");
            entity.Property(e => e.Balance)
                .HasPrecision(10, 2)
                .HasColumnName("balance");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .HasColumnName("email");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
            entity.Property(e => e.Number)
                .HasMaxLength(12)
                .IsFixedLength()
                .HasColumnName("number");
            entity.Property(e => e.Password)
                .HasMaxLength(50)
                .HasColumnName("password");
            entity.Property(e => e.Patronymic)
                .HasMaxLength(50)
                .HasColumnName("patronymic");
            entity.Property(e => e.RoleCode).HasColumnName("role_code");
            entity.Property(e => e.Surname)
                .HasMaxLength(50)
                .HasColumnName("surname");

            entity.HasOne(d => d.RoleCodeNavigation).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.RoleCode)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("account_role_code_fkey");
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.BookingCode).HasName("booking_pkey");

            entity.ToTable("booking", "club_stuff");

            entity.Property(e => e.BookingCode).HasColumnName("booking_code");
            entity.Property(e => e.AccountCode).HasColumnName("account_code");
            entity.Property(e => e.BookingDate)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("booking_date");
            entity.Property(e => e.ComputerCode).HasColumnName("computer_code");
            entity.Property(e => e.EndDate)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("end_date");
            entity.Property(e => e.StartDate)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("start_date");

            entity.HasOne(d => d.AccountCodeNavigation).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.AccountCode)
                .HasConstraintName("booking_account_code_fkey");

            entity.HasOne(d => d.ComputerCodeNavigation).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ComputerCode)
                .HasConstraintName("booking_computer_code_fkey");
        });

        modelBuilder.Entity<Computer>(entity =>
        {
            entity.HasKey(e => e.ComputerCode).HasName("computer_pkey");

            entity.ToTable("computer", "club_stuff");

            entity.Property(e => e.ComputerCode).HasColumnName("computer_code");
            entity.Property(e => e.Specifications).HasColumnName("specifications");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasColumnName("status");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentCode).HasName("payment_pkey");

            entity.ToTable("payment", "club_stuff");

            entity.Property(e => e.PaymentCode).HasColumnName("payment_code");
            entity.Property(e => e.AccountCode).HasColumnName("account_code");
            entity.Property(e => e.Amount)
                .HasPrecision(10, 2)
                .HasColumnName("amount");
            entity.Property(e => e.PaymentDate)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("payment_date");
            entity.Property(e => e.PaymentType)
                .HasMaxLength(50)
                .HasColumnName("payment_type");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .HasColumnName("status");

            entity.HasOne(d => d.AccountCodeNavigation).WithMany(p => p.Payments)
                .HasForeignKey(d => d.AccountCode)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("payment_account_code_fkey");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleCode).HasName("role_pkey");

            entity.ToTable("role", "club_stuff");

            entity.HasIndex(e => e.Designation, "role_designation_key").IsUnique();

            entity.Property(e => e.RoleCode).HasColumnName("role_code");
            entity.Property(e => e.Designation)
                .HasMaxLength(50)
                .HasColumnName("designation");
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(e => e.SessionCode).HasName("session_pkey");

            entity.ToTable("session", "club_stuff");

            entity.HasIndex(e => new { e.AccountCode, e.ComputerCode }, "session_active_unique_index")
                .IsUnique()
                .HasFilter("(end_of_current_session IS NULL)");

            entity.Property(e => e.SessionCode).HasColumnName("session_code");
            entity.Property(e => e.AccountCode).HasColumnName("account_code");
            entity.Property(e => e.ComputerCode).HasColumnName("computer_code");
            entity.Property(e => e.EndOfCurrentSession)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("end_of_current_session");
            entity.Property(e => e.ExpectedEndOfTheCurrentSession)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("expected_end_of_the_current_session");
            entity.Property(e => e.StartOfCurrentSession)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("start_of_current_session");
            entity.Property(e => e.TariffCode).HasColumnName("tariff_code");

            entity.HasOne(d => d.AccountCodeNavigation).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.AccountCode)
                .HasConstraintName("session_account_code_fkey");

            entity.HasOne(d => d.ComputerCodeNavigation).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.ComputerCode)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("session_computer_code_fkey");

            entity.HasOne(d => d.TariffCodeNavigation).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.TariffCode)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("session_tariff_code_fkey");
        });

        modelBuilder.Entity<Tariff>(entity =>
        {
            entity.HasKey(e => e.TariffCode).HasName("tariff_pkey");

            entity.ToTable("tariff", "club_stuff");

            entity.HasIndex(e => e.NameTariff, "tariff_name_tariff_key").IsUnique();

            entity.Property(e => e.TariffCode).HasColumnName("tariff_code");
            entity.Property(e => e.AmountOfTimeIncluded).HasColumnName("amount_of_time_included");
            entity.Property(e => e.Cost)
                .HasPrecision(10, 2)
                .HasColumnName("cost");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.NameTariff)
                .HasMaxLength(30)
                .HasColumnName("name_tariff");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
