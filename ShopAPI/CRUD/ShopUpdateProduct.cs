using AutoMapper;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI.CRUD
{
    public class ShopUpdateProduct
    {
        private IProductRepository _repository;
        private IMapper _mapper;
        public ShopUpdateProduct(IProductRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<bool> Handle(int id, ProductDto updateDto)
        {
            var existingProduct = await _repository.GetById(id);
            if (existingProduct == null) return false;

            _mapper.Map(updateDto, existingProduct);

            existingProduct.Id = id;

            _repository.Update(existingProduct);
            await _repository.SaveChanges();

            return true;
        }
    }
}
