using AutoMapper;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI.CRUD
{
    public class ShopCreateProduct
    {
        private ILogger<ShopCreateProduct> _logger;
        private IProductRepository _repo;
        private IMapper _mapper;

        public ShopCreateProduct(ILogger<ShopCreateProduct> logger, IProductRepository repo, IMapper mapper)
        {
            _logger = logger;
            _repo = repo;
            _mapper = mapper;
        }

        public async Task<ProductDto> Handle(ProductDto dto)
        {
            _logger?.LogInformation("Ürün ekleme başlatıldı: {ProductName}", dto.ProductName);

            var entity = _mapper.Map<Product>(dto);
            await _repo.Add(entity);
            await _repo.SaveChanges();

            _logger?.LogInformation("Ürün başarıyla eklendi: {ProductId}", entity.Id);
            return _mapper.Map<ProductDto>(entity);
        }
    }
}
