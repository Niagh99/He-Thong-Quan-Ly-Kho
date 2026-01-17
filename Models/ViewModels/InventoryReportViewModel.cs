using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models.ViewModels
{
    public class InventoryReportViewModel
    {
        public List<ProductInventoryItem> Products { get; set; } = new List<ProductInventoryItem>();
        
        public int LowStockThreshold { get; set; } = 10;
        
        public bool ShowLowStockOnly { get; set; } = false;
        
        [Display(Name = "Category")]
        public int? CategoryID { get; set; }
        
        public List<Category> Categories { get; set; } = new List<Category>();
    }
    
    public class ProductInventoryItem
    {
        public int ProductID { get; set; }
        
        public string ProductName { get; set; }
        
        public string CategoryName { get; set; }
        
        public decimal Price { get; set; }
        
        public int TotalImported { get; set; }
        
        public int TotalExported { get; set; }
        
        public int CurrentStock => TotalImported - TotalExported;
        
        public bool IsLowStock(int threshold) => CurrentStock < threshold;
    }
} 