using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models
{
    public class Supplier
    {
        [Key]
        public int SupplierID { get; set; }
        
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
        
        // Navigation property
        public ICollection<ImportReceipt>? ImportReceipts { get; set; }
    }
} 