using System;
using System.Diagnostics;
using System.Linq;
using CustomerApi.Data.Database;
using CustomerApi.Data.Repository.v1;
using CustomerApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomerApi.Service
{
    /// <summary>
    /// Public Graftcode contract for Customer. Wraps the original EF
    /// <see cref="CustomerContext"/> / <see cref="CustomerRepository"/> store
    /// in this process (same entities as the REST CustomerApi).
    /// </summary>
    public class CustomerFacade
    {
        private static readonly object Lock = new object();
        private static CustomerContext _context;
        private static CustomerRepository _repository;

        public static int HostPid()
        {
            return Process.GetCurrentProcess().Id;
        }

        private static CustomerRepository Store()
        {
            if (_repository != null)
            {
                return _repository;
            }

            lock (Lock)
            {
                if (_repository != null)
                {
                    return _repository;
                }

                var options = new DbContextOptionsBuilder<CustomerContext>()
                    .UseInMemoryDatabase("CustomerGraftStore")
                    .Options;
                _context = new CustomerContext(options);
                _context.Customer.AddRange(
                    new Customer
                    {
                        Id = Guid.Parse("9f35b48d-cb87-4783-bfdb-21e36012930a"),
                        FirstName = "Wolfgang",
                        LastName = "Ofner",
                        Birthday = new DateTime(1989, 11, 23),
                        Age = 30
                    },
                    new Customer
                    {
                        Id = Guid.Parse("654b7573-9501-436a-ad36-94c5696ac28f"),
                        FirstName = "Darth",
                        LastName = "Vader",
                        Birthday = new DateTime(1977, 05, 25),
                        Age = 43
                    },
                    new Customer
                    {
                        Id = Guid.Parse("971316e1-4966-4426-b1ea-a36c9dde1066"),
                        FirstName = "Son",
                        LastName = "Goku",
                        Birthday = new DateTime(1937, 04, 16),
                        Age = 83
                    });
                _context.SaveChanges();
                _repository = new CustomerRepository(_context);
                Console.WriteLine("[customer pid=" + HostPid() + "] EF InMemory Customer store ready");
                return _repository;
            }
        }

        private static CustomerDto ToDto(Customer customer)
        {
            return new CustomerDto
            {
                Id = customer.Id.ToString(),
                FirstName = customer.FirstName,
                LastName = customer.LastName,
                Birthday = customer.Birthday.HasValue ? customer.Birthday.Value.ToString("yyyy-MM-dd") : string.Empty,
                Age = customer.Age ?? 0
            };
        }

        public static bool IsValidCustomerId(string id)
        {
            Console.WriteLine("[customer pid=" + HostPid() + "] IsValidCustomerId(" + id + ")");
            Guid guid;
            if (!Guid.TryParse(id, out guid))
            {
                return false;
            }

            var customer = Store().GetCustomerByIdAsync(guid, default).GetAwaiter().GetResult();
            return customer != null;
        }

        public static CustomerDto GetCustomerById(string id)
        {
            Console.WriteLine("[customer pid=" + HostPid() + "] GetCustomerById(" + id + ")");
            Guid guid;
            if (!Guid.TryParse(id, out guid))
            {
                throw new ArgumentException("Customer not found: " + id);
            }

            var customer = Store().GetCustomerByIdAsync(guid, default).GetAwaiter().GetResult();
            if (customer == null)
            {
                throw new ArgumentException("Customer not found: " + id);
            }

            return ToDto(customer);
        }

        public static CustomerDto[] GetCustomers()
        {
            Console.WriteLine("[customer pid=" + HostPid() + "] GetCustomers()");
            return Store().GetAll().ToArray().Select(ToDto).ToArray();
        }

        public static CustomerDto CreateCustomer(string firstName, string lastName, string birthday)
        {
            DateTime? bday = null;
            if (!string.IsNullOrWhiteSpace(birthday))
            {
                DateTime parsed;
                if (DateTime.TryParse(birthday, out parsed))
                {
                    bday = parsed;
                }
            }

            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                FirstName = firstName,
                LastName = lastName,
                Birthday = bday,
                Age = bday.HasValue ? (int)((DateTime.UtcNow - bday.Value).TotalDays / 365.25) : 0
            };
            var saved = Store().AddAsync(customer).GetAwaiter().GetResult();
            return ToDto(saved);
        }

        public static CustomerDto UpdateCustomer(string id, string firstName, string lastName, string birthday)
        {
            Guid guid;
            if (!Guid.TryParse(id, out guid))
            {
                throw new ArgumentException("Customer not found: " + id);
            }

            var customer = Store().GetCustomerByIdAsync(guid, default).GetAwaiter().GetResult();
            if (customer == null)
            {
                throw new ArgumentException("Customer not found: " + id);
            }

            customer.FirstName = firstName;
            customer.LastName = lastName;
            if (!string.IsNullOrWhiteSpace(birthday))
            {
                DateTime parsed;
                if (DateTime.TryParse(birthday, out parsed))
                {
                    customer.Birthday = parsed;
                    customer.Age = (int)((DateTime.UtcNow - parsed).TotalDays / 365.25);
                }
            }

            var saved = Store().UpdateAsync(customer).GetAwaiter().GetResult();
            return ToDto(saved);
        }
    }
}
