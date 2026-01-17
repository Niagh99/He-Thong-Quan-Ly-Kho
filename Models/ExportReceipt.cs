using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DoAnCoSo.Models
{
    public class ExportReceipt
    {
        [Key]
        public int ReceiptID { get; set; }
        
        [Required]
        [Column(TypeName = "datetime")]
        public DateTime Date { get; set; }
        
        [ForeignKey("Customer")]
        public int CustomerID { get; set; }
        
        // Navigation properties
        public Customer? Customer { get; set; }
        public ICollection<ExportDetail>? ExportDetails { get; set; }
    }
} 