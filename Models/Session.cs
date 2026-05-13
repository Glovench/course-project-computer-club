using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace computer_bd.Models;

public partial class Session
{
    [Key]
    public int SessionCode { get; set; }

    [Required]
    public int AccountCode { get; set; }

    [Required]
    public int ComputerCode { get; set; }

    [Required]
    public int TariffCode { get; set; }

    [Required]
    public DateTime StartOfCurrentSession { get; set; }

    public DateTime? EndOfCurrentSession { get; set; }

    [Required]
    public DateTime ExpectedEndOfTheCurrentSession { get; set; }

    [ForeignKey("AccountCode")]
    public virtual Account? AccountCodeNavigation { get; set; }

    [ForeignKey("ComputerCode")]
    public virtual Computer? ComputerCodeNavigation { get; set; }

    [ForeignKey("TariffCode")]
    public virtual Tariff? TariffCodeNavigation { get; set; }

    [NotMapped]
    public string Status => EndOfCurrentSession.HasValue ? "Завершена" : "Активна";
}
