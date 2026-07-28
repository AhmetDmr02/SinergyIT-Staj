## Repoların Tanıtımı

Öncelikle Projede iki ayrı API'nin yer almasının temel sebebi, başlangıçta mikroservis mimarisindeki **Saga Pattern** kurgusunu kod seviyesinde uygulamaktı. Ancak sonradan Saga Pattern entegrasyonu iptal edildiği için iki farklı API ile kaldık (BankAPI, ShopAPI). Ancak yine de iki servis birbirini tamamlayan yapıya sahip ve kendi Unit testlerini içeren repolardır.

### ShopAPI
ShopAPI, bir market sisteminin ürün yönetimi süreçlerini uçtan uca yürütür. Mimaride Controller, bağımlılıkları doğrudan DB yerine spesifik CRUD script objeleri üzerinden çağırır. Her bir CRUD işlemi ayrıştırılmış objelerde yürütülür:

* **`Product.cs` / `ProductDto.cs`:** Domain entity ve DTO modelleri.
* **`ProductMapper.cs`:** Domain Entity ile DTO arasındaki dönüşümü sağlar.
* **`IProductRepository.cs` / `ProductRepository.cs`:** EF Core (`ShopDbContext`) ile haberleşen katman.
* **CRUD Script Sınıfları:** 
  - `ShopCreateProduct.cs` (Ürün ekleme iş mantığı)
  - `ShopReadProduct.cs` (Ürün okuma ve sorgulama iş mantığı)
  - `ShopUpdateProduct.cs` (Ürün güncelleme iş mantığı)
  - `ShopRemoveProduct.cs` (Ürün silme iş mantığı)
---
#### `ShopController.cs` 

Aşağıda `ShopController` classının bu CRUD script'lerini nasıl enjekte edip HTTP isteklerini karşıladığı gösterilmektedir:

```csharp
using Microsoft.AspNetCore.Mvc;
using SinergyIT_Staj.ShopAPI.CRUD;

namespace SinergyIT_Staj.ShopAPI
{
    [ApiController]
    [Route("api/products")]
    public class ShopController : ControllerBase
    {
        private ShopCreateProduct _createHandler;
        private ShopReadProduct _getHandler;
        private ShopUpdateProduct _updateHandler;
        private ShopRemoveProduct _deleteHandler;

        public ShopController(
            ShopCreateProduct createHandler,
            ShopReadProduct getHandler,
            ShopUpdateProduct updateHandler,
            ShopRemoveProduct deleteHandler)
        {
            _createHandler = createHandler;
            _getHandler = getHandler;
            _updateHandler = updateHandler;
            _deleteHandler = deleteHandler;
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProductDto dto)
        {
            var result = await _createHandler.Handle(dto);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var result = await _getHandler.Handle(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, ProductDto dto)
        {
            var success = await _updateHandler.Handle(id, dto);
            if (!success) return NotFound();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _deleteHandler.Handle(id);
            if (!success) return NotFound();
            return NoContent();
        }
    }
}
```
---
### BankAPI
BankAPI, Stripe benzeri dış ödeme altyapılarını taklit etmek amacıyla geliştirilmiş servis katmanıdır. Temel amacı Idempotency kontrolü olsa da, ödeme süreçlerindeki bakiye kontrolü, yetersiz bakiye (`NotEnoughFundsCase`) ve ağ zaman aşımları (`TimeoutCase`) gibi edge caselerin unit test ortamında nasıl ele alınacağını da göstermektir.

### BankAPI'nin Mimari Amacı ve Saga Pattern İlişkisi
BankAPI'nin kurgulanmasındaki bir diğer hedef, ilerleyen aşamalarda Saga Pattern kurgusunun kod seviyesindeki temelini oluşturmaktı. E-ticaret sipariş akışında (Stok Rezervasyonu -> Ödeme Alınması -> Kargo Hazırlığı) yaşanabilecek olası bir başarısızlık durumunda (örneğin timeout veya elektriğin gitmesi), sistemin tutarlı bir duruma geri döndürülebilmesi için BankAPI'nin bu akışa bir Idempotency kontrolü yapan ödeme servisi olarak entegre edilmesi planlanmıştı. Ancak sonradan bu pattern'ı daha detaylı akış şeması ve state şeması olarak vermeye karar aldığım ve staj görevlim tarafından kod entegrasyonu dışında başka bir iş düşünüldüğü için Saga Pattern'in kodlama entegrasyonundan vazgeçtim. BankAPI bağımsız bir ödeme simülatörü ve unit test odağı olarak projede bırakılmıştır.

---

## Unit Test Yapma Aşaması ve Örnek Scriptler

Projede kullanılan unit test yapılarına ait örnek test script'leri aşağıda verilmiştir:

### BankAPI Test Senaryoları `BankServiceProviderTests.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using Moq;
using SinergyIT_Staj.BankAPI.Interfaces;
using SinergyIT_Staj.BankAPI.Transaction;
using Xunit;
using BankServiceClass = SinergyIT_Staj.BankAPI.BankServiceProvider.BankServiceProvider;

// Normal şartlarda kodun içinde summary bloklarını yazmadım fakat burada okunabilir olması için ayrıca detaylandırdım

namespace SinergyIT_Staj.BankAPI.Xunit_Moq_Tests
{
    public class BankServiceProviderTests
    {
        private Mock<IBankDatabaseWrapper> _mockDbWrapper;
        private BankServiceClass _bankServiceProvider;

        public BankServiceProviderTests()
        {
            _mockDbWrapper = new Mock<IBankDatabaseWrapper>();
            _bankServiceProvider = new BankServiceClass(_mockDbWrapper.Object);
        }

        /// <summary>
        /// Kart numarasının son hanesine göre ilgili TestCase sınıfının (TimeoutCase, NotEnoughFundsCase veya Başarılı durum) 
        /// doğru şekilde tetiklenip uygun yanıtı döndüğünü test ediyor.
        /// </summary>
        [Theory]
        [InlineData("4111111111119999", true, "Success")]
        [InlineData("4111111111111234", false, "Timeout Error")]   // TimeoutCase.cs (EndsWith 1234)
        [InlineData("4111111111110000", false, "Not enough funds")] // NotEnoughFundsCase.cs (EndsWith 0000)
        public async Task TestTestCasesFolder(string cardNumber, bool expectedSuccess, string expectedMessage)
        {
            string idempotencyKey = $"key-test-{cardNumber}";
            var request = new PaymentRequest
            {
                CardNumber = cardNumber,
                Amount = 100.00m
            };

            _mockDbWrapper.Setup(db => db.GetByIdempotencyKey(idempotencyKey)).ReturnsAsync((BankTransaction)null);
            _mockDbWrapper.Setup(db => db.AddAsync(It.IsAny<BankTransaction>())).Returns(Task.CompletedTask);
            _mockDbWrapper.Setup(db => db.SaveChangesAsync()).Returns(Task.CompletedTask);

            var response = await _bankServiceProvider.ProcessTransaction(request, idempotencyKey);

            Assert.Equal(expectedSuccess, response.IsSuccess);
            Assert.Contains(expectedMessage, response.Message);

            _mockDbWrapper.Verify(db => db.SaveChangesAsync(), Times.Exactly(2));
        }

        /// <summary>
        /// Aynı IdempotencyKey ile bir istek geldiğinde, veritabanına yeni kayıt eklemeden 
        /// doğrudan eski işlemin sonucunu ve hata mesajını döndüğünü doğrular.
        /// </summary>
        [Fact]
        public async Task TestIdempotencyDuplicateRequest()
        {
            string idempotencyKey = "duplicate-key-111";
            var request = new PaymentRequest { CardNumber = "4111111111119999", Amount = 50.00m };

            var existingTxInDb = new BankTransaction
            {
                IdempotencyKey = idempotencyKey,
                CardNumberLastFour = "1234",
                Amount = 50.00m,
                IsSuccess = false,
                Message = "Timeout Error",
                TransactionId = "TX-OLD-TIMEOUT",
                TransactionDate = DateTime.UtcNow
            };

            _mockDbWrapper.Setup(db => db.GetByIdempotencyKey(idempotencyKey)).ReturnsAsync(existingTxInDb);

            var response = await _bankServiceProvider.ProcessTransaction(request, idempotencyKey);

            Assert.False(response.IsSuccess);
            Assert.Equal("TX-OLD-TIMEOUT", response.TransactionId);
            Assert.Contains("IdempotencyKey already exists", response.Message);

            _mockDbWrapper.Verify(db => db.AddAsync(It.IsAny<BankTransaction>()), Times.Never);
            _mockDbWrapper.Verify(db => db.SaveChangesAsync(), Times.Never);
        }

        /// <summary>
        /// Aynı anda gelen iki istekte yaşanan Race Conditionı simüle eder.
        /// İlk sorguda işlem görünmeyip DB kaydı sırasında DbUpdateException fırlatıldığında, 
        /// ChangeTracker'ın temizlenip kazanan diğer thread'in sonucunun güvenle döndürüldüğünü test eder.
        /// </summary>
        [Fact]
        public async Task TestRaceConditionReturnsConcurrentResult()
        {
            string idempotencyKey = "race-key-222";
            var request = new PaymentRequest { CardNumber = "4111111111119999", Amount = 200.00m };

            var concurrentTxWrittenByOtherThread = new BankTransaction
            {
                IdempotencyKey = idempotencyKey,
                CardNumberLastFour = "9999",
                Amount = 200.00m,
                IsSuccess = true,
                Message = "Success",
                TransactionId = "TX-CONCURRENT-WINNER",
                TransactionDate = DateTime.UtcNow
            };

            _mockDbWrapper.SetupSequence(db => db.GetByIdempotencyKey(idempotencyKey))
                          .ReturnsAsync((BankTransaction?)null)
                          .ReturnsAsync(concurrentTxWrittenByOtherThread);

            _mockDbWrapper.Setup(db => db.AddAsync(It.IsAny<BankTransaction>())).Returns(Task.CompletedTask);
            _mockDbWrapper.Setup(db => db.SaveChangesAsync()).ThrowsAsync(new DbUpdateException("Duplicate key violation", new Exception()));

            var response = await _bankServiceProvider.ProcessTransaction(request, idempotencyKey);

            Assert.True(response.IsSuccess);
            Assert.Equal("TX-CONCURRENT-WINNER", response.TransactionId);
            Assert.Contains("Caught by race condition lock", response.Message);

            _mockDbWrapper.Verify(db => db.ClearChangeTracker(), Times.Once);
        }

        /// <summary>
        /// Duplicate Key dışında gerçekleşen genel veritabanı hatalarında (örneğin disk dolması, DB çökmesi) 
        /// hatanın yutulmayıp doğrudan fırlatıldığını doğrular.
        /// </summary>
        [Theory]
        [InlineData("database-offline-exception")]
        [InlineData("disk-full-exception")]
        public async Task TestDbConflictRethrowsIfNoExistingTransaction(string errorMessage)
        {
            string idempotencyKey = "unhandled-err-key";
            var request = new PaymentRequest { CardNumber = "4111111111119999", Amount = 20.00m };

            _mockDbWrapper.Setup(db => db.GetByIdempotencyKey(idempotencyKey)).ReturnsAsync((BankTransaction?)null);
            _mockDbWrapper.Setup(db => db.AddAsync(It.IsAny<BankTransaction>())).Returns(Task.CompletedTask);
            _mockDbWrapper.Setup(db => db.SaveChangesAsync()).ThrowsAsync(new DbUpdateException(errorMessage, new Exception()));

            await Assert.ThrowsAsync<DbUpdateException>(async () =>
            {
                await _bankServiceProvider.ProcessTransaction(request, idempotencyKey);
            });
        }
    }
}
```

### ShopAPI CRUD Test Senaryoları `ShopCrudUnitTests.cs`

```csharp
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

        /// <summary>
        /// Yeni bir ürün ekleme isteğinde DTO -> Entity dönüşümünün, veritabanı kayıt işlemlerinin 
        /// ve ardından kaydedilen nesnenin tekrar DTO'ya dönüştürülüp id (99) ile döndüğünü ve 
        /// Repository'nin Add/SaveChanges metodlarının tam 1 kez çağrıldığını doğrular.
        /// </summary>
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

            var shopCreateObject = new ShopCreateProduct(_mockRepo.Object, _mockMapper.Object);

            var result = await shopCreateObject.Handle(inputDto);

            Assert.NotNull(result);
            Assert.Equal(99, result.Id);
            Assert.Equal("Keyboard", result.ProductName);

            _mockRepo.Verify(r => r.Add(unmappedEntity), Times.Once);
            _mockRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        #endregion

        #region Read Test

        /// <summary>
        /// Id ile ürün sorgulama senaryosunda farklı veri setlerini,
        /// veritabanından dönen Product entity'sinin Mapper ile doğru ProductDto nesnesine dönüştüğünü kontrol eder.
        /// </summary>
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

        /// <summary>
        /// Mevcut bir ürünün güncellenmesi sırasında DTO'dan gelen alanların var olan entity üzerine 
        /// (Callback mekanizması ile) aktarıldığını, repository Update ve SaveChanges metodlarının çağrıldığını 
        /// ve nesne alanlarının doğru şekilde güncellendiğini doğrular.
        /// </summary>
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
		
        /// <summary>
        /// Veritabanında bulunmayan bir ID (999) silinmek istendiğinde işlemin false döndüğünü,
        /// Repository'nin Delete veya SaveChanges metodlarının kesinlikle ÇAĞRILMADIĞINI (Times.Never) denetler.
        /// </summary>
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
```

---

## xUnit ve Moq Framework İncelemesi

### xUnit Temelleri: Fact, Theory ve Assert Yapısı

.NET ortamında testlerin yazılmasında xUnit framework'ünden yararlanılmıştır.

xUnit içerisinde test senaryoları kurgulanırken iki ana attribute kullanılır:
* **Fact:** Herhangi bir dış parametre almayan, belirli sabit girdiler altında her koşturulduğunda aynı sonucu üretmesi gereken tekil test senaryolarını ifade eder.
* **Theory:** Aynı test mantığını farklı parametre setleri ile tekrar tekrar koşturmak amacıyla kullanılır. Metod `[Theory]` özniteliği ile işaretlendikten sonra altına eklenen `[InlineData(...)]` satırları ile teste farklı veriler beslenir. Bu sayede kod tekrarı önlenerek birden fazla senaryo tek test metodu altında doğrulanır.

Test sonuçlarının doğrulanmasında kullanılan **Assert** ifadeleri ise şu şekildedir:
* `Assert.Equal(expected, actual)`: Beklenen değer ile test sonucunda elde edilen gerçek değerin eşitliğini doğrular.
* `Assert.True(condition)` / `Assert.False(condition)`: Boolean ifadelerin doğruluk veya yanlışlık durumlarını kontrol eder.
* `Assert.NotNull(object)`: Dönüş yapılan nesne referansının boş olmadığını doğrular.

---

## Test Süreçlerindeki Sorunlar ve Moq Kütüphanesinin Çözümü

### Yaşanan Temel Problem

Yazılım mimarilerinde bir sınıfın iş mantığı test edilmek istendiğinde, o sınıfın bağımlı olduğu dış servisler (veritabanı, finansal API'ler, dosya sistemi vb.) ciddi problemler yaratır.

Gerçek dependency ile test yapılmaya çalışıldığında şu sorunlar ortaya çıkar:
1. **Testlerin Yavaşlaması:** Her unit testinde veritabanı bağlantısı yapmak test süresini milisaniyelere indirmek yerine saniyelere çıkarır.
2. **Kırılganlık ve Tutarsızlık:** Veritabanındaki bir verinin silinmesi, ağ kesintisi veya dış servisin yanıt vermemesi durumunda yazılan iş mantığı doğru olsa bile testler kalmaya başlar.
3. **Elle Sahte Sınıf Yazma Maliyeti:** `IProductRepository` gibi arayüzler için elle `FakeProductRepository` sınıfları oluşturulduğunda, arayüze eklenen her yeni metod tüm sahte sınıfların elle güncellenmesini gerektirir.

### Moq ve Dynamic Proxy Çözümü

Moq kütüphanesi bu bağımlılık problemini runtime anında **Dynamic Proxy** oluşturarak çözer. 

Moq kütüphanesinin çalışma mekanizması şu şekildedir:
`new Mock<IProductRepository>()` tanımı yapıldığında Moq, hafızada ilgili arayüzü uygulayan geçici bir proxy nesnesi üretir. Yazılımcı `.Setup(...)` metodu vasıtasıyla bu proxy nesnesine *"sana şu metod çağrısı gelirse gerçek veritabanına veya ağa gitme, doğrudan şu veriyi dön"* talimatı verir. 

Bu sayede ne gerçek bir MSSQL veritabanı bağlantısına ne de canlı bir banka servisine ihtiyaç duyulmadan, sadece ilgili sınıfın iş kuralları tamamen izole bir şekilde ve milisaniyeler içinde doğrulanabilir.

---

## ShopAPI Üzerinden CRUD Testleri, IMapper ve Entity Framework Core / DTO İlişkisi

ShopAPI üzerindeki ürün yönetimi akışında mimari katmanlar ve test stratejileri şu şekilde kurgulanmıştır:

### Entity Framework Core ve DTO Ayırımı
Veritabanı tablolarına karşılık gelen domain modelleri (`Product`) doğrudan dış dünyaya sunulmaz. Veri gizliliği, esneklik ve performans gerekçeleriyle istek ve yanıt süreçlerinde `ProductDto` sınıfları kullanılır. Repository katmanı Entity Framework Core `ShopDbContext` üzerinden veritabanı işlemlerini yürütürken, servis katmanı DTO nesneleri ile çalışır.

### IMapper ve ProductMapper
Domain modelleri ile DTO nesneleri arasındaki nesne haritalama (mapping) işlemleri `ProductMapper` (veya AutoMapper `IMapper`) arayüzü üzerinden yürütülür. Unit test yazımı sırasında veri dönüşüm adımının testi engellememesi adına mapper bağımlılığı da Moq aracılığıyla taklit edilebilir veya in-memory konfigürasyon ile teste aktarılır.

### CRUD Testlerinin Yürütülmesi
ShopAPI içerisindeki ekleme (`ShopCreateProduct`), okuma (`ShopReadProduct`), güncelleme (`ShopUpdateProduct`) ve silme (`ShopRemoveProduct`) sınıflarının birim testleri yürütülürken gerçek veritabanı yerine `IProductRepository` arayüzü Moq ile taklit edilir. 

Ayrıca *ShopController.cs* ile local MSSQL kullanarak tabloların oluşturulmasını ve ShopAPI içerisindeki CRUD işlemlerini bizzat swagger ile test edip SQL Object Explorer üzerinden gözlemledim.
    
![DB](resources/MSSQL.png)

---

# Saga Patterns

Saga pattern, dağınık sistemlerde normalde tek bir ACID işlemiyle halledilmesi gereken işleri dağınık sistemler nedeniyle birbirini izleyen transaction'lara bölerek yürüten ve eğer bir adım başarısız olursa önceki adımları telafi edebilecek şekilde kurgulanan, tam bir ACID olmasa da nihai state'e taşımak üzere tasarlanmış bir pattern'dır.

## Saga pattern modelleri

Saga pattern iki farklı şekilde yapılabilir. Bunlardan birisi "orchestration", diğeri ise "choreography". İkisinin de kendine özgü avantaj ve dezavantajları var.

İkisinin de ortak özelliği, aynı belirli transaction'ları belirli bir order ile yapıp, eğer bir şey yanlış giderse telafi edici adımları sırasıyla yapabilmektir.

Orchestration bunu merkezi bir yönetici olarak yapıyor. Orchestration object bütün transaction adımlarını merkezi bir yerden görebilir, state machine ile takip edebilir ve bir şey yanlış gittiğinde adım adım telafi edici adımlar atılabilir.

Choreography ise bu sistemin modüler halidir; ortada herhangi bir merkezi obje yerine birbirine event'ler aracılığıyla zincirlenmiş transaction modülleri vardır, dağınık ama modüler bir sistemdir. State takibi orchestration'a göre daha zordur ve yanlış kurgulandığında "cyclic dependency" oluşabilir (zincirin sonundan ateşlenen bir event'in zincirin başını tetikleyip sonsuz döngü oluşturması).

Yani özetlemek gerekirse:

**Orchestration**: Merkezi bir yapı, transaction adımları burada belirli ve izlenebilir. Diğer servis adımları buradan çağırılıyor, daha bağımlı bir yapı.

**Choreography**: Merkezi kontrol yok, servisler birbirine zincir gibi event'ler ile bağlı.

### Orchestration avantajları

- Merkezi yapısı sayesinde test etmesi, monitor ve debug etmesi choreography'ye göre çok daha kolay.

- Cyclic dependency riski yoktur, bir servis yanlışlıkla zincirin başına geri saramaz, state machine orchestrator tarafından yönetilir.

- State takibi çok daha kolaydır, Choreography'de state takibi metot içinde yapıldığı için takibi ve geri sarımı daha zordur.

### Orchestration dezavantajları

Öncelikle oyun geliştirme geçmişi olan birisi olarak kesin gözle gördüğüm en büyük problem, Orchestration yaklaşımının God-Class üretmeye çok meyilli olması. Servis büyüdükçe araya yeni bir transaction sıkıştırmak, özellikle pattern Open Closed Principle'a uygun yapılmadıysa sancılı bir süreç olabilir.

Choreography merkezi bir sistem gerektirmediğinden, modüler ve event driven olduğundan takım çalışmasına daha yatkın ve daha izole servisler üretmeye olanak kılar.

---

#### Gelin yönerge içinde verilen şu örneği beraber akış şeması ile çözelim:

Bir e-ticaret uygulaması tasarladığınızı düşünelim. Bu uygulamada müşteriler sipariş verdiklerinde, birden fazla hizmetin birlikte çalışması gerekiyor. Müşteri bir sipariş verdiğinde şu adımlar gerçekleşmeli:

- Stokta mevcut ürünleri kontrol eder ve onları rezerve eder.
- Müşterinin yeterli bakiye olup olmadığı kontrol edilir ve ödeme işlemi gerçekleştirilir.
- Kargo ödeme onaylandıktan sonra gönderi için hazırlık yapar ve teslimat planlanır.
Burada dikkat etmeniz gereken bir nokta var: Eğer bu adımlardan herhangi biri başarısız olursa (örneğin, ödeme başarısız olursa veya stokta ürün yoksa), sistem önceki adımları geri alarak verilerin tutarlılığını sağlamalıdır. Yani, ödeme başarısız olursa stoktaki rezerv kaldırılmalı, kargo işlemi başarısız olursa ödeme iade edilmelidir.

## Orchestration Yaklaşımı ile çözüm

![Akış Şeması](resources/Orchestration.png)
    
![State Şeması](resources/OrchestrationState.png)

Şemada görebileceğiniz üzere, Orchestrator akışın her adımını bir State Machine mantığıyla veritabanına kaydederek ilerliyor. Sisteme bir istek düştüğünde öncelikle CorrelationId veya IdempotencyKey ile veritabanına bakılır. Eğer işlem daha önce başlatılmışsa, mevcut duruma göre (Completed, Still Processing vb.) direkt yanıt dönülür. İşlem yeniyse Orchestrator State'i Initial olarak başlar.

Sipariş akışı adım adım şu şekilde ilerler:

Stok Rezervasyonu: Orchestrator state'i ReservingStock yapılır. Stock Service, ProcessedServicesDb tablosuna Pending statüsünde kaydedilir. Stock isteği atılır ve işlem başarılı olursa DB'deki kayıt Success durumuna çekilir.

Ödeme Alınması: State PaymentPending olur. Payment Service DB'ye Pending olarak yazılır. Request başarılı dönerse kayıt Success güncellenir.

Kargo Hazırlığı: State ShipmentPending olur. Shipment Service DB'ye Pending olarak kaydedilip işlem sonrası Success yapılır. Her şey yolunda gittiyse süreç OrderCompleted statüsü ile son bulur.

#### Neden Her İşlemden Önce Veritabanına "Pending" Yazıyoruz?

Bu kurgunun en önemli ve hayat kurtaran esprisi elektrik kesintileri ve sistem çökmeleridir. Bir servise istek attığımız anda memory'deki orchestrator objesi işini bitirip ölebilir ve yanıt beklerken işlemi RabbitMQ gibi bir message broker'a devredebilir.

Sistemde arka planda pending call'ları dinleyen consumer'lar bulunur. Sistemin aniden çökmesi, sunucunun kapanması veya elektrik gitmesi gibi senaryolarda, sistem yeniden ayağa kalktığında bu consumer'lar veritabanına gidip "Hangi işlemler Pending kalmış?" diyerek yarım kalan işleri bulur. Böylece işlemler havada asılı kalmaz, sistem memory'ye bağımlı olmadan güvenle kaldığı yerden devam eder.

#### Hata Durumu ve Geri Sarım (Compensation)
Diyelim ki ödeme işlemi sırasında müşteri bakiyesi yetersiz çıktı veya ağ hatası (OnFailed) yaşandı. Bu durumda şu adımlar devreye girer:

Orchestrator state'i derhal OrderFailed konumuna çekilir.

Veritabanından o ana kadar işleme girmiş olan (Success veya Pending statüsündeki) ProcessedServices kayıtları çekilir.

LIFO (Last-In-First-Out) mantığıyla, yani sondan başa doğru bir döngü başlatılır.

Önce Pending durumunda kalan ve asılı olan işlemler temizlenir (Resolve).

Ardından daha önceden Success olmuş servislerin sırasıyla Compensation (telafi) adımları çalıştırılır. Örneğin; ödemede hata alındıysa, döngü bir önceki adım olan stok servisine gider ve düşülen stoğu geri ekleyecek telafi metodunu tetikler.

Tüm geri sarım işlemi bittiğinde sipariş OrderCancelled state'ine gelir.

Bu sayede tam bir ACID transaction olmasa da, dağıtık servisler arasında eventual consistency (nihai tutarlılık) güvenli bir şekilde sağlanmış olur.

#### Peki Geri Sarım (Compensation) Hataya Düşerse Ne Olur?
Geri sarım işlemlerinin de kendi içinde başarısız olma ihtimali vardır (örneğin, stok servisi düşülen stoğu geri eklerken timeout yiyebilir). Böyle bir durumda ilk başta sistemde kritik bir kırılma yaşanmaz. Hata sayısı doğrudan veritabanına yazılır ve orchestration objesi Failed state'inde bekletilir.

Arka plandaki consumer bu yarım kalan işlemi tekrar çözmeye çalıştığında, DB'de tutulan deneme sayısını kontrol eder. Eğer bu sayı sistemde belirlenmiş olan eşiği geçerse, artık otomatik kurtarmanın mümkün olmadığı anlaşılır ve yardım ekibine manuel müdahale için bir ticket oluşturulur. Eşik henüz aşılmamışsa, sistem telafi adımını gerçekleştirmeyi tekrar dener.

## Choreography ile çözüm
    
![Akış Şeması](resources/Choreography.png)

Bu yapıda merkezi bir state machine yoktur. Servisler birbirlerini doğrudan çağırmazlar. Bunun yerine RabbitMQ gibi bir Event Bus üzerinden direkt olarak haberleşirler. 

Akışın nasıl işlediğini adım adım inceleyelim:

#### Local State ve "Pending" Yaklaşımı
- Orchestration'da tüm state merkezi bir veritabanında tutulurken, Choreography'de her servis (Stock, Payment, Shipment) kendi state'ini kendi yerel veritabanında (LocalDb) yönetir.

Bir servis tetiklendiğinde işlemler şu sırayla gerçekleşir:

Initial Save: Servis işlemi yapmadan hemen önce yerel veritabanına correlationId, idempotencyKey ve currentStatus: pending (eğer bir geri sarım işlemiyse compensationPending) olarak bir kayıt atar. Bu, yine elektrik kesintisi veya çökme durumlarına karşı alınan bir sigortadır.

Servis kendi iş mantığını (stok düşme, ödeme alma vs.) çalıştırır. bu aynı zamanda bir idempotency kontrolüdür.

İşlem başarılıysa (OnSuccess) veya başarısızsa (OnFail), yerel veritabanındaki kayıt success veya failed olarak güncellenir. Ardından Event Bus'a bir event fırlatılır (örneğin: StockServiceSuccess veya StockServiceFailed).

 Event başarıyla RabbitMQ'ya iletildikten sonra yerel veritabanına tekrar gidilir ve eventPublished alanına o anın zaman damgası (Timestamp) yazılır.

#### Projector (Senkronizasyon ve Okuma Modeli)
Ortada merkezi bir yönetici olmadığı için, "Sipariş ne durumda?" sorusunun cevabını verecek bir yapıya ihtiyaç vardır. Burada Projector devreye girer.

Projector, RabbitMQ'daki tüm event'leri dinler ve bunları kendi veritabanına yazar (ardından RabbitMQ'ya Ack gönderir).

İstemci (Client) bir sipariş POST isteği attığında, siparişin durumunu (200 Completed, 400 Failed, 425 Still Processing) öğrenmek için bu Projector'u sorgular.

Eğer servislerin işlemi bitirmesi belirlenen retry süresini aşarsa, sistem "Sync" modelden çıkar ve istemci tarafında polling yöntemine geçilir.

Arka Plan Koruyucuları: WatchHog Consumer'lar
Dağıtık sistemlerin en büyük sorunu olan "yarım kalmış işlemler" ve "kayıp mesajlar", her servisin kendi içinde çalışan WatchHog arka plan servisleri ile çözülür:

**WatchHog Pending Consumer**: Yerel veritabanını tarar ve Pending statüsünde kalmış kayıtları bulur. Eğer işlemin üzerinden geçen zaman (TTL - Time to Live) belirlenen eşiği aşmışsa, servisi yeniden başlatır. Eğer bu denemeler "N" sayısını geçerse işlemi "Failed" durumuna çeker. Eğer bu bir compensation adımıysa ve sürekli başarısız oluyorsa, Orchestration'da olduğu gibi destek ekibine manuel bir bilet oluşturur.

**WatchHog Null Event Consumer**: Servis işlemi başarıyla yapmış, statüyü success yapmış ama tam RabbitMQ'ya event fırlatacakken çökmüş olabilir. Bu consumer, veritabanında eventPublished: null olan kayıtları bulur ve o event'leri Event Bus'a tekrar gönderir.

#### Idempotency Kontrolü
Sistemde WatchHog'lar sürekli yarım kalan işleri tekrar tetiklediği veya event'leri tekrar fırlattığı için, aynı eventin bir servise birden fazla kez gelme ihtimali çok yüksektir. Ancak şemanın en altında da belirtildiği gibi, kopya event'ler bir sorun teşkil etmez.

Çünkü her servis, işlemi yapmadan önce gelen isteğin IdempotencyKey'ini kendi veritabanında kontrol eder. Eğer o anahtara sahip işlem daha önce yapılmışsa, işlemi es geçer ve sistemin tutarlılığını korur.

#### Peki Bir Servis Fail Olduğunda Nasıl Doğru Şekilde Compensate Atılıyor?

Choreography mimarisinde servisler birbirlerine doğrudan değil, fırlattıkları event'ler aracılığıyla zincir gibi bağlı bir yapıda çalışırlar. Mimari tarafta kurulan interface, abstract class ve helper'lar sayesinde sürecin zincirin hangi aşamasında olduğu rahatlıkla takip edilebilir. Buradaki en kritik kural, sisteme dahil olan her servisin (veya servis kümelerinin) kendi içerisinde mutlaka bir telafi (compensating) metodunu barındırmak zorunda olmasıdır.

Bu yapıda servisler, standart olarak ServiceTriggerEvent ve ServiceCompansateTriggerEvent (telafi tetikleyici olaylar) sağlamak zorundadırlar. Servisler birbirlerinin başarı ve başarısızlık durumlarını sırayla dinleyip reaksiyon gösterdikleri için, aslında sistemin kendi doğası gereği arka planda gizli bir LIFO düzeni kurulmuş olur.

Örnek vermek gerekirse; zincirin ileri aşamalarından biri olan Shipment servisi herhangi bir hatadan dolayı OnServiceFailed event'i fırlattığında, zincirde ondan bir önceki adım olan Payment servisi bu event'i doğrudan yakalar. Payment servisi, aldığı bu hata mesajı üzerine kendi state'ini hemen geri sarım (telafi) moduna günceller, müşteri bakiyesini iade edecek telafi işlemlerini işletir ve işlemi Db'ye aldıktan sonra RabbitMQ'ya Ack atar.

Bu zincirleme ve birbirini tetikleyen geri sarım kurgusu sayesinde, ortada merkezi bir yönetici olmamasına rağmen sistemin nihai tutarlılığı (eventual consistency) uçtan uca korunmuş olur.

---

# Logging Nedir?

Logging, kısaca uygulamanın kendi işlemlerini kaydetmesidir. Canlı ortamda debugger bağlama şansımız olmadığı için, sistemde bir şeyler patladığında (örneğin müşteri ödeme yapamadığında) hatanın nerede, ne zaman ve hangi parametrelerle gerçekleştiğini bulmamızı sağlar. Logging, uygulamanın şeffaf ve izlenebilir bir hale gelmesini sağlar.

## Log, Metric ve Trace Arasındaki Fark

### Log

Log, sistemde belirli bir anda gerçekleşen tekil ve ayrık bir olayın kaydıdır. Kendi Saga Pattern kurgumuzdaki örnekle anlatmak gerekirse:

```
[14:02:03] INFO  OrderId=45 - Stok rezervasyonu başlatıldı (State: ReservingStock)
[14:02:04] INFO  OrderId=45 - StockService Success, ProcessedServicesDb updated
[14:02:05] ERROR OrderId=45 - PaymentService timeout, State: OrderFailed
```

Log bize "tam olarak ne oldu" sorusunun cevabını verir, ama tek başına bir log satırı, sistemin genelinde neler olup bittiğine dair bir fikir vermez. Yani PaymentService timeout satırını görürüm ama bu tek seferlik bir arıza mı yoksa son 10 dakikadır süregelen bir durum mu, logdan anlayamam.

#### Metric

Metric, sistemin genel sağlığını gösteren, zaman içinde kümülatif ve sayısal olarak toplanan değerlerdir. Bizim örneğimizde WatchHog consumer'ları düşünürsek:

- "Son 5 dakikada Pending durumunda kalan ve TTL eşiğini aşan işlem sayısı: 12"
- "BankAPI'ye giden isteklerin %8'i Timeout Case'e düşüyor"
- "RabbitMQ kuyruğunda bekleyen mesaj sayısı: 340"

Metric'in gücü, tekil bir olayı değil, eğilimi göstermesidir. Tek bir timeout logunda paniğe gerek yoktur ama metric üzerinden "son 10 dakikada timeout oranı %2'den %25'e çıktı" görürsem, bu bana sistemsel bir sıkıntı olduğunu belli eder.

#### Trace

Trace ise bir isteğin sistemdeki uçtan uca yolculuğunu gösterir. Bizim mimarimizde bir sipariş isteği geldiğinde:

```
Gateway (2ms) -> ShopAPI (15ms) -> BankAPI (450ms) - ödeme işlemi beklenenden yavaş! -> RabbitMQ (3ms) - event publish
```

Trace, her adımın ne kadar sürdüğünü ve hangi servisin "parent-child" ilişkisiyle hangisini tetiklediğini gösterir. Hangi loga bakacağımı bile trace sayesinde biliyorum, çünkü sorunun BankAPI adımında olduğunu görmüş oluyorum.

#### Seviyelerin hiyerarşisi

.NET'te LogLevel enum'u şu sırayla gider

```
Trace (0) < Debug (1) < Information (2) < Warning (3) < Error (4) < Critical (5)
```

- Trace:  En ayrıntılı, adım adım akış. "Metod X'e girildi, parametre Y=5". O kadar detaylı ki production'da neredeyse hiç açılmaz, sadece çok derin bir bug ararken geçici olarak açılır.
- Debug: Geliştirici için teşhis bilgisi. "SQL sorgusu şu şekilde üretildi", "Cache'te bulunamadı, DB'ye gidiliyor". Development ortamında faydalı, production'da genelde kapalı tutulur.
- Information: Normal iş akışı olayları. Bizim örneğimizdeki "Ürün başarıyla eklendi: {ProductId}" gibi sistem beklendiği gibi çalışıyor, bunu kaydediyoruz ama alarm gerektirmiyor.
- Warning: Beklenmedik ama sistemi durdurmayan durumlar. Kurtardık, ama bu normal akış da değildi, göz atılması gereken bir durum.
- Error: İşlemi başarısız kılan ama uygulamayı ayakta tutan hatalar. Bizim PaymentService timeout senaryosu buna örnek olabilir.
- Critical: Sistemin çalışamaz hale geldiği, acil müdahale gereken durumlar. Örneğin, Veritabanı tamamen erişilemez durumda.
--- 

## Structured Logging Nedir Avantajları Ne?

Düz metin logging'de log satırı sadece bir string'dir

```
[14:02:05] ERROR PaymentService timeout for OrderId 45, CardNumber 4111111111111234
```

İnsan gözüyle okunabilir ama makine için bu bir string problemlidir. "Son 1 saatte hangi OrderId'ler timeout aldı?" diye sormak istediğimde, log toplama sistemi bu string'in içinden OrderId kelimesinden sonraki sayıyı regex ile çekmek zorunda kalır çoğunlukla kırılgan, yavaş ve formatta ufak bir değişiklik olduğunda bozulan bir yöntem.

Structured logging'de ise aynı olay, *key-value* çiftleri halinde tutulur:

```csharp
Log.Error("PaymentService timeout for {OrderId}, Card ending {CardLastFour}", 45, "1234");
```

Bu satır arka planda şuna benzer bir yapıya dönüşür:

```json
{
  "Timestamp": "2026-07-28T14:02:05Z",
  "LogLevel": "Error",
  "Message": "PaymentService timeout for 45, Card ending 1234",
  "OrderId": 45,
  "CardLastFour": "1234"
}
```

OrderId artık ayrı, sorgulanabilir bir alan. Kibana'da OrderId: 45 diye filtreleyebilirim, CardLastFour bazında agregasyon çıkarabilirim hem de hiçbir regex yazmadan. Bizim BankAPI'deki IdempotencyKey, TransactionId gibi alanları düşünürsek, structured logging olmadan "bu IdempotencyKey ile ilgili tüm logları bul" sorgusu zahmetli olurdu.

## Log Formatı Olarak JSON Seçmenin Artı/Eksi Yönleri

Artılardan başlayacak olursak JSON, 

- Elasticsearch gibi sistemlerle native uyumlu parse etmek için ekstra bir katmana gerek kalmaz.

- Nested/karmaşık veri taşıyabilir. Örneğin bizim PaymentRequest objesini olduğu gibi loga entegre edebilirim

```json
{ "OrderId": 45, "Request": { "CardNumber": "...1234", "Amount": 100.00 } }
```

ayrıca alan bazlı sorgulama ve filtreleme çok kolay.

Eksilere gelecek olursak, 

- Terminalde elle okumak zorlaşır geliştirici local ortamda çalıştırırken konsolda JSON blob'u görmek, düz metne göre çok daha gürültülü.
- Şema disiplini gerektirir bir yerde OrderId int, başka bir yerde string olarak loglanırsa conflict yaşanabilir.
- Düz metne ya da direct binaryye göre çok daha verbose her satırda alan isimleri ("OrderId":, "Level":) tekrar tekrar yazılır, bu da disk ve network maliyetini artırır.
- Özellikle Web kısmında çok önemli olmasa da Serialize/deserialize maliyeti CPU açısından düz string'e göre biraz daha yüksektir.

## ILogger Nasıl Çalışır, Kategori Kavramı Nedir?

.NET'te loglama ILogger<T> arayüzü üzerinden, dependency injection ile yapılır. Bizim `ShopCreateProduct` sınıfını örnek alalım:

```csharp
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
        _logger.LogInformation("Ürün ekleme başlatıldı: {ProductName}", dto.ProductName);
        
        var entity = _mapper.Map<Product>(dto);
        await _repo.Add(entity);
        await _repo.SaveChanges();

        _logger.LogInformation("Ürün başarıyla eklendi: {ProductId}", entity.Id);
        return _mapper.Map<ProductDto>(entity);
    }
}
```

Buradaki ILogger<ShopCreateProduct> generic parametresi, kategoriyi oluşturur. Bunun önemi şu, appsettings.json'da minimum log seviyesini kategori bazında ayarlayabilirim yani "ShopAPI namespace'i altındaki her şeyi Debug seviyesinde logla, ama Microsoft.EntityFrameworkCore'ü Warning seviyesinde tut" gibi ayrım yapabilirim.

## appsettings.json ile Minimum Level ve Kategori Bazlı Filtre

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Warning",
      "SinergyIT_Staj.BankAPI": "Debug",
      "SinergyIT_Staj.ShopAPI.CRUD": "Debug"
    }
  }
}
```

Default her kategori için geçerli olan normal seviyedir. Daha spesifik bir kategoritanımlanırsa, o kategori ve altındaki her şey için Default'u override eder.

## ASP.NET Core'da Request/Response Loglama Nerede ve Nasıl Uygulanmalıdır?

doğru yeri middleware katmanıdır controller içine gömülmez, çünkü her request/response'u tek tek her controller'da elle loglamak direkt olarak kötü ve yanlış bir yaklaşımdır.

```csharp
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        
        _logger.LogInformation("İstek başladı: {Method} {Path}", context.Request.Method, context.Request.Path);

        await _next(context);

        sw.Stop();
        _logger.LogInformation("İstek bitti: {Method} {Path} - {StatusCode} ({ElapsedMs}ms)",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, sw.ElapsedMilliseconds);
    }
}
```

`Program.cs`'de pipeline'a eklenir:

```csharp
app.UseMiddleware<RequestLoggingMiddleware>();
```

Tek bir yerden, her endpoint için otomatik olarak request/response bilgisi loglanmış olur. ShopController'a yeni bir endpoint eklesem bile hiçbir ek kod yazmadan otomatik loglanır.

---

# Serilog

## Serilog'ta Sink Nedir? Yaygın Sink Örnekleri Nelerdir?

Sink, Serilog'un ürettiği log olayının nereye yazılacağını tanımlayan hedeftir. Bir log olayı aynı anda birden fazla sink'e gönderilebilir. Yani tek bir Log çağrısı hem konsola hem dosyaya hem Elasticsearch'e aynı anda düşebilir.

Yaygın sink'ler,

- Console, development sırasında terminalde canlı görmek için
- File, local dosyaya, genelde günlük rotasyonla
- Seq, Serilog'un kendi ürettiği, structured log'lar için özel bir görselleştirme/arama arayüzü.
- Elasticsearch, Çok büyük ölçekli sistemlerde tüm altyapı loglarını tek bir merkezde toplamak, yüksek performanslı arama ve Kibana ile analitik/görselleştirme yapmak için.

## Enricher Nedir? MachineName, ThreadId, EnvironmentUserName Gibi Alanlar Nasıl Eklenir?

Enricher, her log olayına otomatik olarak ekstra alan/bilgi ekleyen bir mekanizmadır — yani ben her Log.Information(...) çağrısında elle "bu hangi makineden geldi" yazmak zorunda kalmam, enricher bunu benim yerime her satıra otomatik iliştirir.

```csharp
Log.Logger = new LoggerConfiguration()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .Enrich.WithEnvironmentUserName()
    .Enrich.WithProperty("Service", "ShopAPI")  // sabit, elle eklenen bir alan
    .WriteTo.Console()
    .CreateLogger();
````

## appsettings.json ile Serilog Konfigürasyonu Kodla Kurulumun Farkı Nedir?

appsettings.json üzerinden konfigürasyonu, Elastic.Serilog.Sinks paketi ile böyle yapılabilir,

```json
{
  "Serilog": {
    "Using": [
      "Serilog.Sinks.Console",
      "Serilog.Sinks.File",
      "Elastic.Serilog.Sinks"
    ],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft.EntityFrameworkCore": "Warning",
        "SinergyIT_Staj.BankAPI": "Debug"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      {
        "Name": "File",
        "Args": { 
          "path": "logs/shopapi-.txt", 
          "rollingInterval": "Day" 
        }
      },
      {
        "Name": "Elasticsearch",
        "Args": {
          "nodes": [ "http://localhost:9200" ]
        }
      }
    ],
    "Enrich": [ "FromLogContext", "WithMachineName", "WithThreadId" ],
    "Properties": {
      "Service": "BankAPI"
    }
  }
}
```

`Program.cs`'de bunu kolayca okuyabiliriz. Fakat olur da kod ile kurulum yaparsanız Elasticsearch URL'i değişirse veya bir sorunu çözmek için log seviyesini geçici olarak Information'dan Debug'a çekmek isterseniz C# kodunu değiştirip, projeyi baştan derleyip sunucuya yeniden deploy etmek zorunda kalırız.
Bu nedenle konfigürasyon ile yapmak sunucudaki uygulamayı redeploy etmeden sadece appsettings.json dosyasını açıp "Information" yerine "Debug" yazıp kaydettiğinde, .NET uygulamayı baştan derlemeye gerek kalmadan yeni log seviyesine anında geçirip kolaylık sağlar.

> NOT: Bu README'nin kendisi AI ile yazılmamıştır fakat noktalama işaretleri ve gramer konusunda yardım aldım. Eğer aklınıza takılan bir yer varsa burada yazan herhangi bir kısmı beraber ele alıp inceleyebiliriz. Teşekkürler!

