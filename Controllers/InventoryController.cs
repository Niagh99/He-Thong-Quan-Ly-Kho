using DoAnCoSo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DoAnCoSo.Controllers
{
    public class InventoryController : Controller
    {
        private readonly AppDbContext _context;

        public InventoryController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Inventory
        public async Task<IActionResult> Index(string searchString, int? categoryId, string stockStatus)
        {
            ViewData["CurrentFilter"] = searchString;
            ViewData["CategoryId"] = categoryId;
            ViewData["StockStatus"] = stockStatus;
            ViewData["Categories"] = new SelectList(_context.Categories, "CategoryID", "CategoryName");

            var query = _context.Products.Include(p => p.Category).AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(p => p.Name.Contains(searchString) || p.Description.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryID == categoryId.Value);
            }

            if (!string.IsNullOrEmpty(stockStatus))
            {
                switch (stockStatus)
                {
                    case "OutOfStock":
                        query = query.Where(p => p.StockQty == 0);
                        break;
                    case "LowStock":
                        query = query.Where(p => p.StockQty > 0 && p.StockQty <= 10);
                        break;
                    case "InStock":
                        query = query.Where(p => p.StockQty > 10);
                        break;
                }
            }

            // Order by stock quantity (low to high)
            query = query.OrderBy(p => p.StockQty);

            return View(await query.ToListAsync());
        }

        // GET: Inventory/ProductHistory/5
        public async Task<IActionResult> ProductHistory(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.ProductID == id);

            if (product == null)
            {
                return NotFound();
            }

            ViewData["Product"] = product;

            // Get import details for this product
            var importDetails = await _context.ImportDetails
                .Where(d => d.ProductID == id)
                .Include(d => d.ImportReceipt)
                .ThenInclude(r => r.Supplier)
                .OrderByDescending(d => d.ImportReceipt.Date)
                .ToListAsync();

            ViewData["ImportDetails"] = importDetails;

            // Get export details for this product
            var exportDetails = await _context.ExportDetails
                .Where(d => d.ProductID == id)
                .Include(d => d.ExportReceipt)
                .ThenInclude(r => r.Customer)
                .OrderByDescending(d => d.ExportReceipt.Date)
                .ToListAsync();

            ViewData["ExportDetails"] = exportDetails;

            return View();
        }

        // GET: Inventory/StockReport
        public async Task<IActionResult> StockReport()
        {
            var model = new InventoryStockReportViewModel
            {
                TotalProducts = await _context.Products.CountAsync(),
                TotalCategories = await _context.Categories.CountAsync(),
                TotalValue = await _context.Products.SumAsync(p => p.StockQty * p.ImportPrice),
                OutOfStockCount = await _context.Products.CountAsync(p => p.StockQty == 0),
                LowStockCount = await _context.Products.CountAsync(p => p.StockQty > 0 && p.StockQty <= 10),
                MostStockedProducts = await _context.Products
                    .Include(p => p.Category)
                    .OrderByDescending(p => p.StockQty)
                    .Take(5)
                    .ToListAsync(),
                LeastStockedProducts = await _context.Products
                    .Include(p => p.Category)
                    .Where(p => p.StockQty > 0)
                    .OrderBy(p => p.StockQty)
                    .Take(5)
                    .ToListAsync(),
                CategorySummaries = await _context.Categories
                    .Select(c => new CategorySummary
                    {
                        Category = c,
                        ProductCount = c.Products.Count,
                        TotalStock = c.Products.Sum(p => p.StockQty),
                        TotalValue = c.Products.Sum(p => p.StockQty * p.ImportPrice)
                    })
                    .ToListAsync()
            };

            return View(model);
        }

        // GET: Inventory/TransactionReport
        public async Task<IActionResult> TransactionReport(int? days)
        {
            days ??= 30; // Default to 30 days if not specified
            ViewData["Days"] = days;

            var startDate = System.DateTime.Now.AddDays(-days.Value);

            var importReceipts = await _context.ImportReceipts
                .Include(r => r.Supplier)
                .Include(r => r.ImportDetails)
                .Where(r => r.Date >= startDate)
                .OrderByDescending(r => r.Date)
                .ToListAsync();

            var exportReceipts = await _context.ExportReceipts
                .Include(r => r.Customer)
                .Include(r => r.ExportDetails)
                .Where(r => r.Date >= startDate)
                .OrderByDescending(r => r.Date)
                .ToListAsync();

            var model = new InventoryTransactionReportViewModel
            {
                Days = days.Value,
                StartDate = startDate,
                ImportTotal = importReceipts.SelectMany(r => r.ImportDetails).Sum(d => d.Price * d.Quantity),
                ExportTotal = exportReceipts.SelectMany(r => r.ExportDetails).Sum(d => d.Price * d.Quantity),
                ImportTransactionCount = importReceipts.Count,
                ExportTransactionCount = exportReceipts.Count,
                ImportReceipts = importReceipts,
                ExportReceipts = exportReceipts
            };

            return View(model);
        }
    }

    public class InventoryStockReportViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public decimal TotalValue { get; set; }
        public int OutOfStockCount { get; set; }
        public int LowStockCount { get; set; }
        public List<Product> MostStockedProducts { get; set; }
        public List<Product> LeastStockedProducts { get; set; }
        public List<CategorySummary> CategorySummaries { get; set; }
    }

    public class CategorySummary
    {
        public Category Category { get; set; }
        public int ProductCount { get; set; }
        public int TotalStock { get; set; }
        public decimal TotalValue { get; set; }
    }

    public class InventoryTransactionReportViewModel
    {
        public int Days { get; set; }
        public System.DateTime StartDate { get; set; }
        public decimal ImportTotal { get; set; }
        public decimal ExportTotal { get; set; }
        public int ImportTransactionCount { get; set; }
        public int ExportTransactionCount { get; set; }
        public List<ImportReceipt> ImportReceipts { get; set; }
        public List<ExportReceipt> ExportReceipts { get; set; }
    }
} 