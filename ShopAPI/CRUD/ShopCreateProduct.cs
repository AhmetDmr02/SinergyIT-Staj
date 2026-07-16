using AutoMapper;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI.CRUD
{
    public class ShopCreateProduct
    {
        private IProductRepository _repository;
        private IMapper _mapper;

        public ShopCreateProduct(IProductRepository repository, IMapper mapper)
        {
            _repository = repository;
            _mapper = mapper;
        }

        public async Task<ProductDto> Handle(ProductDto dto)
        {
            Product product = _mapper.Map<Product>(dto);

            await _repository.Add(product);
            await _repository.SaveChanges();

            return _mapper.Map<ProductDto>(product);
        }
    }
}
