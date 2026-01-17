using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class TransactionLog
    {
        [Key]
        public int LogID { get; set; }
        
        [ForeignKey("User")]
        public int UserID { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string Action { get; set; } = string.Empty;
        
        [Required]
        [Column(TypeName = "datetime")]
        public DateTime DateTime { get; set; }
        
        [MaxLength(255)]
        public string Description { get; set; } = string.Empty;
        
        // Navigation property
        public User? User { get; set; }
    }
} 