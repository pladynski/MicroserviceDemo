using System;
using Hypertube.Netcore.Sdk;
using Hypertube.Netcore.Utils.ConnectionData;
using Microsoft.Extensions.Options;
using OrderApi.Messaging.Receive.Options.v1;
using OrderApi.Service.v1.Models;

namespace OrderApi.Messaging.Receive.Clients
{
    /// <summary>
    /// Order-side customer client. Public methods keep the same shape as the
    /// original RabbitMQ consumer so <see cref="Receiver.v1.CustomerFullNameUpdateReceiver"/>
    /// still compiles; internals call the remote customer node's Graftcode
    /// facade (<c>CustomerFacade</c>) over WebSocket — analogous to the original
    /// RabbitMQ / HTTP host. Customer data lives only on that node.
    /// </summary>
    public class CustomerClient
    {
        private const string Facade = "CustomerApi.Service.CustomerFacade";

        private readonly string _customerGraftHost;
        private readonly object _lock = new object();
        private InvocationContext _facade;

        public CustomerClient(IOptions<CustomerGraftConfiguration> options)
            : this(options != null && options.Value != null && !string.IsNullOrWhiteSpace(options.Value.Host)
                ? options.Value.Host
                : "ws://127.0.0.1:19080/ws")
        {
        }

        public CustomerClient(string customerGraftHost)
        {
            _customerGraftHost = string.IsNullOrWhiteSpace(customerGraftHost)
                ? "ws://127.0.0.1:19080/ws"
                : customerGraftHost;
            Console.WriteLine("Customer Graftcode host " + _customerGraftHost);
        }

        private InvocationContext FacadeContext()
        {
            if (_facade != null)
            {
                return _facade;
            }

            lock (_lock)
            {
                if (_facade == null)
                {
                    Console.WriteLine("Opening Graftcode WS to customer at " + _customerGraftHost);
                    _facade = RuntimeBridge.WebSocket(new WsConnectionData(_customerGraftHost))
                        .Netcore()
                        .GetType(Facade)
                        .Execute();
                }
            }

            return _facade;
        }

        /// <summary>PID of the remote customer process (not this process).</summary>
        public int HostPid()
        {
            var value = FacadeContext().InvokeStaticMethod("HostPid").Execute().GetValue();
            return Convert.ToInt32(value);
        }

        public bool IsValidCustomerId(string customerId)
        {
            var value = FacadeContext().InvokeStaticMethod("IsValidCustomerId", customerId).Execute().GetValue();
            return Convert.ToBoolean(value);
        }

        public UpdateCustomerFullNameModel GetCustomerById(string customerId)
        {
            var one = FacadeContext().InvokeStaticMethod("GetCustomerById", customerId).Execute();
            return ToUpdateModel(one);
        }

        public UpdateCustomerFullNameModel[] GetCustomers()
        {
            var result = FacadeContext().InvokeStaticMethod("GetCustomers").Execute();
            var size = Convert.ToInt32(result.GetSize().Execute().GetValue());
            var list = new UpdateCustomerFullNameModel[size];
            for (var i = 0; i < size; i++)
            {
                list[i] = ToUpdateModel(result.GetIndex(i).Execute());
            }

            return list;
        }

        private static UpdateCustomerFullNameModel ToUpdateModel(InvocationContext customer)
        {
            var id = Convert.ToString(customer.GetInstanceField("Id").Execute().GetValue());
            var firstName = Convert.ToString(customer.GetInstanceField("FirstName").Execute().GetValue());
            var lastName = Convert.ToString(customer.GetInstanceField("LastName").Execute().GetValue());
            return new UpdateCustomerFullNameModel
            {
                Id = Guid.Parse(id),
                FirstName = firstName,
                LastName = lastName
            };
        }
    }
}
