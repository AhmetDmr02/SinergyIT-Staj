using SinergyIT_Staj.BankAPI.Interfaces;
using SinergyIT_Staj.DbContexts;
using SinergyIT_Staj.Transaction;

namespace SinergyIT_Staj.BankAPI.BankServiceProvider
{
    public class BankServiceProvider : IBankService
    {
        private BankDbContext _context;

        public BankServiceProvider(BankDbContext context)
        {
            _context = context;
        }

        public Task<BankTransaction> ProcessTransaction(BankTransaction bankTransaction)
        {
            //TODO Idempotency Control

            //TODO Bank Stuff

            return null;
        }
    }
}
