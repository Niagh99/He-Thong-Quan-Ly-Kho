using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using DoAnCoSo.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoAnCoSo.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _context;

    public HomeController(ILogger<HomeController> logger, AppDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Get total products
        ViewBag.TotalProducts = await _context.Products.CountAsync();
        
        // Get today's stock in (imports)
        var today = DateTime.Today;
        var todayImports = await _context.ImportDetails
            .Include(id => id.ImportReceipt)
            .Where(id => id.ImportReceipt.Date.Date == today)
            .SumAsync(id => id.Quantity);
            
        ViewBag.TotalStockInToday = todayImports;
        
        // Get today's stock out (exports)
        var todayExports = await _context.ExportDetails
            .Include(ed => ed.ExportReceipt)
            .Where(ed => ed.ExportReceipt.Date.Date == today)
            .SumAsync(ed => ed.Quantity);
            
        ViewBag.TodayStockIn = todayImports;
        ViewBag.TodayStockOut = todayExports;
        
        // Get low stock alerts
        var lowStockThreshold = 10; // You can make this configurable
        ViewBag.LowStockAlerts = await _context.Products
            .Include(p => p.ImportDetails)
            .Include(p => p.ExportDetails)
            .Where(p => 
                (p.ImportDetails.Sum(id => id.Quantity) - p.ExportDetails.Sum(ed => ed.Quantity)) < lowStockThreshold)
            .CountAsync();
            
        // Get low stock products for display
        var lowStockProducts = await _context.Products
            .Include(p => p.ImportDetails)
            .Include(p => p.ExportDetails)
            .Where(p => 
                (p.ImportDetails.Sum(id => id.Quantity) - p.ExportDetails.Sum(ed => ed.Quantity)) < lowStockThreshold)
            .Take(5)
            .Select(p => new {
                Name = p.Name,
                Stock = p.ImportDetails.Sum(id => id.Quantity) - p.ExportDetails.Sum(ed => ed.Quantity)
            })
            .ToListAsync();
            
        ViewBag.LowStockProducts = lowStockProducts;
        
        // Get fast selling products
        var lastMonth = DateTime.Today.AddDays(-30);
        
        ViewBag.FastSellingProducts = await _context.Products
            .Where(p => p.ExportDetails.Any(ed => ed.ExportReceipt.Date >= lastMonth))
            .CountAsync();
            
        // Get top selling products
        var topSellingProducts = await _context.Products
            .Where(p => p.ExportDetails.Any(ed => ed.ExportReceipt.Date >= lastMonth))
            .Select(p => new {
                ProductID = p.ProductID,
                Name = p.Name,
                SoldQuantity = p.ExportDetails
                    .Where(ed => ed.ExportReceipt.Date >= lastMonth)
                    .Sum(ed => ed.Quantity)
            })
            .OrderByDescending(p => p.SoldQuantity)
            .Take(5)
            .ToListAsync();
            
        // Add rank to the products
        var rankedProducts = topSellingProducts
            .Select((p, index) => new {
                Rank = index + 1,
                p.Name,
                p.SoldQuantity
            })
            .ToList();
            
        ViewBag.TopSellingProducts = rankedProducts;
        
        // Get recent activities
        var recentActivities = new List<dynamic>();
        
        // Get recent import receipts
        var recentImports = await _context.ImportReceipts
            .Include(ir => ir.Supplier)
            .OrderByDescending(ir => ir.Date)
            .Take(3)
            .Select(ir => new {
                Title = $"Import Receipt #{ir.ReceiptID}",
                TitleVn = $"Phiếu nhập kho #{ir.ReceiptID}",
                Description = $"Imported from {ir.Supplier.Name}",
                DescriptionVn = $"Nhập từ {ir.Supplier.Name}",
                Time = ir.Date
            })
            .ToListAsync();
            
        recentActivities.AddRange(recentImports);
        
        // Get recent export receipts
        var recentExports = await _context.ExportReceipts
            .Include(er => er.Customer)
            .OrderByDescending(er => er.Date)
            .Take(3)
            .Select(er => new {
                Title = $"Export Receipt #{er.ReceiptID}",
                TitleVn = $"Phiếu xuất kho #{er.ReceiptID}",
                Description = $"Exported to {er.Customer.Name}",
                DescriptionVn = $"Xuất cho {er.Customer.Name}",
                Time = er.Date
            })
            .ToListAsync();
            
        recentActivities.AddRange(recentExports);
        
        // Sort combined activities by date
        ViewBag.RecentActivities = recentActivities
            .OrderByDescending(a => a.Time)
            .Take(5)
            .ToList();

        // --- Compute Stockout-based recommendations (30 ngày gần nhất) ---
        var recStart = DateTime.Today.AddDays(-30);
        var recEnd = DateTime.Now.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

        // Lấy thông tin sản phẩm cơ bản
        var productInfo = await _context.Products
            .Select(p => new { p.ProductID, p.Name, p.StockQty })
            .ToDictionaryAsync(p => p.ProductID);

        // Sự kiện trước khoảng (tồn đầu kỳ)
        var priorImportEvents = await _context.ImportDetails
            .Where(id => id.ImportReceipt.Date < recStart)
            .Select(id => new { id.ProductID, QuantityChange = id.Quantity })
            .ToListAsync();

        var priorExportEvents = await _context.ExportDetails
            .Where(ed => ed.ExportReceipt.Date < recStart)
            .Select(ed => new { ed.ProductID, QuantityChange = -ed.Quantity })
            .ToListAsync();

        // Sự kiện trong khoảng (dùng để đếm stockout và sales)
        var inRangeImportEvents = await _context.ImportDetails
            .Where(id => id.ImportReceipt.Date >= recStart && id.ImportReceipt.Date <= recEnd)
            .Select(id => new { id.ProductID, QuantityChange = id.Quantity, Date = id.ImportReceipt.Date, IsImport = true, Sequence = id.DetailID })
            .ToListAsync();

        var inRangeExportEvents = await _context.ExportDetails
            .Where(ed => ed.ExportReceipt.Date >= recStart && ed.ExportReceipt.Date <= recEnd)
            .Select(ed => new { ed.ProductID, QuantityChange = -ed.Quantity, Date = ed.ExportReceipt.Date, IsImport = false, Sequence = ed.DetailID })
            .ToListAsync();

        // Số lần bán (chi tiết export) theo sản phẩm trong khoảng
        var productSalesCounts = inRangeExportEvents
            .GroupBy(e => e.ProductID)
            .ToDictionary(g => g.Key, g => g.Count());

        // Tập hợp product ids liên quan
        var prodIds = inRangeImportEvents.Select(e => e.ProductID)
            .Concat(inRangeExportEvents.Select(e => e.ProductID))
            .Concat(priorImportEvents.Select(e => e.ProductID))
            .Concat(priorExportEvents.Select(e => e.ProductID))
            .Distinct()
            .ToList();

        var recList = new List<dynamic>();

        foreach (var pid in prodIds)
        {
            // Tồn đầu kỳ
            int currentStock = priorImportEvents.Where(e => e.ProductID == pid).Sum(e => e.QuantityChange)
                             + priorExportEvents.Where(e => e.ProductID == pid).Sum(e => e.QuantityChange);

            // Lấy các sự kiện trong khoảng theo thứ tự
            var events = inRangeImportEvents.Where(e => e.ProductID == pid).Cast<dynamic>()
                .Concat(inRangeExportEvents.Where(e => e.ProductID == pid).Cast<dynamic>())
                .OrderBy(e => e.Date).ThenBy(e => e.IsImport ? 0 : 1).ThenBy(e => e.Sequence)
                .ToList();

            int stockoutCount = 0;
            DateTime? lastStockout = null;

            foreach (var ev in events)
            {
                int previous = currentStock;
                currentStock += (int)ev.QuantityChange;
                if (!ev.IsImport && previous > 0 && currentStock <= 0)
                {
                    stockoutCount++;
                    lastStockout = ev.Date;
                }
            }

            if (stockoutCount > 0)
            {
                productSalesCounts.TryGetValue(pid, out var salesCount);
                var denom = salesCount + stockoutCount;
                var stockoutPct = denom == 0 ? 0m : Math.Round((decimal)stockoutCount / denom * 100, 2);

                // Lấy thông tin product
                productInfo.TryGetValue(pid, out var info);
                var currentStockFromProduct = info?.StockQty ?? currentStock;

                recList.Add(new
                {
                    ProductID = pid,
                    Name = info?.Name ?? $"Sản phẩm #{pid}",
                    StockoutPercentage = stockoutPct,
                    StockoutCount = stockoutCount,
                    SalesCount = salesCount,
                    LastStockout = lastStockout,
                    CurrentStock = currentStockFromProduct
                });
            }
        }

        // Chỉ giữ sản phẩm thực sự có tồn kho thấp theo ngưỡng
        var lowStockRec = recList
            .Where(r => (int)r.CurrentStock < lowStockThreshold)
            .OrderByDescending(r => r.StockoutPercentage)
            .ToList();

        ViewBag.StockoutRecommendations = lowStockRec.Take(10).ToList();

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [HttpPost]
    public async Task<IActionResult> CreateSampleData()
    {
        try
        {
            // Kiểm tra xem đã có dữ liệu chưa
            if (_context.Categories.Any() || _context.Products.Any() || _context.Suppliers.Any())
            {
                return Json(new { success = false, message = "Dữ liệu mẫu đã tồn tại!" });
            }

            // Thêm Categories
            var categories = new[]
            {
                new Category { CategoryName = "Điện tử" },
                new Category { CategoryName = "Thời trang" },
                new Category { CategoryName = "Gia dụng" },
                new Category { CategoryName = "Sách" },
                new Category { CategoryName = "Thực phẩm" }
            };
            _context.Categories.AddRange(categories);
            await _context.SaveChangesAsync();

            // Thêm Suppliers
            var suppliers = new[]
            {
                new Supplier { Name = "Công ty ABC", Address = "123 Đường A, Q.1, TP.HCM", Phone = "0901234567", Email = "abc@company.com" },
                new Supplier { Name = "Nhà cung cấp XYZ", Address = "456 Đường B, Q.2, TP.HCM", Phone = "0907654321", Email = "xyz@supplier.com" },
                new Supplier { Name = "Công ty DEF", Address = "789 Đường C, Q.3, TP.HCM", Phone = "0909876543", Email = "def@company.com" }
            };
            _context.Suppliers.AddRange(suppliers);
            await _context.SaveChangesAsync();

            // Thêm Products
            var products = new[]
            {
                new Product { Name = "Điện thoại Samsung Galaxy", Description = "Điện thoại thông minh Samsung Galaxy Series", Unit = "Cái", ImportPrice = 8000000, ExportPrice = 10000000, StockQty = 50, CategoryID = 1 },
                new Product { Name = "Laptop Dell Inspiron", Description = "Laptop Dell Inspiron 15 inch", Unit = "Cái", ImportPrice = 15000000, ExportPrice = 18000000, StockQty = 20, CategoryID = 1 },
                new Product { Name = "Áo thun nam", Description = "Áo thun nam cotton 100%", Unit = "Cái", ImportPrice = 150000, ExportPrice = 250000, StockQty = 100, CategoryID = 2 },
                new Product { Name = "Quần jeans nữ", Description = "Quần jeans nữ slim fit", Unit = "Cái", ImportPrice = 300000, ExportPrice = 450000, StockQty = 80, CategoryID = 2 },
                new Product { Name = "Nồi cơm điện", Description = "Nồi cơm điện Panasonic 1.8L", Unit = "Cái", ImportPrice = 800000, ExportPrice = 1200000, StockQty = 30, CategoryID = 3 },
                new Product { Name = "Sách lập trình", Description = "Sách học lập trình C#", Unit = "Cuốn", ImportPrice = 200000, ExportPrice = 350000, StockQty = 25, CategoryID = 4 },
                new Product { Name = "Gạo ST25", Description = "Gạo ST25 cao cấp 5kg", Unit = "Bao", ImportPrice = 150000, ExportPrice = 200000, StockQty = 200, CategoryID = 5 },
                new Product { Name = "Mì tôm Hảo Hảo", Description = "Mì tôm Hảo Hảo thùng 30 gói", Unit = "Thùng", ImportPrice = 120000, ExportPrice = 150000, StockQty = 150, CategoryID = 5 },
                new Product { Name = "Tai nghe Bluetooth", Description = "Tai nghe Bluetooth không dây", Unit = "Cái", ImportPrice = 500000, ExportPrice = 750000, StockQty = 40, CategoryID = 1 },
                new Product { Name = "Bàn phím cơ", Description = "Bàn phím cơ gaming RGB", Unit = "Cái", ImportPrice = 800000, ExportPrice = 1200000, StockQty = 15, CategoryID = 1 }
            };
            _context.Products.AddRange(products);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Đã tạo dữ liệu mẫu thành công! Các sản phẩm có ID từ 1-10." });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = $"Lỗi tạo dữ liệu: {ex.Message}" });
        }
    }
}