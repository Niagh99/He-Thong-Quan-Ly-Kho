using DoAnCoSo.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class WarehousePosition
{
    [Key]
    public int PositionID { get; set; }

    [Required]
    [MaxLength(20)]
    public string PositionCode { get; set; } = string.Empty;
    // Ví dụ: A11, A12, B32, D54

    [ForeignKey("Product")]
    public int? ProductID { get; set; }
    // null nghĩa là thùng rỗng

    public Product? Product { get; set; }

    public int Quantity { get; set; }
    // số lượng tại VỊ TRÍ này (khác stock tổng)

    // Toạ độ 3D trong scene WebGL (tự động generate từ Blender)
    public float PosX { get; set; }
    public float PosY { get; set; }
    public float PosZ { get; set; }

    // Trạng thái để phục vụ chức năng “toàn vẹn kho”
    public string Status { get; set; } = "OK";
    // OK / LOW / EMPTY / MISMATCH / DAMAGED
}
