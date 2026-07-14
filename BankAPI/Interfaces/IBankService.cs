using SinergyIT_Staj.Transaction;

namespace SinergyIT_Staj.BankAPI.Interfaces
{
    public class PaymentRequest
    {
        public string CardNumber { get; set; }
        public string CVV { get; set; }
        public string ExpirationDateYear { get; set; }
        public string ExpirationDateMonth { get; set; }
        public decimal Amount { get; set; }
        public string OrderReference { get; set; }
    }

    public class PaymentResponse
    {
        public bool IsSuccess { get; set; }
        public string TransactionId { get; set; }
        public decimal AmountProcessed { get; set; }
        public string Message { get; set; }
        public DateTime DateProcessed { get; set; }
    }

    public interface IBankService
    {
        public Task<PaymentResponse> ProcessTransaction(PaymentRequest bankTransaction, string IdempotencyKey);
    }
}
