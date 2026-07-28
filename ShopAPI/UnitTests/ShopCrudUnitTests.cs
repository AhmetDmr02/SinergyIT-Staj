using Moq;
using Xunit;
using AutoMapper;
using SinergyIT_Staj.ShopAPI;
using SinergyIT_Staj.ShopAPI.CRUD;
using SinergyIT_Staj.ShopAPI.Interfacecs;

namespace SinergyIT_Staj.ShopAPI.UnitTests
{
    public class ShopCrudUnitTests
    {
        private readonly Mock<IProductRepository> _mockRepo;
        private readonly Mock<IMapper> _mockMapper;

        public ShopCrudUnitTests()
        {
            _mockRepo = new Mock<IProductRepository>();
            _mockMapper = new Mock<IMapper>();
        }

        #region Create Test

        [Fact]
        public async Task TestCreateProductAndVerifyDbSaves()
        {
            var inputDto = new ProductDto
            {
                ProductName = "Keyboard",
                Price = 120.00m,
                StockCount = 5,
                ProductCondition = "New"
            };

            var unmappedEntity = new Product
            {
                Id = 0,
                ProductName = "Keyboard",
                Price = 120.00m,
                StockCount = 5,
                Condition = ProductCondition.New
            };

            var expectedResultDto = new ProductDto
            {
                Id = 99,
                ProductName = "Keyboard",
                Price = 120.00m,
                StockCount = 5,
                ProductCondition = "New"
            };

            _mockMapper.Setup(m => m.Map<Product>(inputDto)).Returns(unmappedEntity);
            _mockRepo.Setup(r => r.Add(unmappedEntity)).Returns(Task.CompletedTask);
            _mockRepo.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);
            _mockMapper.Setup(m => m.Map<ProductDto>(unmappedEntity)).Returns(expectedResultDto);

            var shopCreateObject = new ShopCreateProduct(null,_mockRepo.Object, _mockMapper.Object);

            var result = await shopCreateObject.Handle(inputDto);

            Assert.NotNull(result);
            Assert.Equal(99, result.Id);
            Assert.Equal("Keyboard", result.ProductName);

            _mockRepo.Verify(r => r.Add(unmappedEntity), Times.Once);
            _mockRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        #endregion

        #region Read Test

        [Theory]
        [InlineData(1, "Mouse", 79.99, "New")]
        [InlineData(42, "Used Keyboard", 90.00, "Used")]
        public async Task TestGetProductDetailsById(
            int testId, string productName, decimal price, string condition)
        {
            var dbCondition = Enum.Parse<ProductCondition>(condition);

            var productInDb = new Product
            {
                Id = testId,
                ProductName = productName,
                Price = price,
                StockCount = 10,
                Condition = dbCondition
            };

            var expectedDto = new ProductDto
            {
                Id = testId,
                ProductName = productName,
                Price = price,
                StockCount = 10,
                ProductCondition = condition
            };

            _mockRepo.Setup(r => r.GetById(testId)).ReturnsAsync(productInDb);
            _mockMapper.Setup(m => m.Map<ProductDto>(productInDb)).Returns(expectedDto);

            var shopReadObject = new ShopReadProduct(_mockRepo.Object, _mockMapper.Object);

            var result = await shopReadObject.Handle(testId);

            Assert.NotNull(result);
            Assert.Equal(testId, result.Id);
            Assert.Equal(productName, result.ProductName);
            Assert.Equal(condition, result.ProductCondition);

            _mockRepo.Verify(r => r.GetById(testId), Times.Once);
        }

        #endregion

        #region Update Test

        [Fact]
        public async Task TestUpdateExistingProductFields()
        {
            int targetId = 5;
            var originalProduct = new Product
            {
                Id = targetId,
                ProductName = "Old Keyboard",
                Price = 50.00m,
                StockCount = 1,
                Condition = ProductCondition.Used
            };

            var updateDto = new ProductDto
            {
                ProductName = "Upgraded Keyboard",
                Price = 75.00m,
                StockCount = 10,
                ProductCondition = "New"
            };


            _mockRepo.Setup(r => r.GetById(targetId)).ReturnsAsync(originalProduct);
            _mockRepo.Setup(r => r.Update(originalProduct));
            _mockRepo.Setup(r => r.SaveChanges()).Returns(Task.CompletedTask);
            _mockMapper.Setup(m => m.Map(updateDto, originalProduct)).Callback<ProductDto, Product>((src, dest) =>
            {
                dest.ProductName = src.ProductName;
                dest.Price = src.Price;
                dest.StockCount = src.StockCount;
                dest.Condition = Enum.Parse<ProductCondition>(src.ProductCondition);
            });

            var shopUpdateObject = new ShopUpdateProduct(_mockRepo.Object, _mockMapper.Object);

            var result = await shopUpdateObject.Handle(targetId, updateDto);

            Assert.True(result);
            Assert.Equal("Upgraded Keyboard", originalProduct.ProductName);
            Assert.Equal(75.00m, originalProduct.Price);
            Assert.Equal(ProductCondition.New, originalProduct.Condition);

            _mockRepo.Verify(r => r.Update(originalProduct), Times.Once);
            _mockRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        #endregion

        #region Delete Test

        [Fact]
        public async Task TestDeleteNonExistingProductReturnsFalse()
        {
            int nonExistingId = 999;
            _mockRepo.Setup(r => r.GetById(nonExistingId)).ReturnsAsync((Product)null);

            var shopRemoveObject = new ShopRemoveProduct(_mockRepo.Object);

            var result = await shopRemoveObject.Handle(nonExistingId);

            Assert.False(result);

            _mockRepo.Verify(r => r.Delete(It.IsAny<Product>()), Times.Never);
            _mockRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        #endregion
    }
}