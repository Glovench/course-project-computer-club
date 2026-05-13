using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Models;

public partial class Computer
{
    [Key]
    public int ComputerCode { get; set; }

    [Required]
    public string Specifications { get; set; } = null!;

    [Required]
    [StringLength(50)]
    [RegularExpression("^(занят|свободен)$")]
    public string Status { get; set; } = null!;

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();
}
