using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models.ViewModels
{
    public class LowStockReportViewModel
    {
        [Display(Name = "Low Stock Threshold")]
        [Range(1, 1000)]
        public int LowStockThreshold { get; set; } = 10;
        
        [Display(Name = "Category")]
        public int? CategoryID { get; set; }
        
        public List<Category> Categories { get; set; } = new List<Category>();
        
        public List<LowStockProductItem> Products { get; set; } = new List<LowStockProductItem>();
    }
    
    public class LowStockProductItem
    {
        public int ProductID { get; set; }
        
        public string ProductName { get; set; }
        
        public string CategoryName { get; set; }
        
        public decimal Price { get; set; }
        
        public int CurrentStock { get; set; }
        
        public int LowStockThreshold { get; set; }
        
        public int StockDeficit => LowStockThreshold - CurrentStock;
        
        public decimal EstimatedRestockValue => StockDeficit * Price;
    }
} 