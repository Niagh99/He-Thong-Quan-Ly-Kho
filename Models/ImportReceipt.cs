using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class ImportReceipt
    {
        [Key]
        public int ReceiptID { get; set; }
        
        [Required]
        [Column(TypeName = "datetime")]
        public DateTime Date { get; set; }
        
        [ForeignKey("Supplier")]
        public int SupplierID { get; set; }
        
        // Navigation properties
        public Supplier? Supplier { get; set; }
        public ICollection<ImportDetail>? ImportDetails { get; set; }
    }
} 