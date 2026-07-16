using SinergyIT_Staj.BankAPI.Interfaces;

namespace SinergyIT_Staj.BankAPI.TestCases
{
    /// <summary>
    /// This class will mock a timeout error
    /// </summary>
    public class TimeoutCase : IBankServiceTestCase
    {
        public bool CanHandle(string cardNumber)
        {
            return cardNumber.EndsWith("1234");
        }

        public async Task<PaymentResponse> ProcessTest(PaymentRequest bankTransaction)
        {
            return new PaymentResponse { IsSuccess = false, TransactionId = "Transaction Timeout " + Guid.NewGuid().ToString(),
                AmountProcessed = 0, Message = "Timeout Error", DateProcessed = DateTime.UtcNow };
        }
    }
}
