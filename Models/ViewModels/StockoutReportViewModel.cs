using System;
using System.Collections.Generic;

namespace DoAnCoSo.Models.ViewModels
{
    public class StockoutReportViewModel
    {
        public int TotalStockoutEvents { get; set; }
        public int TotalSalesTransactions { get; set; }
        public decimal StockoutPercentage { get; set; }
        public List<StockoutProductItem> ProductStockouts { get; set; } = new();
        public StockoutProductItem? HighestStockoutPercentageProduct { get; set; }
        public StockoutProductItem? LowestStockoutPercentageProduct { get; set; }
    }

    public class StockoutProductItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int StockoutCount { get; set; }
        public int SalesCount { get; set; }
        public DateTime? LastStockoutDate { get; set; }
        public int CurrentStock { get; set; }
        public decimal StockoutPercentage { get; set; }
    }
}

