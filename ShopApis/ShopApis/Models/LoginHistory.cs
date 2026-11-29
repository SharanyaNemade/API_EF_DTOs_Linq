using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShopApis.Models
{
    public class LoginHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }                    // FK

        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        public DateTime LoginTime { get; set; } = DateTime.UtcNow;

        [MaxLength(45)]
        public string? IpAddress { get; set; }
    }
}
