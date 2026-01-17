using ClosedXML.Excel;
using DoAnCoSo.Models;
using DoAnCoSo.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DoAnCoSo.Controllers
{
    public class ExportReceiptController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;

        public ExportReceiptController(AppDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // GET: ExportReceipt
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? customerId)
        {
            ViewData["FromDate"] = fromDate;
            ViewData["ToDate"] = toDate;
            ViewData["CustomerId"] = customerId;
            ViewData["Customers"] = new SelectList(_context.Customers, "CustomerID", "Name");

            var query = _context.ExportReceipts
                .Include(e => e.Customer)
                .Include(e => e.ExportDetails) // Thêm dòng này để nạp chi tiết phiếu xuất
                .AsQueryable();

            // Apply filters
            if (fromDate.HasValue)
            {
                query = query.Where(r => r.Date >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(r => r.Date <= toDate.Value.AddDays(1).AddSeconds(-1));
            }

            if (customerId.HasValue)
            {
                query = query.Where(r => r.CustomerID == customerId.Value);
            }

            // Order by date descending
            query = query.OrderByDescending(r => r.Date);

            return View(await query.ToListAsync());
        }

        // GET: ExportReceipt/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exportReceipt = await _context.ExportReceipts
                .Include(e => e.Customer)
                .Include(e => e.ExportDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(m => m.ReceiptID == id);

            if (exportReceipt == null)
            {
                return NotFound();
            }

            return View(exportReceipt);
        }

        // GET: ExportReceipt/Create
        public IActionResult Create()
        {
            ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name");
            ViewData["Products"] = new SelectList(_context.Products.Where(p => p.StockQty > 0), "ProductID", "Name");

            var exportReceipt = new ExportReceipt
            {
                Date = DateTime.Now,
                ExportDetails = new List<ExportDetail> { new ExportDetail() }
            };

            return View(exportReceipt);
        }

        // POST: ExportReceipt/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ExportReceipt exportReceipt, int[] productId, int[] quantity, decimal[] price)
        {
            if (ModelState.IsValid)
            {
                // 1. Tạo chi tiết phiếu xuất từ dữ liệu form
                exportReceipt.ExportDetails = new List<ExportDetail>();

                // --- SỬA 1: Khởi tạo biến tổng tiền ngay từ đầu ---
                decimal totalCalculatedValue = 0;

                for (int i = 0; i < productId.Length; i++)
                {
                    if (productId[i] != 0 && quantity[i] > 0 && price[i] > 0)
                    {
                        // Kiểm tra tồn kho
                        var product = await _context.Products.FindAsync(productId[i]);
                        if (product != null && product.StockQty >= quantity[i])
                        {
                            exportReceipt.ExportDetails.Add(new ExportDetail
                            {
                                ProductID = productId[i],
                                Quantity = quantity[i],
                                Price = price[i]
                            });

                            // --- SỬA 2: Cộng dồn tiền ngay khi thêm sản phẩm thành công ---
                            // Chỉ cộng khi hàng đủ điều kiện xuất (đủ tồn kho)
                            totalCalculatedValue += (quantity[i] * price[i]);
                        }
                        else
                        {
                            ModelState.AddModelError("", $"Không đủ tồn kho cho sản phẩm: {product?.Name}. Hiện có: {product?.StockQty}");
                            ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name", exportReceipt.CustomerID);
                            ViewData["Products"] = new SelectList(_context.Products.Where(p => p.StockQty > 0), "ProductID", "Name");
                            return View(exportReceipt);
                        }
                    }
                }

                if (exportReceipt.ExportDetails.Count == 0)
                {
                    ModelState.AddModelError("", "Phải chọn ít nhất một sản phẩm để xuất kho.");
                    ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name", exportReceipt.CustomerID);
                    ViewData["Products"] = new SelectList(_context.Products.Where(p => p.StockQty > 0), "ProductID", "Name");
                    return View(exportReceipt);
                }

                // 2. Lưu phiếu xuất vào Database
                _context.Add(exportReceipt);
                await _context.SaveChangesAsync();

                // 3. Trừ tồn kho
                foreach (var detail in exportReceipt.ExportDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductID);
                    if (product != null)
                    {
                        product.StockQty -= detail.Quantity;
                        _context.Update(product);
                    }
                }
                await _context.SaveChangesAsync();

                // --- BẮT ĐẦU: CODE THÔNG BÁO CHỦ ĐỘNG ---
                try
                {
                    // --- SỬA 3: Dùng biến totalCalculatedValue đã tính ở trên thay vì query lại list ---
                    decimal threshold = 50000000; // Ngưỡng cảnh báo: 50 triệu

                    if (totalCalculatedValue > threshold)
                    {
                        // Lấy thông tin khách hàng để email chi tiết hơn
                        var customer = await _context.Customers.FindAsync(exportReceipt.CustomerID);
                        string customerName = customer?.Name ?? "Khách vãng lai";

                        string subject = $"[TIN MỚI] Đơn xuất kho lớn: {totalCalculatedValue:N0} VNĐ";
                        string message = $@"
                    <h3>Thông báo xuất kho giá trị cao</h3>
                    <p>Một phiếu xuất kho mới vừa được tạo thành công.</p>
                    <ul>
                        <li><b>Mã phiếu:</b> #{exportReceipt.ReceiptID}</li>
                        <li><b>Khách hàng:</b> {customerName}</li>
                        <li><b>Thời gian:</b> {DateTime.Now:dd/MM/yyyy HH:mm}</li>
                        <li><b>Tổng giá trị:</b> <span style='color:red; font-weight:bold'>{totalCalculatedValue:N0} VNĐ</span></li>
                    </ul>
                    <p>Vui lòng kiểm tra hệ thống để biết thêm chi tiết.</p>";

                        // Gọi Service gửi mail (Chạy bất đồng bộ)
                        _ = _emailService.SendEmailAsync(subject, message);
                    }
                }
                catch (Exception)
                {
                    // Bắt lỗi thầm lặng để không ảnh hưởng luồng chính
                }
                // --- KẾT THÚC: CODE THÔNG BÁO CHỦ ĐỘNG ---

                return RedirectToAction(nameof(Index));
            }

            ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name", exportReceipt.CustomerID);
            ViewData["Products"] = new SelectList(_context.Products.Where(p => p.StockQty > 0), "ProductID", "Name");
            return View(exportReceipt);
        }

        // GET: ExportReceipt/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exportReceipt = await _context.ExportReceipts
                .Include(e => e.ExportDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(e => e.ReceiptID == id);

            if (exportReceipt == null)
            {
                return NotFound();
            }

            ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name", exportReceipt.CustomerID);
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            return View(exportReceipt);
        }

        // POST: ExportReceipt/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ExportReceipt exportReceipt, int[] productId, int[] quantity, decimal[] price)
        {
            if (id != exportReceipt.ReceiptID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get the original receipt with details
                    var originalReceipt = await _context.ExportReceipts
                        .Include(e => e.ExportDetails)
                        .FirstOrDefaultAsync(e => e.ReceiptID == id);

                    if (originalReceipt == null)
                    {
                        return NotFound();
                    }

                    // Restore the stock quantities (add back to inventory)
                    foreach (var detail in originalReceipt.ExportDetails)
                    {
                        var product = await _context.Products.FindAsync(detail.ProductID);
                        if (product != null)
                        {
                            product.StockQty += detail.Quantity;
                        }
                    }

                    // Remove all existing details
                    _context.ExportDetails.RemoveRange(originalReceipt.ExportDetails);

                    // Update receipt properties
                    originalReceipt.Date = exportReceipt.Date;
                    originalReceipt.CustomerID = exportReceipt.CustomerID;

                    // Create new details from form data and check stock availability
                    for (int i = 0; i < productId.Length; i++)
                    {
                        if (productId[i] != 0 && quantity[i] > 0 && price[i] > 0)
                        {
                            var product = await _context.Products.FindAsync(productId[i]);
                            if (product != null && product.StockQty >= quantity[i])
                            {
                                var newDetail = new ExportDetail
                                {
                                    ReceiptID = id,
                                    ProductID = productId[i],
                                    Quantity = quantity[i],
                                    Price = price[i]
                                };
                                _context.ExportDetails.Add(newDetail);

                                // Update stock quantity
                                product.StockQty -= quantity[i];
                            }
                            else
                            {
                                // Rollback all stock changes
                                foreach (var detail in originalReceipt.ExportDetails)
                                {
                                    var origProduct = await _context.Products.FindAsync(detail.ProductID);
                                    if (origProduct != null)
                                    {
                                        origProduct.StockQty -= detail.Quantity; // Revert the restore
                                    }
                                }

                                ModelState.AddModelError("", $"Insufficient stock for product: {product?.Name}. Available: {product?.StockQty}");
                                ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name", exportReceipt.CustomerID);
                                ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
                                return View(exportReceipt);
                            }
                        }
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ExportReceiptExists(exportReceipt.ReceiptID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            ViewData["CustomerID"] = new SelectList(_context.Customers, "CustomerID", "Name", exportReceipt.CustomerID);
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            return View(exportReceipt);
        }

        // GET: ExportReceipt/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var exportReceipt = await _context.ExportReceipts
                .Include(e => e.Customer)
                .Include(e => e.ExportDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(m => m.ReceiptID == id);

            if (exportReceipt == null)
            {
                return NotFound();
            }

            return View(exportReceipt);
        }

        // POST: ExportReceipt/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var exportReceipt = await _context.ExportReceipts
                .Include(e => e.ExportDetails)
                .FirstOrDefaultAsync(e => e.ReceiptID == id);

            if (exportReceipt != null)
            {
                // Restore the stock quantities
                foreach (var detail in exportReceipt.ExportDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductID);
                    if (product != null)
                    {
                        product.StockQty += detail.Quantity;
                        _context.Update(product);
                    }
                }

                // Remove all details and the receipt
                _context.ExportDetails.RemoveRange(exportReceipt.ExportDetails);
                _context.ExportReceipts.Remove(exportReceipt);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult AddProductRow()
        {
            ViewData["Products"] = new SelectList(_context.Products.Where(p => p.StockQty > 0), "ProductID", "Name");
            return PartialView("_ExportDetailRow", new ExportDetail());
        }

        [HttpGet]
        public async Task<IActionResult> GetProductInfo(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            return Json(new
            {
                unit = product.Unit,
                price = product.ExportPrice,
                stock = product.StockQty
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportFromExcel(IFormFile excelFile, int customerId, DateTime date)
        {
            if (excelFile == null || excelFile.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn file Excel (.xlsx) trước khi tải lên.";
                return RedirectToAction(nameof(Index));
            }

            var customer = await _context.Customers.FindAsync(customerId);
            if (customer == null)
            {
                TempData["Error"] = "Khách hàng không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var exportDetails = new List<ExportDetail>();
            var errorMessages = new List<string>();

            // --- KHỞI TẠO BIẾN TỔNG TIỀN ---
            decimal totalImportedValue = 0;

            try
            {
                using var stream = new MemoryStream();
                await excelFile.CopyToAsync(stream);
                stream.Position = 0;

                using var workbook = new XLWorkbook(stream);
                var worksheet = workbook.Worksheets.FirstOrDefault();

                if (worksheet == null)
                {
                    TempData["Error"] = "File Excel không chứa sheet dữ liệu.";
                    return RedirectToAction(nameof(Index));
                }

                var headers = worksheet.Row(1).Cells().ToDictionary(
                    c => c.GetString().Trim(),
                    c => c.Address.ColumnNumber,
                    StringComparer.OrdinalIgnoreCase);

                if (!headers.ContainsKey("ProductID") || !headers.ContainsKey("Quantity") || !headers.ContainsKey("Price"))
                {
                    TempData["Error"] = "Thiếu tiêu đề cột bắt buộc: ProductID, Quantity, Price.";
                    return RedirectToAction(nameof(Index));
                }

                var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
                for (int row = 2; row <= lastRow; row++)
                {
                    var productIdRaw = worksheet.Cell(row, headers["ProductID"]).GetValue<string>()?.Trim();
                    var quantityValue = worksheet.Cell(row, headers["Quantity"]).GetValue<int>();
                    var priceValue = worksheet.Cell(row, headers["Price"]).GetValue<decimal>();

                    if (string.IsNullOrWhiteSpace(productIdRaw)) continue;

                    if (!int.TryParse(productIdRaw, out int productId))
                    {
                        errorMessages.Add($"Dòng {row}: ProductID không hợp lệ.");
                        continue;
                    }

                    if (quantityValue <= 0 || priceValue <= 0)
                    {
                        errorMessages.Add($"Dòng {row}: Số lượng và giá phải > 0.");
                        continue;
                    }

                    var product = await _context.Products.FindAsync(productId);
                    if (product == null)
                    {
                        errorMessages.Add($"Dòng {row}: Không tìm thấy sản phẩm ID = {productId}.");
                        continue;
                    }

                    if (product.StockQty < quantityValue)
                    {
                        errorMessages.Add($"Dòng {row}: Sản phẩm '{product.Name}' không đủ tồn kho (Còn: {product.StockQty}).");
                        continue;
                    }

                    exportDetails.Add(new ExportDetail
                    {
                        ProductID = productId,
                        Quantity = quantityValue,
                        Price = priceValue
                    });

                    // --- CỘNG DỒN TỔNG TIỀN ---
                    totalImportedValue += (quantityValue * priceValue);
                }

                if (!exportDetails.Any())
                {
                    TempData["Error"] = "Không có dòng hợp lệ để xuất kho.";
                    return RedirectToAction(nameof(Index));
                }

                var exportReceipt = new ExportReceipt
                {
                    Date = date,
                    CustomerID = customerId,
                    ExportDetails = exportDetails
                };

                _context.ExportReceipts.Add(exportReceipt);
                await _context.SaveChangesAsync();

                foreach (var detail in exportDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductID);
                    if (product != null)
                    {
                        product.StockQty -= detail.Quantity;
                        _context.Products.Update(product);
                    }
                }

                await _context.SaveChangesAsync();

                // --- BẮT ĐẦU: CODE THÔNG BÁO EMAIL CHO EXCEL ---
                try
                {
                    decimal threshold = 50000000; // Ngưỡng 50 triệu
                    if (totalImportedValue > threshold)
                    {
                        string customerName = customer.Name; // Đã lấy ở đầu hàm
                        string subject = $"[EXCEL] Đơn xuất kho lớn: {totalImportedValue:N0} VNĐ";
                        string message = $@"
                    <h3>Thông báo xuất kho (từ Excel) giá trị cao</h3>
                    <p>Một phiếu xuất kho vừa được nhập từ file Excel.</p>
                    <ul>
                        <li><b>Mã phiếu:</b> #{exportReceipt.ReceiptID}</li>
                        <li><b>Khách hàng:</b> {customerName}</li>
                        <li><b>Thời gian:</b> {DateTime.Now:dd/MM/yyyy HH:mm}</li>
                        <li><b>Tổng giá trị:</b> <span style='color:red; font-weight:bold'>{totalImportedValue:N0} VNĐ</span></li>
                        <li><b>Số lượng mặt hàng:</b> {exportDetails.Count}</li>
                    </ul>
                    <p>Vui lòng kiểm tra hệ thống.</p>";

                        _ = _emailService.SendEmailAsync(subject, message);
                    }
                }
                catch { /* Bỏ qua lỗi gửi mail */ }
                // --- KẾT THÚC CODE THÔNG BÁO ---

                TempData["Success"] = $"Đã xuất {exportDetails.Count} dòng thành công.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi xử lý: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult DownloadExportTemplate()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("XuatKho");

            worksheet.Cell(1, 1).Value = "ProductID";
            worksheet.Cell(1, 2).Value = "Quantity";
            worksheet.Cell(1, 3).Value = "Price";

            worksheet.Cell(2, 1).Value = 1;
            worksheet.Cell(2, 2).Value = 5;
            worksheet.Cell(2, 3).Value = 20000;

            worksheet.Cell(3, 1).Value = 2;
            worksheet.Cell(3, 2).Value = 3;
            worksheet.Cell(3, 3).Value = 35000;

            var headerRange = worksheet.Range("A1:C1");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            return File(content,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "MauXuatKho.xlsx");
        }

        private bool ExportReceiptExists(int id)
        {
            return _context.ExportReceipts.Any(e => e.ReceiptID == id);
        }
    }
} 