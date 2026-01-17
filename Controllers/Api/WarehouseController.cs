using DoAnCoSo.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnCoSo.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class WarehouseController : ControllerBase
    {
        private readonly WarehouseService _service;

        public WarehouseController(WarehouseService service)
        {
            _service = service;
        }
        [HttpGet("map")]
        public IActionResult GetWarehouseMap()
        {
            var positions = _service.GetAllPositions();

            var mapData = positions.Select(p => new
            {
                code = p.PositionCode,
                // Nếu vị trí trống -> Lấy 0
                quantity = p.Product != null ? p.Product.StockQty : 0
            });

            return Ok(mapData);
        }

        [HttpGet("find-product")]
        public IActionResult FindProduct(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
                return BadRequest("Vui lòng nhập từ khóa");

            var searchKey = keyword.ToLower().Trim();

            // Lấy dữ liệu (Lúc này đã có Product nhờ bước 1)
            var allPositions = _service.GetAllPositions();

            // Lọc tìm kiếm
            var results = allPositions
                .Where(p => p.Product != null && // Chỉ tìm vị trí đã có hàng
                           (p.Product.Name.ToLower().Contains(searchKey) ||
                            p.Product.SKU.ToLower().Contains(searchKey)))
                .Select(p => p.PositionCode)
                .ToList();

            if (results.Count == 0)
                return NotFound(new { message = "Không tìm thấy sản phẩm nào trên kệ!" });

            return Ok(results);
        }
        // ============================
        // GET: api/warehouse/position/A11
        // ============================
        [HttpGet("position/{code}")]
        public IActionResult GetPosition(string code)
        {
            var pos = _service.GetPosition(code);

            if (pos == null)
                return NotFound(new { message = "Không tìm thấy vị trí." });

            // 🟢 Trả FULL dữ liệu sản phẩm
            return Ok(new
            {
                positionCode = pos.PositionCode,
                quantity = pos.Quantity,
                status = pos.Status,

                // Nếu không có product thì product = null
                product = pos.Product == null ? null : new
                {
                    id = pos.Product.ProductID,
                    name = pos.Product.Name,
                    sku = pos.Product.SKU,
                    unit = pos.Product.Unit,
                    importPrice = pos.Product.ImportPrice,
                    exportPrice = pos.Product.ExportPrice,
                    stockQty = pos.Product.StockQty,
                    description = pos.Product.Description
                }
            });
        }

        // ============================
        // REQUEST MODEL
        // ============================
        public class AddToPositionRequest
        {
            public string PositionCode { get; set; } = string.Empty;
            public int ProductID { get; set; }
            public int Quantity { get; set; }
        }

        // ============================
        // POST: api/warehouse/add-product
        // ============================
        [HttpPost("add-product")]
        public IActionResult AddProduct([FromBody] AddToPositionRequest req)
        {
            try
            {
                _service.AssignProduct(req.PositionCode, req.ProductID, req.Quantity);

                return Ok(new
                {
                    success = true,
                    message = "Gán sản phẩm vào vị trí thành công!"
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
        // GET: api/warehouse/map
        // API này trả về danh sách nhẹ (Code + Số lượng) để tô màu 3D
        // ============================

    }
}
