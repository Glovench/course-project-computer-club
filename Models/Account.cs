using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace computer_bd.Models;

public partial class Account
{
    [Key]
    public int AccountCode { get; set; }

    [Required(ErrorMessage = "Введите имя")]
    [RegularExpression(@"^[а-яА-Яa-zA-Z]+$", ErrorMessage = "Имя должно содержать только текстовые символы")]
    [StringLength(50)]
    [Display(Name = "Имя")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Введите фамилию")]
    [RegularExpression(@"^[а-яА-Яa-zA-Z]+$", ErrorMessage = "Фамилия должно содержать только текстовые символы")]
    [StringLength(50)]
    [Display(Name = "Фамилия")]
    public string Surname { get; set; } = null!;

    [StringLength(50)]
    [RegularExpression(@"^[а-яА-Яa-zA-Z]+$", ErrorMessage = "Отчество должно содержать только текстовые символы")]
    [Display(Name = "Отчество")]
    public string? Patronymic { get; set; }

    [Required(ErrorMessage = "Введите почту")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+@[a-zA-Z0-9]+\.[a-zA-Z]{2,}$", ErrorMessage = "Некорректная почта")]
    [StringLength(100)]
    [Display(Name = "Почта")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Введите телефон")]
    [RegularExpression(@"^\+[0-9]{11}$", ErrorMessage = "Некорректный номер телефона")]
    [StringLength(12)]
    [Display(Name = "Телефон")]
    public string Number { get; set; } = null!;

    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен быть от 6 до 100 символов")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = null!;

    [NotMapped]
    [Required(ErrorMessage = "Введите пароль")]
    [Compare("Password", ErrorMessage = "Пароли не совпадают, повторите ввод")]
    [DataType(DataType.Password)]
    [Display(Name = "Подтвердите пароль")]
    public string? ConfirmPassword { get; set; }

    [Required]
    [Precision(10, 2)]
    public decimal Balance { get; set; } = 0;

    [Required]
    public TimeSpan AvailableMinutes { get; set; }

    [Required]
    public int RoleCode { get; set; }

    [ForeignKey("RoleCode")]
    public virtual Role? RoleCodeNavigation { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    [NotMapped]
    public string FullName => $"{Surname} {Name} {Patronymic}".Trim();

    [NotMapped]
    public int AvailableMinutesInt => (int)AvailableMinutes.TotalMinutes;
}