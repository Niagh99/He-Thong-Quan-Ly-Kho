using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class Product
    {
        [Key]
        public int ProductID { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;
        
        [Required]
        [MaxLength(20)]
        public string Unit { get; set; } = string.Empty;
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal ImportPrice { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal ExportPrice { get; set; }
        
        [Required]
        public int StockQty { get; set; }
        
        [MaxLength(50)]
        public string? SKU { get; set; }
        
        [ForeignKey("Category")]
        public int CategoryID { get; set; }
        
        // Navigation properties
        public Category? Category { get; set; }
        public ICollection<ImportDetail>? ImportDetails { get; set; }
        public ICollection<ExportDetail>? ExportDetails { get; set; }
    }
} 