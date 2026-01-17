using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models.ViewModels
{
    public class FastSellingReportViewModel
    {
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.Now.AddDays(-30);
        
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; } = DateTime.Now;
        
        [Display(Name = "Top Products")]
        [Range(5, 100)]
        public int TopCount { get; set; } = 10;
        
        [Display(Name = "Category")]
        public int? CategoryID { get; set; }
        
        public List<Category> Categories { get; set; } = new List<Category>();
        
        public List<FastSellingProductItem> Products { get; set; } = new List<FastSellingProductItem>();
    }
    
    public class FastSellingProductItem
    {
        public int ProductID { get; set; }
        
        public string ProductName { get; set; }
        
        public string CategoryName { get; set; }
        
        public int TotalQuantitySold { get; set; }
        
        public decimal TotalSalesValue { get; set; }
        
        public decimal AveragePrice => TotalQuantitySold > 0 ? TotalSalesValue / TotalQuantitySold : 0;
        
        public int Rank { get; set; }
    }
} 