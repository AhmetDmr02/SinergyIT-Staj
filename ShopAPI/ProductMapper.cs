using AutoMapper;

namespace SinergyIT_Staj.ShopAPI
{
    public class ProductMapper : Profile
    {
        public ProductMapper()
        {
            CreateMap<Product, ProductDto>().ForMember(x => x.ProductCondition, y => y.MapFrom(src => src.Condition)).ReverseMap();
        }
    }
}
