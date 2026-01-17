using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnCoSo.Models.ViewModels
{
    public class TransactionReportViewModel
    {
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.Now.AddDays(-30);
        
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; } = DateTime.Now;
        
        [Display(Name = "Product")]
        public int? ProductID { get; set; }
        
        public List<Product> Products { get; set; } = new List<Product>();
        
        public List<TransactionItem> Transactions { get; set; } = new List<TransactionItem>();
        
        public decimal TotalImportValue { get; set; }
        
        public decimal TotalExportValue { get; set; }
        
        public decimal NetValue => TotalExportValue - TotalImportValue;
    }
    
    public class TransactionItem
    {
        public DateTime Date { get; set; }
        
        public string Type { get; set; } // "Import" or "Export"
        
        public int ReceiptID { get; set; }
        
        public int ProductID { get; set; }
        
        public string ProductName { get; set; }
        
        public int Quantity { get; set; }
        
        public decimal Price { get; set; }
        
        public decimal Total => Quantity * Price;
        
        public string SupplierName { get; set; }
        
        public string CustomerName { get; set; }
        
        public string PartnerName => Type == "Import" ? SupplierName : CustomerName;
    }
} 