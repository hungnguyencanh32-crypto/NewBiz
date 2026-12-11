
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewBiz.Models
{
    [Table("tblBlockedEmail")]
    public class BlockedEmail
    {
        [Key]
        public int BlockID { get; set; }

        [Required]
        [StringLength(255)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        public DateTime BlockedAt { get; set; }
            = DateTime.Now;

        [StringLength(500)]
        public string? Reason { get; set; }
    }
}
