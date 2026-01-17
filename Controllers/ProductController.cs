using DoAnCoSo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DoAnCoSo.Controllers
{
    [Authorize] // Yêu cầu xác thực cho mọi hành động trong controller
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Product
        [AllowAnonymous]
        public async Task<IActionResult> Index(string searchString, string searchType)
        {
            ViewData["CurrentFilter"] = searchString;
            ViewData["SearchType"] = searchType;

            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                switch (searchType)
                {
                    case "Name":
                        query = query.Where(p => p.Name.Contains(searchString));
                        break;
                    case "ProductID":
                        if (int.TryParse(searchString, out int productId))
                        {
                            query = query.Where(p => p.ProductID == productId);
                        }
                        break;
                    case "CategoryID":
                        if (int.TryParse(searchString, out int categoryId))
                        {
                            query = query.Where(p => p.CategoryID == categoryId);
                        }
                        break;
                    default:
                        query = query.Where(p => p.Name.Contains(searchString));
                        break;
                }
            }

            var products = await query.Include(p => p.Category).ToListAsync();
            return View(products);
        }

        // GET: Product/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.ProductID == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Product/Create
        [AllowAnonymous]
        public IActionResult Create()
        {
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName");
            return View();
        }

        // POST: Product/Create
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ProductID,Name,Description,Unit,ImportPrice,ExportPrice,StockQty,CategoryID,SKU")] Product product)
        {
            if (ModelState.IsValid)
            {
                // Normalize inputs for comparison
                var nameTrim = product.Name?.Trim();
                var skuTrim = product.SKU?.Trim();

                // Validate Name uniqueness (case-insensitive)
                if (!string.IsNullOrWhiteSpace(nameTrim))
                {
                    var existingName = await _context.Products
                        .FirstOrDefaultAsync(p => p.Name.ToLower() == nameTrim.ToLower());
                    if (existingName != null)
                    {
                        ModelState.AddModelError("Name", "Tên sản phẩm này đã được sử dụng. Vui lòng chọn tên khác.");
                    }
                }

                // Validate SKU uniqueness (only if SKU provided) - case-insensitive
                if (!string.IsNullOrWhiteSpace(skuTrim))
                {
                    var existingSKU = await _context.Products
                        .FirstOrDefaultAsync(p => p.SKU.ToLower() == skuTrim.ToLower());
                    if (existingSKU != null)
                    {
                        ModelState.AddModelError("SKU", "Mã SKU này đã được sử dụng. Vui lòng chọn mã khác.");
                    }
                }

                // Nếu có lỗi (trùng tên hoặc trùng SKU) trả về view để hiển thị validation
                if (!ModelState.IsValid)
                {
                    ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", product.CategoryID);
                    return View(product);
                }

                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", product.CategoryID);
            return View(product);
        }

        // GET: Product/Edit/5
        [AllowAnonymous]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", product.CategoryID);
            return View(product);
        }

        // POST: Product/Edit/5
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProductID,Name,Description,Unit,ImportPrice,ExportPrice,StockQty,CategoryID,SKU")] Product product)
        {
            if (id != product.ProductID)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var nameTrim = product.Name?.Trim();
                    var skuTrim = product.SKU?.Trim();

                    // Validate Name uniqueness (exclude current product)
                    if (!string.IsNullOrWhiteSpace(nameTrim))
                    {
                        var existingName = await _context.Products
                            .FirstOrDefaultAsync(p => p.Name.ToLower() == nameTrim.ToLower() && p.ProductID != product.ProductID);
                        if (existingName != null)
                        {
                            ModelState.AddModelError("Name", "Tên sản phẩm này đã được sử dụng. Vui lòng chọn tên khác.");
                            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", product.CategoryID);
                            return View(product);
                        }
                    }

                    // Validate SKU uniqueness (only if SKU is not null/empty and has changed)
                    if (!string.IsNullOrWhiteSpace(skuTrim))
                    {
                        var existingSKU = await _context.Products
                            .FirstOrDefaultAsync(p => p.SKU.ToLower() == skuTrim.ToLower() && p.ProductID != product.ProductID);
                        if (existingSKU != null)
                        {
                            ModelState.AddModelError("SKU", "Mã SKU này đã được sử dụng. Vui lòng chọn mã khác.");
                            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", product.CategoryID);
                            return View(product);
                        }
                    }

                    _context.Update(product);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.ProductID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "CategoryName", product.CategoryID);
            return View(product);
        }

        // GET: Product/Delete/5
        [AllowAnonymous]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.ProductID == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Product/Delete/5
        [AllowAnonymous]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.ProductID == id);
        }

        //Action cho khách gửi yêu cầu nhập hàng
       [Authorize(Roles = "Customer")]
        [HttpPost]
        public async Task<IActionResult> RequestImport(int productId, int quantity)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == User.Identity.Name);
            var request = new ImportRequest
            {
                ProductID = productId,
                Quantity = quantity,
                CustomerID = user.UserID,
                Status = "Pending",
                RequestDate = DateTime.Now
            };
            _context.ImportRequests.Add(request);
            await _context.SaveChangesAsync();
            TempData["Message"] = "Yêu cầu nhập hàng đã được gửi!";
            return RedirectToAction("Index");
        }

        // POST: Product/Add
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Add(int id, int quantity = 1)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            product.StockQty += quantity;
            _context.Update(product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã thêm {quantity} sản phẩm '{product.Name}'. Tồn kho hiện tại: {product.StockQty}";
            return RedirectToAction(nameof(Index));
        }

        // POST: Product/Minus
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Minus(int id, int quantity = 1)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            if (product.StockQty < quantity)
            {
                TempData["ErrorMessage"] = $"Số lượng tồn kho không đủ. Hiện có: {product.StockQty}";
                return RedirectToAction(nameof(Index));
            }

            product.StockQty -= quantity;
            _context.Update(product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Đã giảm {quantity} sản phẩm '{product.Name}'. Tồn kho hiện tại: {product.StockQty}";
            return RedirectToAction(nameof(Index));
        }

        // GET: Product/GetId
        [AllowAnonymous]
        [HttpGet]
        public async Task<int?> GetId(string sku)
        {
            if (string.IsNullOrWhiteSpace(sku))
            {
                return null;
            }

            var product = await _context.Products.FirstOrDefaultAsync(p => p.SKU == sku);
            
            return product?.ProductID;
        }
    }
}
