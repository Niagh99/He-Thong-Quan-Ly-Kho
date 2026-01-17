using DoAnCoSo.Models;
using DoAnCoSo.Repositories;

namespace DoAnCoSo.Services
{
    public class WarehouseService
    {
        private readonly WarehousePositionRepository _repo;

        public WarehouseService(WarehousePositionRepository repo)
        {
            _repo = repo;
        }

        public WarehousePosition? GetPosition(string code)
        {
            return _repo.GetByCode(code);
        }

        public bool AssignProduct(string code, int productId, int quantity)
        {
            var pos = _repo.GetByCode(code);
            if (pos == null) return false;

            pos.ProductID = productId;
            pos.Quantity = quantity;

            _repo.Update(pos);
            return true;
        }
        public List<WarehousePosition> GetAllPositions()
        {
            return _repo.GetAllPositions();
        }
    }
}
