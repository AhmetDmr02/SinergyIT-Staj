using AutoMapper;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI.CRUD
{
    public class ShopRemoveProduct
    {
        private IProductRepository _repository;

        public ShopRemoveProduct(IProductRepository repository)
        {
            _repository = repository;
        }

        public async Task<bool> Handle(int id)
        {
            var product = await _repository.GetById(id);
            if (product == null) return false;

            _repository.Delete(product);
            await _repository.SaveChanges();

            return true;
        }
    }
}

