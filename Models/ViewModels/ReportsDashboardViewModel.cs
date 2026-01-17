namespace DoAnCoSo.Models.ViewModels
{
    public class ReportsDashboardViewModel
    {
        public int TotalReportTypes { get; set; }
        public int TotalSalesTransactions { get; set; }
        public int TotalStockoutEvents { get; set; }
        public decimal StockoutPercentage { get; set; }
    }
}

