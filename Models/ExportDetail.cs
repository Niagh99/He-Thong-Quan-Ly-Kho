using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class ExportDetail
    {
        [Key]
        public int DetailID { get; set; }
        
        [ForeignKey("ExportReceipt")]
        public int ReceiptID { get; set; }
        
        [ForeignKey("Product")]
        public int ProductID { get; set; }
        
        [Required]
        public int Quantity { get; set; }
        
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }
        
        // Navigation properties
        public ExportReceipt? ExportReceipt { get; set; }
        public Product? Product { get; set; }
    }
} 