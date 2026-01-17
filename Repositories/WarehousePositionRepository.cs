using DoAnCoSo.Models;
using Microsoft.EntityFrameworkCore;

namespace DoAnCoSo.Repositories
{
    public class WarehousePositionRepository
    {
        private readonly AppDbContext _context;

        public WarehousePositionRepository(AppDbContext context)
        {
            _context = context;
        }

        public WarehousePosition? GetByCode(string code)
        {
            return _context.WarehousePositions
                .Include(x => x.Product)
                .FirstOrDefault(x => x.PositionCode == code);
        }

        public void Update(WarehousePosition pos)
        {
            _context.WarehousePositions.Update(pos);
            _context.SaveChanges();
        }
        public List<WarehousePosition> GetAllPositions()
        {
            // Cần Include(x => x.Product) để lấy được StockQty
            return _context.WarehousePositions
                .Include(x => x.Product)
                .AsNoTracking()
                .ToList();
        }
    }
}
