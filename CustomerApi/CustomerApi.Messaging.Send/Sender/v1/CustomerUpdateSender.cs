using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using CustomerApi.Domain.Entities;
using CustomerApi.Messaging.Send.Options.v1;
using graft.nuget.OrderApi.Messaging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RabbitMQ.Client;

namespace CustomerApi.Messaging.Send.Sender.v1
{
    public class CustomerUpdateSender : ICustomerUpdateSender
    {
        private readonly string _hostname;
        private readonly string _password;
        private readonly string _queueName;
        private readonly string _username;
        private IConnection _connection;

        public CustomerUpdateSender(IOptions<RabbitMqConfiguration> rabbitMqOptions)
        {
            _queueName = rabbitMqOptions.Value.QueueName;
            _hostname = rabbitMqOptions.Value.Hostname;
            _username = rabbitMqOptions.Value.UserName;
            _password = rabbitMqOptions.Value.Password;

            // Graftcode: OrderApi graft calls travel over the same broker and queue (RabbitMQ plugin, request/reply)
            graft.nuget.OrderApi.GraftConfig.SetConfig(JsonConvert.SerializeObject(new { configurations = new Dictionary<string, object>
            {
                ["graft.nuget.OrderApi"] = new { plugin = new { name = "RabbitmqPlugin", host = _hostname, port = 5672,
                    queue = _queueName, user = _username, password = _password, vhost = "/" } },
            } }));

            CreateConnection();
        }

        public void SendCustomer(Customer customer)
        {
            if (ConnectionExists())
            {
                using (var channel = _connection.CreateModel())
                {
                    channel.QueueDeclare(queue: _queueName, durable: false, exclusive: false, autoDelete: false, arguments: null);

                    var json = JsonConvert.SerializeObject(customer);

                    // Graftcode: not awaited, so the update request still does not wait on OrderApi
                    Task.Run(() => CustomerEvents.CustomerFullNameUpdated(json)).ContinueWith(call =>
                        Console.WriteLine($"Could not update the customer name in OrderApi: {call.Exception?.GetBaseException().Message}"),
                        TaskContinuationOptions.OnlyOnFaulted);
                }
            }
        }

        private void CreateConnection()
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _hostname,
                    UserName = _username,
                    Password = _password
                };
                _connection = factory.CreateConnection();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Could not create connection: {ex.Message}");
            }
        }

        private bool ConnectionExists()
        {
            if (_connection != null)
            {
                return true;
            }

            CreateConnection();

            return _connection != null;
        }
    }
}