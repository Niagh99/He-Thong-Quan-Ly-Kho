using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models
{
    public class Customer
    {
        [Key]
        public int CustomerID { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(255)]
        public string Address { get; set; } = string.Empty;
        
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;
        
        [MaxLength(100)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        public int? UserID { get; set; } // Cho phép null nếu có khách lẻ
        
        // Navigation property
        public ICollection<ExportReceipt>? ExportReceipts { get; set; }
    }
} 