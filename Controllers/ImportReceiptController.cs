using DoAnCoSo.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;

namespace DoAnCoSo.Controllers
{
    public class ImportReceiptController : Controller
    {
        private readonly AppDbContext _context;

        public ImportReceiptController(AppDbContext context)
        {
            _context = context;
        }

        // GET: ImportReceipt
        public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? supplierId)
        {
            ViewData["FromDate"] = fromDate;
            ViewData["ToDate"] = toDate;
            ViewData["SupplierId"] = supplierId;
            ViewData["Suppliers"] = new SelectList(_context.Suppliers, "SupplierID", "Name");

            var query = _context.ImportReceipts
                .Include(i => i.Supplier)
                .Include(i => i.ImportDetails) // Thêm dòng này để nạp chi tiết phiếu nhập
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

            if (supplierId.HasValue)
            {
                query = query.Where(r => r.SupplierID == supplierId.Value);
            }

            // Order by date descending
            query = query.OrderByDescending(r => r.Date);

            return View(await query.ToListAsync());
        }

        // GET: ImportReceipt/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var importReceipt = await _context.ImportReceipts
                .Include(i => i.Supplier)
                .Include(i => i.ImportDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(m => m.ReceiptID == id);

            if (importReceipt == null)
            {
                return NotFound();
            }

            return View(importReceipt);
        }

        // GET: ImportReceipt/Create - Tạo phiếu nhập với sản phẩm từ QR code (tùy chọn)
        public async Task<IActionResult> Create(int? productId)
        {
            ViewData["SupplierID"] = new SelectList(_context.Suppliers, "SupplierID", "Name");
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");

            var importReceipt = new ImportReceipt
            {
                Date = DateTime.Now,
                ImportDetails = new List<ImportDetail>()
            };

            // Nếu có productId từ QR code, tự động thêm sản phẩm đó vào phiếu nhập
            if (productId.HasValue)
            {
                var product = await _context.Products.FindAsync(productId.Value);
                if (product != null)
                {
                    importReceipt.ImportDetails.Add(new ImportDetail
                    {
                        ProductID = productId.Value,
                        Quantity = 1, // Số lượng mặc định
                        Price = product.ImportPrice > 0 ? product.ImportPrice : 0m // Giá nhập cuối cùng hoặc 0
                    });
                    
                    // Thông báo cho view biết sản phẩm được chọn từ QR
                    ViewData["SelectedProductFromQR"] = product;
                    ViewData["Message"] = $"Đã tự động thêm sản phẩm '{product.Name}' từ mã QR!";
                }
                else
                {
                    ViewData["Error"] = $"Không tìm thấy sản phẩm với ID: {productId}";
                    importReceipt.ImportDetails.Add(new ImportDetail());
                }
            }
            else
            {
                importReceipt.ImportDetails.Add(new ImportDetail());
            }

            return View(importReceipt);
        }

        // POST: ImportReceipt/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ImportReceipt importReceipt, int[] productId, int[] quantity, decimal[] price)
        {
            if (ModelState.IsValid)
            {
                // Create import details from the form data
                importReceipt.ImportDetails = new List<ImportDetail>();
                for (int i = 0; i < productId.Length; i++)
                {
                    if (productId[i] != 0 && quantity[i] > 0 && price[i] > 0)
                    {
                        importReceipt.ImportDetails.Add(new ImportDetail
                        {
                            ProductID = productId[i],
                            Quantity = quantity[i],
                            Price = price[i]
                        });

                        // Cập nhật giá nhập mới nhất cho sản phẩm
                        var product = await _context.Products.FindAsync(productId[i]);
                        if (product != null)
                        {
                            product.ImportPrice = price[i]; // Đảm bảo Product có trường ImportPrice
                            _context.Products.Update(product);
                        }
                    }
                }

                if (importReceipt.ImportDetails.Count == 0)
                {
                    ModelState.AddModelError("", "At least one product must be added to the import receipt");
                    ViewData["SupplierID"] = new SelectList(_context.Suppliers, "SupplierID", "Name", importReceipt.SupplierID);
                    ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
                    return View(importReceipt);
                }

                // Add receipt to database
                _context.Add(importReceipt);
                await _context.SaveChangesAsync();

                // Update product stock quantities
                foreach (var detail in importReceipt.ImportDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductID);
                    if (product != null)
                    {
                        product.StockQty += detail.Quantity;
                        _context.Update(product);
                    }
                }
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["SupplierID"] = new SelectList(_context.Suppliers, "SupplierID", "Name", importReceipt.SupplierID);
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            return View(importReceipt);
        }

        // GET: ImportReceipt/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var importReceipt = await _context.ImportReceipts
                .Include(i => i.ImportDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(i => i.ReceiptID == id);

            if (importReceipt == null)
            {
                return NotFound();
            }

            ViewData["SupplierID"] = new SelectList(_context.Suppliers, "SupplierID", "Name", importReceipt.SupplierID);
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            return View(importReceipt);
        }

        // POST: ImportReceipt/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ImportReceipt importReceipt, int[] productId, int[] quantity, decimal[] price)
        {
            if (id != importReceipt.ReceiptID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get the original receipt with details
                    var originalReceipt = await _context.ImportReceipts
                        .Include(i => i.ImportDetails)
                        .FirstOrDefaultAsync(i => i.ReceiptID == id);

                    if (originalReceipt == null)
                    {
                        return NotFound();
                    }

                    // Revert the stock quantities
                    foreach (var detail in originalReceipt.ImportDetails)
                    {
                        var product = await _context.Products.FindAsync(detail.ProductID);
                        if (product != null)
                        {
                            product.StockQty -= detail.Quantity;
                        }
                    }

                    // Remove all existing details
                    _context.ImportDetails.RemoveRange(originalReceipt.ImportDetails);

                    // Update receipt properties
                    originalReceipt.Date = importReceipt.Date;
                    originalReceipt.SupplierID = importReceipt.SupplierID;

                    // Create new details from form data
                    for (int i = 0; i < productId.Length; i++)
                    {
                        if (productId[i] != 0 && quantity[i] > 0 && price[i] > 0)
                        {
                            var newDetail = new ImportDetail
                            {
                                ReceiptID = id,
                                ProductID = productId[i],
                                Quantity = quantity[i],
                                Price = price[i]
                            };
                            _context.ImportDetails.Add(newDetail);

                            // Update stock quantity and import price
                            var product = await _context.Products.FindAsync(productId[i]);
                            if (product != null)
                            {
                                product.StockQty += quantity[i];
                                product.ImportPrice = price[i]; // Cập nhật giá nhập mới nhất
                                _context.Products.Update(product);
                            }
                        }
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ImportReceiptExists(importReceipt.ReceiptID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            ViewData["SupplierID"] = new SelectList(_context.Suppliers, "SupplierID", "Name", importReceipt.SupplierID);
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            return View(importReceipt);
        }

        // GET: ImportReceipt/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var importReceipt = await _context.ImportReceipts
                .Include(i => i.Supplier)
                .Include(i => i.ImportDetails)
                .ThenInclude(d => d.Product)
                .FirstOrDefaultAsync(m => m.ReceiptID == id);

            if (importReceipt == null)
            {
                return NotFound();
            }

            return View(importReceipt);
        }

        // POST: ImportReceipt/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var importReceipt = await _context.ImportReceipts
                .Include(i => i.ImportDetails)
                .FirstOrDefaultAsync(i => i.ReceiptID == id);

            if (importReceipt != null)
            {
                // Revert the stock quantities
                foreach (var detail in importReceipt.ImportDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductID);
                    if (product != null)
                    {
                        product.StockQty -= detail.Quantity;
                        _context.Update(product);
                    }
                }

                // Remove all details and the receipt
                _context.ImportDetails.RemoveRange(importReceipt.ImportDetails);
                _context.ImportReceipts.Remove(importReceipt);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult AddProductRow()
        {
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            return PartialView("_ImportDetailRow", new ImportDetail());
        }

        [HttpPost]
        public async Task<IActionResult> CreateFromQR(string productCode, int supplierId, int quantity, decimal price)
        {
            try
            {
                // Kiểm tra sản phẩm tồn tại theo ProductID
                if (!int.TryParse(productCode, out int productId))
                {
                    return Json(new { success = false, message = "Mã sản phẩm không hợp lệ - phải là số!" });
                }

                var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductID == productId);
                if (product == null)
                {
                    return Json(new { success = false, message = $"Không tìm thấy sản phẩm với mã '{productCode}'!" });
                }

                // Kiểm tra nhà cung cấp tồn tại
                var supplier = await _context.Suppliers.FindAsync(supplierId);
                if (supplier == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy nhà cung cấp!" });
                }

                // Tạo phiếu nhập kho
                var importReceipt = new ImportReceipt
                {
                    Date = DateTime.Now,
                    SupplierID = supplierId,
                    ImportDetails = new List<ImportDetail>
                    {
                        new ImportDetail
                        {
                            ProductID = product.ProductID, // Sử dụng ProductID từ sản phẩm tìm được
                            Quantity = quantity,
                            Price = price
                        }
                    }
                };

                // Thêm vào database
                _context.Add(importReceipt);
                await _context.SaveChangesAsync();

                // Cập nhật số lượng tồn kho
                product.StockQty += quantity;
                product.ImportPrice = price; // Cập nhật giá nhập mới nhất
                _context.Update(product);
                await _context.SaveChangesAsync();

                return Json(new 
                { 
                    success = true, 
                    message = $"Đã nhập kho thành công {quantity} {product.Name}!",
                    receiptId = importReceipt.ReceiptID,
                    newStockQty = product.StockQty
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportFromExcel(IFormFile excelFile, int supplierId, DateTime date)
        {
            if (excelFile == null || excelFile.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn file Excel (.xlsx) trước khi tải lên.";
                return RedirectToAction(nameof(Index));
            }

            var supplier = await _context.Suppliers.FindAsync(supplierId);
            if (supplier == null)
            {
                TempData["Error"] = "Nhà cung cấp không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var importDetails = new List<ImportDetail>();
            var errorMessages = new List<string>();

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

                    if (string.IsNullOrWhiteSpace(productIdRaw))
                    {
                        continue; // Bỏ qua dòng trống
                    }

                    if (!int.TryParse(productIdRaw, out int productId))
                    {
                        errorMessages.Add($"Dòng {row}: ProductID không hợp lệ.");
                        continue;
                    }

                    if (quantityValue <= 0)
                    {
                        errorMessages.Add($"Dòng {row}: Quantity phải > 0.");
                        continue;
                    }

                    if (priceValue <= 0)
                    {
                        errorMessages.Add($"Dòng {row}: Price phải > 0.");
                        continue;
                    }

                    var product = await _context.Products.FindAsync(productId);
                    if (product == null)
                    {
                        errorMessages.Add($"Dòng {row}: Không tìm thấy sản phẩm với ProductID = {productId}.");
                        continue;
                    }

                    importDetails.Add(new ImportDetail
                    {
                        ProductID = productId,
                        Quantity = quantityValue,
                        Price = priceValue
                    });
                }

                if (!importDetails.Any())
                {
                    TempData["Error"] = "Không có dòng hợp lệ để nhập kho. " +
                        (errorMessages.Any() ? $"Chi tiết: {string.Join(" | ", errorMessages.Take(5))}" : string.Empty);
                    return RedirectToAction(nameof(Index));
                }

                var importReceipt = new ImportReceipt
                {
                    Date = date,
                    SupplierID = supplierId,
                    ImportDetails = importDetails
                };

                _context.ImportReceipts.Add(importReceipt);
                await _context.SaveChangesAsync();

                foreach (var detail in importDetails)
                {
                    var product = await _context.Products.FindAsync(detail.ProductID);
                    if (product != null)
                    {
                        product.StockQty += detail.Quantity;
                        product.ImportPrice = detail.Price;
                        _context.Products.Update(product);
                    }
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = $"Đã nhập {importDetails.Count} dòng, tổng {importDetails.Sum(d => d.Quantity)} sản phẩm." +
                    (errorMessages.Any() ? $" Bỏ qua {errorMessages.Count} dòng lỗi." : string.Empty);

                if (errorMessages.Any())
                {
                    TempData["ImportErrors"] = string.Join(" | ", errorMessages.Take(10));
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Lỗi đọc file Excel: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult DownloadImportTemplate()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("NhapKho");

            worksheet.Cell(1, 1).Value = "ProductID";
            worksheet.Cell(1, 2).Value = "Quantity";
            worksheet.Cell(1, 3).Value = "Price";

            worksheet.Cell(2, 1).Value = 1;
            worksheet.Cell(2, 2).Value = 10;
            worksheet.Cell(2, 3).Value = 15000;

            worksheet.Cell(3, 1).Value = 2;
            worksheet.Cell(3, 2).Value = 5;
            worksheet.Cell(3, 3).Value = 32000;

            var headerRange = worksheet.Range("A1:C1");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            return File(content,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "MauNhapKho.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> GetSuppliers()
        {
            try
            {
                var suppliers = await _context.Suppliers
                    .Select(s => new { id = s.SupplierID, name = s.Name })
                    .ToListAsync();
                
                return Json(new { success = true, suppliers = suppliers });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
        }

        private bool ImportReceiptExists(int id)
        {
            return _context.ImportReceipts.Any(e => e.ReceiptID == id);
        }
    }
} 