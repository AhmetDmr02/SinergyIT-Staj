using SinergyIT_Staj.BankAPI.Transaction;

namespace SinergyIT_Staj.BankAPI.Interfaces
{
    public interface IBankDatabaseWrapper
    {
        /// <summary>
        /// I Made this wrapper interface is made so I can easily mock the database in xunit tests
        /// </summary>
        public Task AddAsync(BankTransaction transaction);
        public Task SaveChangesAsync();
        public void ClearChangeTracker();
        public Task<BankTransaction> GetByIdempotencyKey(string idempotencyKey);
    }
}
