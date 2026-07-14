using SinergyIT_Staj.Transaction;

namespace SinergyIT_Staj.BankAPI.Interfaces
{
    public interface IBankService
    {
        public Task<BankTransaction> ProcessTransaction(BankTransaction bankTransaction);
    }
}
