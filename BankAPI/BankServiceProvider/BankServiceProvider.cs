using Microsoft.EntityFrameworkCore;
using SinergyIT_Staj.BankAPI.Interfaces;
using SinergyIT_Staj.DbContexts;
using SinergyIT_Staj.Transaction;
using System.Reflection;

namespace SinergyIT_Staj.BankAPI.BankServiceProvider
{
    /// <summary>
    /// Please keep in mind that this code is just a mimic layer of "Stripe" its not as durable as my saga examples will be 
    /// I built this provider so I can test with unit tests and also implement actual ImpotencyKey check for saga pattern later on.
    /// </summary>
    public class BankServiceProvider : IBankService
    {
        private BankDbContext _context;
        private List<IBankServiceTestCase> _testCases;

        public BankServiceProvider(BankDbContext context)
        {
            _context = context;

            _testCases = new List<IBankServiceTestCase>();

            IEnumerable<Type> types =
                Assembly.GetExecutingAssembly().GetTypes().Where(x => typeof(IBankServiceTestCase).IsAssignableFrom(x) && !x.IsInterface && !x.IsAbstract);

            foreach (var type in types)
            {
                var testCase = Activator.CreateInstance(type);

                if (testCase is IBankServiceTestCase testInstance)
                {
                    _testCases.Add(testInstance);
                }
            }
        }

        public async Task<PaymentResponse> ProcessTransaction(PaymentRequest paymentRequest, string IdempotencyKey)
        {
            var existingTransaction = await _context.BankTransactions.AsNoTracking().FirstOrDefaultAsync(x => x.IdempotencyKey == IdempotencyKey);

            if (existingTransaction != null)
            {
                return existingTransaction.BuildResponseFromTransaction("- IdempotencyKey already exists");
            }

            var pendingTransaction = new BankTransaction
            {
                IdempotencyKey = IdempotencyKey,
                CardNumberLastFour = paymentRequest.CardNumber.Substring(paymentRequest.CardNumber.Length - 4, 4),
                Amount = paymentRequest.Amount,

                IsSuccess = false,
                Message = "Pending",
                TransactionId = "PENDING-" + Guid.NewGuid().ToString(),
                TransactionDate = DateTime.UtcNow
            };

            _context.BankTransactions.Add(pendingTransaction);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.ChangeTracker.Clear();

                var concurrentTransaction = await _context.BankTransactions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.IdempotencyKey == IdempotencyKey);

                if (concurrentTransaction != null)
                {
                    return concurrentTransaction.BuildResponseFromTransaction("- Caught by race condition lock");
                }

                throw;
            }

            PaymentResponse? response = null;

            foreach (var testCase in _testCases)
            {
                if (testCase.CanHandle(paymentRequest.CardNumber))
                {
                    response = await testCase.ProcessTest(paymentRequest);
                    break;
                }
            }

            if (response == null)
            {
                response = new PaymentResponse
                {
                    IsSuccess = true,
                    TransactionId = Guid.NewGuid().ToString(),
                    AmountProcessed = paymentRequest.Amount,
                    Message = "Success",
                    DateProcessed = DateTime.UtcNow
                };
            }

            pendingTransaction.IsSuccess = response.IsSuccess;
            pendingTransaction.TransactionDate = response.DateProcessed;
            pendingTransaction.Message = response.Message;
            pendingTransaction.TransactionId = response.TransactionId;

            await _context.SaveChangesAsync();

            return response;
        }
    }
}
