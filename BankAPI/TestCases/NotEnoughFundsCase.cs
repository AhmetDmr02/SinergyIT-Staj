using SinergyIT_Staj.BankAPI.Interfaces;

namespace SinergyIT_Staj.BankAPI.TestCases
{
    /// <summary>
    /// This class will mock a not enough funds error
    /// </summary>
    public class NotEnoughFundsCase : IBankServiceTestCase
    {
        public bool CanHandle(string cardNumber)
        {
            return cardNumber.EndsWith("0000");
        }

        public async Task<PaymentResponse> ProcessTest(PaymentRequest bankTransaction)
        {
            return new PaymentResponse 
            { IsSuccess = false, TransactionId = "Not enough funds " + Guid.NewGuid().ToString(),
                AmountProcessed = 0, Message = "Not enough funds", DateProcessed = DateTime.UtcNow };
        }
    }
}
