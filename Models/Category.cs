using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models
{
    public class Category
    {
        [Key]
        public int CategoryID { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string CategoryName { get; set; } = string.Empty;
        
        // Navigation property
        public ICollection<Product>? Products { get; set; }
    }
} 