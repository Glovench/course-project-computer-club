using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace computer_bd.Models;

public partial class Role
{
    [Key]
    public int RoleCode { get; set; }

    [Required]
    [StringLength(50)]
    public string Designation { get; set; } = null!;

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
}