using OrderApi.Messaging.Receive.Clients;
using OrderApi.Service.v1.Models;
using OrderApi.Service.v1.Services;

namespace OrderApi.Messaging.Receive.Receiver.v1
{
    /// <summary>
    /// Original RabbitMQ consumer class name kept. Internals now call the
    /// remote Customer Graftcode facade via <see cref="CustomerClient"/>
    /// (ws://127.0.0.1:19080/ws by default) instead of RabbitMQ.
    /// </summary>
    public class CustomerFullNameUpdateReceiver
    {
        private readonly ICustomerNameUpdateService _customerNameUpdateService;
        private readonly CustomerClient _customerClient;

        public CustomerFullNameUpdateReceiver(ICustomerNameUpdateService customerNameUpdateService, CustomerClient customerClient)
        {
            _customerNameUpdateService = customerNameUpdateService;
            _customerClient = customerClient;
        }

        /// <summary>
        /// Fetch the customer from the remote Customer process and update
        /// denormalized names on orders. Replaces the RabbitMQ message handler.
        /// </summary>
        public void RefreshFromRemote(string customerId)
        {
            var update = _customerClient.GetCustomerById(customerId);
            HandleMessage(update);
        }

        public void HandleMessage(UpdateCustomerFullNameModel updateCustomerFullNameModel)
        {
            _customerNameUpdateService.UpdateCustomerNameInOrders(updateCustomerFullNameModel);
        }
    }
}
