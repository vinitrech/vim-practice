using System;
using System.Collections.Generic;
using System.Linq;

namespace ShopApp.Services
{
    public class OrderProcessor
    {
        private readonly ILogger _logger;
        private readonly IPaymentGateway _paymentGateway;
        private readonly IEmailService _emailService;
        private readonly IInventoryService _inventoryService;

        public OrderProcessor(
            ILogger logger,
            IPaymentGateway paymentGateway,
            IEmailService emailService,
            IInventoryService inventoryService)
        {
            _logger = logger;
            _paymentGateway = paymentGateway;
            _emailService = emailService;
            _inventoryService = inventoryService;
        }

        public OrderResult Process(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            _logger.Info($"Starting processing for order {order.Id}");

            if (!_inventoryService.CheckStock(order))
            {
                _logger.Info($"Order {order.Id} failed: Out of stock");
                return new OrderResult(false, "Out of stock");
            }

            if (!_paymentGateway.Charge(order))
            {
                _logger.Info($"Order {order.Id} failed: Payment declined");
                return new OrderResult(false, "Payment declined");
            }

            _inventoryService.Deduct(order);
            _emailService.SendConfirmation(order.CustomerEmail);

            _logger.Info($"Order {order.Id} processed successfully");

            return new OrderResult(true, "Success");
        }

        public void Cancel(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            _logger.Info($"Cancelling order {order.Id}");

            _paymentGateway.Refund(order);
            _inventoryService.Restock(order);
            _emailService.SendCancellation(order.CustomerEmail);
        }

        public void CancelAndNotify(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            _logger.Info($"Cancelling order {order.Id}");

            _paymentGateway.Refund(order);
            _emailService.SendHighValueNotification(order.CustomerEmail, order.total);
            _inventoryService.Restock(order);
            _emailService.SendCancellation(order.CustomerEmail);
        }

        public IEnumerable<Order> FilterOrders(IEnumerable<Order> orders, Func<Order, bool> predicate)
        {
            if (orders == null)
                throw new ArgumentNullException(nameof(orders));

            if (predicate == null)
                throw new ArgumentNullException(nameof(predicate));

            return orders.Where(predicate);
        }

        public decimal CalculateTotal(IEnumerable<Order> orders)
        {
            if (orders == null)
                throw new ArgumentNullException(nameof(orders));

            return orders.Sum(o => o.Total);
        }

        public void BulkProcess(IEnumerable<Order> orders)
        {
            foreach (var order in orders)
            {
                try
                {
                    Process(order);
                }
                catch (Exception ex)
                {
                    _logger.Info($"Error processing order {order.Id}: {ex.Message}");
                }
            }
        }

        public void BulkCancel(IEnumerable<Order> orders)
        {
            foreach (var order in orders)
            {
                Cancel(order);
            }
        }

        public void NotifyHighValueOrders(IEnumerable<Order> orders, decimal threshold)
        {
            foreach (var order in orders)
            {
                if (order.Total > threshold)
                {
                    _emailService.SendHighValueNotification(order.CustomerEmail, order.Total);
                }
            }
        }

        private void _archive(Order order)
        {
            _logger.Info($"Archiving order {order.Id}");
        }
    }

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

    public class Order
    {
        public int Id { get; set; }
        public string CustomerEmail { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; }
    }

    public class OrderResult
    {
        public bool Success { get; }
        public string Message { get; }

        public OrderResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }
    }
}
