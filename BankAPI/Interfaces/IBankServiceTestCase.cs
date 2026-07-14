namespace SinergyIT_Staj.BankAPI.Interfaces
{
    /// <summary>
    /// For bank service cases there will be classes implementing this interface, They will check the ending card numbers 
    /// and execute their own logic like causing intentional delay, or throwing errors like "not enough funds"
    /// This interfaces will be automatically created by the BankServiceProvider via reflection
    /// </summary>
    public interface IBankServiceTestCase
    {
        public bool CanHandle(string cardNumber);
        public Task<PaymentResponse> ProcessTest(PaymentRequest bankTransaction);
    }
}
