using AutoMapper;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI.CRUD
{
    public class ShopReadProduct
    {
        private IProductRepository _repository;
        private IMapper _mapper;

        public ShopReadProduct(IProductRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<ProductDto> Handle(int id)
        {
            var product = await _repository.GetById(id);
            if (product == null) return null;

            return _mapper.Map<ProductDto>(product);
        }
    }
}
