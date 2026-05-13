using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace computer_bd.Models;

public partial class Payment
{
    [Key]
    public int PaymentCode { get; set; }

    [Required]
    public int AccountCode { get; set; }

    [Required]
    [Precision(10, 2)]
    public decimal Amount { get; set; }

    [Required]
    public DateTime PaymentDate { get; set; } = DateTime.Now;

    [Required]
    [StringLength(50)]
    [RegularExpression("^(начисление денег на баланс|списание денег с баланса)$")]
    public string PaymentType { get; set; } = null!;

    [Required]
    [StringLength(50)]
    [RegularExpression("^(на рассмотрении|успешно|неудачно)$")]
    public string Status { get; set; } = null!;

    [ForeignKey("AccountCode")]
    public virtual Account? AccountCodeNavigation { get; set; }
}
