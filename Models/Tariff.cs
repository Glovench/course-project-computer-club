using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace computer_bd.Models;

public partial class Tariff
{
    [Key]
    public int TariffCode { get; set; }

    [Required]
    [Precision(10, 2)]
    public decimal Cost { get; set; }

    [Required]
    [StringLength(30)]
    public string NameTariff { get; set; } = null!;

    [Required]
    public string Description { get; set; } = null!;

    [Required]
    public TimeSpan AmountOfTimeIncluded { get; set; }

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    [NotMapped]
    public int IncludedMinutes => (int)AmountOfTimeIncluded.TotalMinutes;
}
