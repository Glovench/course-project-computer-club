using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace computer_bd.Models;

public partial class Booking
{
    [Key]
    public int BookingCode { get; set; }

    [Required]
    public int AccountCode { get; set; }

    [Required]
    public int ComputerCode { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [Required]
    public DateTime BookingDate { get; set; }

    [ForeignKey("AccountCode")]
    public virtual Account? AccountCodeNavigation { get; set; }

    [ForeignKey("ComputerCode")]
    public virtual Computer? ComputerCodeNavigation { get; set; }
}
