using System;
using Newtonsoft.Json;
using OrderApi.Messaging.Receive.Receiver.v1;
using OrderApi.Service.v1.Models;

namespace OrderApi.Messaging
{
    // Graftcode: exposed by gg; its RabbitMQ plugin calls this for each message on the customer queue
    public static class CustomerEvents
    {
        public static string CustomerFullNameUpdated(string customerJson)
        {
            var receiver = CustomerFullNameUpdateReceiver.Current ?? throw new InvalidOperationException("OrderApi is still starting");
            receiver.HandleMessage(JsonConvert.DeserializeObject<UpdateCustomerFullNameModel>(customerJson));
            return "ok";
        }
    }
}
