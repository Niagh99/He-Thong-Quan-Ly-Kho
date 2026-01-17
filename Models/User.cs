using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class User
    {
        [Key]
        public int UserID { get; set; }
        
        [Required(ErrorMessage = "Username is required")]
        [MaxLength(50)]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Password is required")]
        [Display(Name = "Password Hash")]
        public string PasswordHash { get; set; } = string.Empty;
        
        [Required]
        [Display(Name = "Password Salt")]
        public string PasswordSalt { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Role is required")]
        [Display(Name = "Role")]
        public string Role { get; set; } = "staff"; // Default role
        
        [NotMapped]
        [Display(Name = "Password")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
        
        // Navigation property
        public ICollection<TransactionLog>? TransactionLogs { get; set; }
        public Employee? Employee { get; set; }
    }
} 