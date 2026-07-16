using Microsoft.EntityFrameworkCore;
using Moq;
using SinergyIT_Staj.BankAPI.Interfaces;
using SinergyIT_Staj.BankAPI.Transaction;
using Xunit;
using BankServiceClass = SinergyIT_Staj.BankAPI.BankServiceProvider.BankServiceProvider;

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

        [Theory]
        [InlineData("4111111111119999", true, "Success")]
        [InlineData("4111111111111234", false, "Timeout Error")]  // Please Check My TestCases Folder
        [InlineData("4111111111110000", false, "Not enough funds")]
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

            // First call returns null (this will indicate that there is no existing transaction in the database for the given idempotency key) you can check BankServiceProvider.cs for more info.
            // But when we try to write the transaction to the database, it throws a duplicate key exception.

            _mockDbWrapper.SetupSequence(db => db.GetByIdempotencyKey(idempotencyKey)).ReturnsAsync((BankTransaction?)null).ReturnsAsync(concurrentTxWrittenByOtherThread);

            _mockDbWrapper.Setup(db => db.AddAsync(It.IsAny<BankTransaction>())).Returns(Task.CompletedTask);

            _mockDbWrapper.Setup(db => db.SaveChangesAsync()).ThrowsAsync(new DbUpdateException("Duplicate key violation", new Exception()));

            var response = await _bankServiceProvider.ProcessTransaction(request, idempotencyKey);

            Assert.True(response.IsSuccess);
            Assert.Equal("TX-CONCURRENT-WINNER", response.TransactionId);
            Assert.Contains("Caught by race condition lock", response.Message);

            _mockDbWrapper.Verify(db => db.ClearChangeTracker(), Times.Once);
        }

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

            _mockDbWrapper.Setup(db => db.GetByIdempotencyKey(idempotencyKey)).ReturnsAsync((BankTransaction?)null);

            await Assert.ThrowsAsync<DbUpdateException>(async () =>
            {
                await _bankServiceProvider.ProcessTransaction(request, idempotencyKey);
            });
        }
    }
}
