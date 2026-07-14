namespace SinergyIT_Staj.Transaction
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
}