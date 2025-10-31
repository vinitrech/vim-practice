
    public interface ILogger
    {
        void Log(string message);
    }

    public interface IPaymentGateway
    {
        bool Charge(Order order);
        void Refund(Order order);
    }

    public interface IEmailService
    {
        void SendConfirmation(string email);
        void SendCancellation(string email);
        void SendHighValueNotification(string email, decimal total);
    }

    public interface IInventoryService
    {
        bool CheckStock(Order order);
        void Deduct(Order order);
        void Restock(Order order);
    }

