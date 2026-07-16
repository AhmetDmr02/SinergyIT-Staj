using SinergyIT_Staj.BankAPI.Interfaces;

namespace SinergyIT_Staj.BankAPI.Transaction
{
    public class BankTransaction
    {
        public int Id { get; set; }
        public string IdempotencyKey { get; set; }
        public string CardNumberLastFour { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
        public string TransactionId { get; set; }
    }

    public static class BankTransactionExtensions
    {
        public static PaymentResponse BuildResponseFromTransaction(this BankTransaction existingTransaction, string additionalMessage = "")
        {
            return new PaymentResponse
            {
                IsSuccess = existingTransaction.IsSuccess,
                TransactionId = existingTransaction.TransactionId,
                AmountProcessed = existingTransaction.Amount,
                Message = existingTransaction.Message + " " + additionalMessage,
                DateProcessed = existingTransaction.TransactionDate
            };
        }
    }
}