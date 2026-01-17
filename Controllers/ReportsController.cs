using DoAnCoSo.Models;
using DoAnCoSo.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoAnCoSo.Controllers
{
    public class ReportsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(AppDbContext context, ILogger<ReportsController> logger)
        {
            _context = context;
            _logger = logger;
        }
        
        // GET: Reports
        public async Task<IActionResult> Index()
        {
            var stockoutData = await GetStockoutDataAsync();

            // Thay đổi: stockout denominator = tổng giao dịch thành công + tổng số lần stockout
            var totalTransactionsWithFailures = stockoutData.TotalSalesTransactions + stockoutData.TotalStockoutEvents;

            var model = new ReportsDashboardViewModel
            {
                TotalReportTypes = 5,
                TotalSalesTransactions = stockoutData.TotalSalesTransactions,
                TotalStockoutEvents = stockoutData.TotalStockoutEvents,
                StockoutPercentage = totalTransactionsWithFailures == 0
                    ? 0
                    : Math.Round((decimal)stockoutData.TotalStockoutEvents / totalTransactionsWithFailures * 100, 2)
            };

            return View(model);
        }
        
        // GET: Reports/Inventory
        public async Task<IActionResult> Inventory(int? categoryId, bool showLowStockOnly = false, int lowStockThreshold = 10)
        {
            var viewModel = new InventoryReportViewModel
            {
                CategoryID = categoryId,
                ShowLowStockOnly = showLowStockOnly,
                LowStockThreshold = lowStockThreshold,
                Categories = await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync()
            };
            
            // Get all products with their import and export details
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.ImportDetails)
                .Include(p => p.ExportDetails)
                .AsQueryable();
                
            // Filter by category if specified
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryID == categoryId.Value);
            }
            
            // Get all products with their stock calculations
            var products = await query.ToListAsync();
            
            foreach (var product in products)
            {
                var totalImported = product.ImportDetails?.Sum(id => id.Quantity) ?? 0;
                var totalExported = product.ExportDetails?.Sum(ed => ed.Quantity) ?? 0;
                var currentStock = totalImported - totalExported;
                
                // Skip low stock items if not requested
                if (showLowStockOnly && currentStock >= lowStockThreshold)
                {
                    continue;
                }
                
                viewModel.Products.Add(new ProductInventoryItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.Name,
                    CategoryName = product.Category?.CategoryName ?? "Uncategorized",
                    Price = product.ExportPrice,
                    TotalImported = totalImported,
                    TotalExported = totalExported
                });
            }
            
            return View(viewModel);
        }
        
        // GET: Reports/Transactions
        public async Task<IActionResult> Transactions(DateTime? startDate, DateTime? endDate, int? productId)
        {
            var viewModel = new TransactionReportViewModel
            {
                StartDate = startDate ?? DateTime.Now.AddDays(-30),
                EndDate = endDate ?? DateTime.Now,
                ProductID = productId,
                Products = await _context.Products.OrderBy(p => p.Name).ToListAsync()
            };
            
            // Set the time component of end date to end of day
            var endDateWithTime = viewModel.EndDate.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            
            // Get import transactions
            var importQuery = _context.ImportDetails
                .Include(id => id.Product)
                .Include(id => id.ImportReceipt)
                .Include(id => id.ImportReceipt.Supplier)
                .Where(id => id.ImportReceipt.Date >= viewModel.StartDate && 
                             id.ImportReceipt.Date <= endDateWithTime)
                .AsQueryable();
                
            // Get export transactions
            var exportQuery = _context.ExportDetails
                .Include(ed => ed.Product)
                .Include(ed => ed.ExportReceipt)
                .Include(ed => ed.ExportReceipt.Customer)
                .Where(ed => ed.ExportReceipt.Date >= viewModel.StartDate && 
                             ed.ExportReceipt.Date <= endDateWithTime)
                .AsQueryable();
            
            // Filter by product if specified
            if (productId.HasValue)
            {
                importQuery = importQuery.Where(id => id.ProductID == productId.Value);
                exportQuery = exportQuery.Where(ed => ed.ProductID == productId.Value);
            }
            
            // Get import transactions
            var importTransactions = await importQuery.Select(id => new TransactionItem
            {
                Date = id.ImportReceipt.Date,
                Type = "Import",
                ReceiptID = id.ReceiptID,
                ProductID = id.ProductID,
                ProductName = id.Product.Name,
                Quantity = id.Quantity,
                Price = id.Price,
                SupplierName = id.ImportReceipt.Supplier.Name,
                CustomerName = null
            }).ToListAsync();
            
            // Get export transactions
            var exportTransactions = await exportQuery.Select(ed => new TransactionItem
            {
                Date = ed.ExportReceipt.Date,
                Type = "Export",
                ReceiptID = ed.ReceiptID,
                ProductID = ed.ProductID,
                ProductName = ed.Product.Name,
                Quantity = ed.Quantity,
                Price = ed.Price,
                SupplierName = null,
                CustomerName = ed.ExportReceipt.Customer.Name
            }).ToListAsync();
            
            // Combine transactions and sort by date
            viewModel.Transactions = importTransactions
                .Concat(exportTransactions)
                .OrderByDescending(t => t.Date)
                .ToList();
                
            // Calculate totals
            viewModel.TotalImportValue = importTransactions.Sum(t => t.Total);
            viewModel.TotalExportValue = exportTransactions.Sum(t => t.Total);
            
            return View(viewModel);
        }
        
        // GET: Reports/FastSelling
        public async Task<IActionResult> FastSelling(DateTime? startDate, DateTime? endDate, int? categoryId, int topCount = 10)
        {
            var viewModel = new FastSellingReportViewModel
            {
                StartDate = startDate ?? DateTime.Now.AddDays(-30),
                EndDate = endDate ?? DateTime.Now,
                CategoryID = categoryId,
                TopCount = Math.Min(100, Math.Max(5, topCount)),
                Categories = await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync()
            };
            
            // Set the time component of end date to end of day
            var endDateWithTime = viewModel.EndDate.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
            
            // Get products
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.ExportDetails)
                .ThenInclude(ed => ed.ExportReceipt)
                .AsQueryable();
                
            // Filter by category if specified
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryID == categoryId.Value);
            }
            
            var products = await query.ToListAsync();
            
            // Process products to get fast-selling items
            var fastSellingItems = new List<FastSellingProductItem>();
            
            foreach (var product in products)
            {
                // Filter export details by date
                var exportDetails = product.ExportDetails?
                    .Where(ed => ed.ExportReceipt.Date >= viewModel.StartDate && 
                                 ed.ExportReceipt.Date <= endDateWithTime)
                    .ToList();
                
                if (exportDetails == null || !exportDetails.Any())
                {
                    continue;
                }
                
                var totalQuantity = exportDetails.Sum(ed => ed.Quantity);
                var totalValue = exportDetails.Sum(ed => ed.Quantity * ed.Price);
                
                fastSellingItems.Add(new FastSellingProductItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.Name,
                    CategoryName = product.Category?.CategoryName ?? "Uncategorized",
                    TotalQuantitySold = totalQuantity,
                    TotalSalesValue = totalValue
                });
            }
            
            // Sort by highest quantity sold and take top N
            viewModel.Products = fastSellingItems
                .OrderByDescending(p => p.TotalQuantitySold)
                .Take(viewModel.TopCount)
                .ToList();
                
            // Add rank
            for (int i = 0; i < viewModel.Products.Count; i++)
            {
                viewModel.Products[i].Rank = i + 1;
            }
            
            return View(viewModel);
        }
        
        // GET: Reports/LowStock
        public async Task<IActionResult> LowStock(int? categoryId, int lowStockThreshold = 10)
        {
            var viewModel = new LowStockReportViewModel
            {
                CategoryID = categoryId,
                LowStockThreshold = lowStockThreshold,
                Categories = await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync()
            };
            
            // Get all products with their import and export details
            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.ImportDetails)
                .Include(p => p.ExportDetails)
                .AsQueryable();
                
            // Filter by category if specified
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryID == categoryId.Value);
            }
            
            // Get all products with their stock calculations
            var products = await query.ToListAsync();
            
            foreach (var product in products)
            {
                var totalImported = product.ImportDetails?.Sum(id => id.Quantity) ?? 0;
                var totalExported = product.ExportDetails?.Sum(ed => ed.Quantity) ?? 0;
                var currentStock = totalImported - totalExported;
                
                // Only include products below threshold
                if (currentStock >= lowStockThreshold)
                {
                    continue;
                }
                
                viewModel.Products.Add(new LowStockProductItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.Name,
                    CategoryName = product.Category?.CategoryName ?? "Uncategorized",
                    Price = product.ExportPrice,
                    CurrentStock = currentStock,
                    LowStockThreshold = lowStockThreshold
                });
            }
            
            // Sort by the most critical (lowest stock) first
            viewModel.Products = viewModel.Products.OrderBy(p => p.CurrentStock).ToList();
            
            return View(viewModel);
        }

        // GET: Reports/Stockout
        // Thay đổi: thêm startDate và endDate để lọc dữ liệu báo cáo Stockout theo khoảng thời gian.
        public async Task<IActionResult> Stockout(DateTime? startDate, DateTime? endDate)
        {
            // Mặc định hiển thị 30 ngày gần nhất nếu không truyền tham số
            // Chuẩn hóa start để tránh vấn đề time component
            var start = (startDate ?? DateTime.Now.AddDays(-30)).Date;
            var end = (endDate ?? DateTime.Now).Date.AddHours(23).AddMinutes(59).AddSeconds(59);

            var stockoutData = await GetStockoutDataAsync(start, end);

            // Thay đổi: denominator bao gồm cả stockout events
            var totalTransactionsWithFailures = stockoutData.TotalSalesTransactions + stockoutData.TotalStockoutEvents;

            var model = new StockoutReportViewModel
            {
                TotalStockoutEvents = stockoutData.TotalStockoutEvents,
                TotalSalesTransactions = stockoutData.TotalSalesTransactions,
                StockoutPercentage = totalTransactionsWithFailures == 0
                    ? 0
                    : Math.Round((decimal)stockoutData.TotalStockoutEvents / totalTransactionsWithFailures * 100, 2),
                ProductStockouts = stockoutData.ProductStockouts
                    .OrderByDescending(p => p.StockoutCount)
                    .ThenByDescending(p => p.LastStockoutDate)
                    .ToList(),
                HighestStockoutPercentageProduct = stockoutData.ProductStockouts
                    .OrderByDescending(p => p.StockoutPercentage)
                    .FirstOrDefault(),
                LowestStockoutPercentageProduct = stockoutData.ProductStockouts
                    .Where(p => p.StockoutPercentage > 0)
                    .OrderBy(p => p.StockoutPercentage)
                    .FirstOrDefault()
            };

            // Truyền thông tin ngày về View qua ViewData để điền form
            ViewData["StartDate"] = start.ToString("yyyy-MM-dd");
            ViewData["EndDate"] = end.Date.ToString("yyyy-MM-dd");

            return View(model);
        }

        // Giữ nguyên hàm cũ (không truyền ngày) để dùng ở chỗ khác nếu cần (Index)
        private async Task<StockoutCalculationResult> GetStockoutDataAsync()
        {
            var productInfo = await _context.Products
                .Include(p => p.Category)
                .Select(p => new
                {
                    p.ProductID,
                    p.Name,
                    CategoryName = p.Category != null ? p.Category.CategoryName : "Uncategorized",
                    p.StockQty
                })
                .ToDictionaryAsync(p => p.ProductID);

            var importEvents = await _context.ImportDetails
                .Select(id => new StockMovementEvent
                {
                    ProductID = id.ProductID,
                    QuantityChange = id.Quantity,
                    Date = id.ImportReceipt.Date,
                    IsImport = true,
                    // Use receipt id + detail id for deterministic ordering
                    ReceiptID = id.ReceiptID,
                    Sequence = id.DetailID

                })
                .ToListAsync().ConfigureAwait(false);

            var exportEvents = await _context.ExportDetails
                .Select(ed => new StockMovementEvent
                {
                    ProductID = ed.ProductID,
                    QuantityChange = -ed.Quantity,
                    Date = ed.ExportReceipt.Date,
                    IsImport = false,
                    // Use receipt id + detail id for deterministic ordering
                    ReceiptID = ed.ReceiptID,
                    Sequence = ed.DetailID

                })
                .ToListAsync().ConfigureAwait(false);

            var productSalesCounts = exportEvents
                .GroupBy(e => e.ProductID)
                .ToDictionary(g => g.Key, g => g.Count());

            var salesTransactions = await _context.ExportReceipts.CountAsync().ConfigureAwait(false);

            int stockoutEvents = 0;
            var productStockouts = new List<StockoutProductItem>();

            foreach (var productEvents in importEvents
                .Concat(exportEvents)
                .GroupBy(e => e.ProductID))
            {
                int currentStock = 0;
                int stockoutCount = 0;
                DateTime? lastStockout = null;

                
                foreach (var stockEvent in productEvents
                    .OrderBy(e => e.Date)
                    .ThenBy(e => e.ReceiptID)
                    .ThenBy(e => e.Sequence)
                    )
                {
                    int previousStock = currentStock;
                    currentStock += stockEvent.QuantityChange;

                    // Đếm stockout khi: export, trước đó có hàng (previousStock > 0), sau đó hết hàng (currentStock <= 0)
                    if (!stockEvent.IsImport && previousStock > 0 && currentStock <= 0)
                    {
                        stockoutCount++;
                        lastStockout = stockEvent.Date;
                    }
                }

                if (stockoutCount > 0)
                {
                    stockoutEvents += stockoutCount;
                    productSalesCounts.TryGetValue(productEvents.Key, out var productSalesCount);

                    var productDenominator = productSalesCount + stockoutCount;
                    var productStockoutPercentage = productDenominator == 0
                        ? 0
                        : Math.Round((decimal)stockoutCount / productDenominator * 100, 2);

                    if (productInfo.TryGetValue(productEvents.Key, out var info))
                    {
                        productStockouts.Add(new StockoutProductItem
                        {
                            ProductID = productEvents.Key,
                            ProductName = info.Name,
                            CategoryName = info.CategoryName,
                            StockoutCount = stockoutCount,
                            SalesCount = productSalesCount,
                            LastStockoutDate = lastStockout,
                            CurrentStock = info.StockQty,
                            StockoutPercentage = productStockoutPercentage
                        });
                    }
                    else
                    {
                        productStockouts.Add(new StockoutProductItem
                        {
                            ProductID = productEvents.Key,
                            ProductName = $"Sản phẩm #{productEvents.Key}",
                            CategoryName = "N/A",
                            StockoutCount = stockoutCount,
                            SalesCount = productSalesCount,
                            LastStockoutDate = lastStockout,
                            CurrentStock = currentStock,
                            StockoutPercentage = productStockoutPercentage
                        });
                    }
                }
            }

            return new StockoutCalculationResult
            {
                TotalStockoutEvents = stockoutEvents,
                TotalSalesTransactions = salesTransactions,
                ProductStockouts = productStockouts
            };
        }

        // MỚI: Tính toán Stockout trong khoảng ngày [startDate, endDate]
        // - Xác định tồn đầu kỳ bằng cách cộng tất cả sự kiện trước startDate
        // - Duyệt các sự kiện trong khoảng để đếm số lần stockout (khi export làm xuống <=0 từ >0)
        // - Tính tổng giao dịch bán (ExportReceipts) trong khoảng
        private async Task<StockoutCalculationResult> GetStockoutDataAsync(DateTime startDate, DateTime endDate)
        {
            // Lấy thông tin cơ bản sản phẩm
            var productInfo = await _context.Products
                .Include(p => p.Category)
                .Select(p => new
                {
                    p.ProductID,
                    p.Name,
                    CategoryName = p.Category != null ? p.Category.CategoryName : "Uncategorized",
                    p.StockQty
                })
                .ToDictionaryAsync(p => p.ProductID);

            // Sự kiện trước khoảng (dùng để tính tồn đầu kỳ)
            var priorImportEvents = await _context.ImportDetails
                .Where(id => id.ImportReceipt.Date < startDate)
                .Select(id => new StockMovementEvent
                {
                    ProductID = id.ProductID,
                    QuantityChange = id.Quantity,
                    Date = id.ImportReceipt.Date,
                    IsImport = true,
                    // Use receipt id + detail id for deterministic ordering
                    ReceiptID = id.ReceiptID,
                    Sequence = id.DetailID

                })
                .ToListAsync().ConfigureAwait(false);

            var priorExportEvents = await _context.ExportDetails
                .Where(ed => ed.ExportReceipt.Date < startDate)
                .Select(ed => new StockMovementEvent
                {
                    ProductID = ed.ProductID,
                    QuantityChange = -ed.Quantity,
                    Date = ed.ExportReceipt.Date,
                    IsImport = false,
                    // Use receipt id + detail id for deterministic ordering
                    ReceiptID = ed.ReceiptID,
                    Sequence = ed.DetailID

                })
                .ToListAsync().ConfigureAwait(false);

            // Sự kiện trong khoảng (dùng để đếm stockout và sales)
            var inRangeImportEvents = await _context.ImportDetails
                .Where(id => id.ImportReceipt.Date >= startDate && id.ImportReceipt.Date <= endDate)
                .Select(id => new StockMovementEvent
                {
                    ProductID = id.ProductID,
                    QuantityChange = id.Quantity,
                    Date = id.ImportReceipt.Date,
                    IsImport = true,
                    // Use receipt id + detail id for deterministic ordering
                    ReceiptID = id.ReceiptID,
                    Sequence = id.DetailID

                })
                .ToListAsync().ConfigureAwait(false);

            var inRangeExportEvents = await _context.ExportDetails
                .Where(ed => ed.ExportReceipt.Date >= startDate && ed.ExportReceipt.Date <= endDate)
                .Select(ed => new StockMovementEvent
                {
                    ProductID = ed.ProductID,
                    QuantityChange = -ed.Quantity,
                    Date = ed.ExportReceipt.Date,
                    IsImport = false,
                    // Use receipt id + detail id for deterministic ordering
                    ReceiptID = ed.ReceiptID,
                    Sequence = ed.DetailID

                })
                .ToListAsync().ConfigureAwait(false);

            // Số lần bán (chi tiết export) theo sản phẩm trong khoảng
            var productSalesCounts = inRangeExportEvents
                .GroupBy(e => e.ProductID)
                .ToDictionary(g => g.Key, g => g.Count());

            // Tổng giao dịch bán (theo export receipts) trong khoảng
            var salesTransactions = await _context.ExportReceipts
                .Where(r => r.Date >= startDate && r.Date <= endDate)
                .CountAsync().ConfigureAwait(false);

            int stockoutEvents = 0;
            var productStockouts = new List<StockoutProductItem>();

            // Tập hợp các product ids có sự kiện trong khoảng hoặc trước đó
            var productIds = inRangeImportEvents.Select(e => e.ProductID)
                .Concat(inRangeExportEvents.Select(e => e.ProductID))
                .Concat(priorImportEvents.Select(e => e.ProductID))
                .Concat(priorExportEvents.Select(e => e.ProductID))
                .Distinct();

            foreach (var pid in productIds)
            {
                // Tính tồn đầu kỳ từ các sự kiện trước startDate
                int currentStock = priorImportEvents
                    .Concat(priorExportEvents)
                    .Where(e => e.ProductID == pid)
                    .Sum(e => e.QuantityChange);

                int stockoutCount = 0;
                DateTime? lastStockout = null;

                // Lấy các sự kiện trong khoảng cho sản phẩm và duyệt theo thứ tự thời gian
                var eventsInRange = inRangeImportEvents
                    .Concat(inRangeExportEvents)
                    .Where(e => e.ProductID == pid)
                    .OrderBy(e => e.Date)
                    .ThenBy(e => e.ReceiptID)
                    .ThenBy(e => e.Sequence);

                var eventsList = eventsInRange.ToList();

                // Debug: log sequence of events for this product
                _logger.LogDebug("Product {ProductID} - initial stock before range: {Stock}, events count in range: {Count}", pid, currentStock, eventsList.Count);
                for (int i = 0; i < eventsList.Count; i++)
                {
                    var ev = eventsList[i];
                    _logger.LogDebug("  Event #{Index}: Date={Date}, IsImport={IsImport}, QtyChange={Qty}, Seq={Seq}", i + 1, ev.Date, ev.IsImport, ev.QuantityChange, ev.Sequence);
                }

                // Đếm stockout: mỗi lần chuyển từ "có hàng" (previousStock > 0) sang "hết hàng" (currentStock <= 0) do export
                foreach (var stockEvent in eventsList)
                {
                    int previousStock = currentStock;
                    currentStock += stockEvent.QuantityChange;

                    if (!stockEvent.IsImport && previousStock > 0 && currentStock <= 0)
                    {
                        stockoutCount++;
                        lastStockout = stockEvent.Date;
                        _logger.LogDebug("  -> Stockout detected for Product {ProductID} at {Date} (prev={Prev}, after={After})", pid, stockEvent.Date, previousStock, currentStock);
                    }
                }

                if (stockoutCount > 0)
                {
                    stockoutEvents += stockoutCount;
                    productSalesCounts.TryGetValue(pid, out var productSalesCount);

                    // Phần trăm = stockoutCount / (sales + stockout)
                    var productDenominator = productSalesCount + stockoutCount;
                    var productStockoutPercentage = productDenominator == 0
                        ? 0
                        : Math.Round((decimal)stockoutCount / productDenominator * 100, 2);

                    if (productInfo.TryGetValue(pid, out var info))
                    {
                        productStockouts.Add(new StockoutProductItem
                        {
                            ProductID = pid,
                            ProductName = info.Name,
                            CategoryName = info.CategoryName,
                            StockoutCount = stockoutCount,
                            SalesCount = productSalesCount,
                            LastStockoutDate = lastStockout,
                            CurrentStock = info.StockQty,
                            StockoutPercentage = productStockoutPercentage
                        });
                    }
                    else
                    {
                        productStockouts.Add(new StockoutProductItem
                        {
                            ProductID = pid,
                            ProductName = $"Sản phẩm #{pid}",
                            CategoryName = "N/A",
                            StockoutCount = stockoutCount,
                            SalesCount = productSalesCount,
                            LastStockoutDate = lastStockout,
                            CurrentStock = currentStock,
                            StockoutPercentage = productStockoutPercentage
                        });
                    }
                }
            }

            return new StockoutCalculationResult
            {
                TotalStockoutEvents = stockoutEvents,
                TotalSalesTransactions = salesTransactions,
                ProductStockouts = productStockouts
            };
        }

        private sealed class StockMovementEvent
        {
            public int ProductID { get; set; }
            public DateTime Date { get; set; }
            public int QuantityChange { get; set; }
            public bool IsImport { get; set; }
            public int ReceiptID { get; set; }
            public int Sequence { get; set; }
        }

        private sealed class StockoutCalculationResult
        {
            public int TotalStockoutEvents { get; set; }
            public int TotalSalesTransactions { get; set; }
            public List<StockoutProductItem> ProductStockouts { get; set; } = new();
        }
    }
}       