using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading.Tasks;
using DoAnCoSo.Models;
using System;
using System.Collections.Generic;

namespace DoAnCoSo.Controllers
{
    [Authorize]
    public class ImportRequestController : Controller
    {
        private readonly AppDbContext _context;
        public ImportRequestController(AppDbContext context) => _context = context;

        // Danh sách yêu cầu nhập hàng (chỉ admin xem)
        [Authorize(Roles = "Admin")]
        public IActionResult Index()
        {
            var requests = _context.ImportRequests
                .Include(r => r.Product)
                .Include(r => r.Customer)
                .ToList();
            return View(requests);
        }

        // Duyệt yêu cầu nhập hàng
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id)
        {
            var request = await _context.ImportRequests
                .Include(r => r.Product)
                .Include(r => r.Customer)
                .FirstOrDefaultAsync(r => r.ImportRequestID == id);

            if (request != null && request.Status == "Pending")
            {
                request.Status = "Approved";

                // Tạo phiếu xuất kho mới
                var exportReceipt = new ExportReceipt
                {
                    Date = DateTime.Now,
                    CustomerID = request.CustomerID,
                    ExportDetails = new List<ExportDetail>
                    {
                        new ExportDetail
                        {
                            ProductID = request.ProductID,
                            Quantity = request.Quantity,
                            Price = request.Product.ExportPrice
                        }
                    }
                };
                _context.ExportReceipts.Add(exportReceipt);

                // Trừ tồn kho
                var product = await _context.Products.FindAsync(request.ProductID);
                if (product != null)
                {
                    product.StockQty -= request.Quantity;
                }

                await _context.SaveChangesAsync();
                TempData["Message"] = "Đã duyệt yêu cầu và tạo phiếu xuất hàng.";
            }
            else
            {
                TempData["Error"] = "Không tìm thấy yêu cầu hoặc yêu cầu đã được xử lý.";
            }
            return RedirectToAction("Index");
        }

        // Từ chối yêu cầu nhập hàng
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id)
        {
            var request = await _context.ImportRequests.FindAsync(id);
            if (request != null)
            {
                request.Status = "Rejected";
                await _context.SaveChangesAsync();
                TempData["Message"] = "Đã từ chối yêu cầu.";
            }
            return RedirectToAction("Index");
        }

        // Hiển thị form yêu cầu nhập hàng (ai cũng truy cập được)
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Create(int? productId, int? quantity)
        {
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name");
            var model = new ImportRequestViewModel();
            if (productId.HasValue)
                model.ProductID = productId.Value;
            if (quantity.HasValue)
                model.Quantity = quantity.Value;
            return View(model);
        }

        // Xử lý khi khách gửi yêu cầu nhập hàng
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ImportRequestViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra khách hàng đã tồn tại chưa (theo email)
                var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Email == model.CustomerEmail);
                if (customer == null)
                {
                    customer = new Customer
                    {
                        Name = model.CustomerName,
                        Address = model.CustomerAddress,
                        Phone = model.CustomerPhone,
                        Email = model.CustomerEmail
                    };
                    _context.Customers.Add(customer);
                    await _context.SaveChangesAsync();
                }

                // Tạo yêu cầu nhập hàng
                var request = new ImportRequest
                {
                    ProductID = model.ProductID,
                    Quantity = model.Quantity,
                    CustomerID = customer.CustomerID,
                    Status = "Pending",
                    RequestDate = DateTime.Now
                };
                _context.ImportRequests.Add(request);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Yêu cầu nhập hàng đã được gửi!";
                return RedirectToAction("Create");
            }
            ViewData["Products"] = new SelectList(_context.Products, "ProductID", "Name", model.ProductID);
            return View(model);
        }
    }
}