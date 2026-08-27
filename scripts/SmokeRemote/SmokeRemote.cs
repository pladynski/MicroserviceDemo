using System;
using System.Diagnostics;
using OrderApi.Messaging.Receive.Clients;

/// <summary>
/// Separate-process caller. Talks to customer Graftcode node over WS via
/// the OrderApi CustomerClient. Must not load CustomerFacade / CustomerContext.
/// </summary>
public static class SmokeRemote
{
    public static int Main(string[] args)
    {
        var callerPid = Process.GetCurrentProcess().Id;
        var customerHost = Env("CUSTOMER_GRAFT_HOST", "ws://127.0.0.1:19080/ws");
        Console.WriteLine("== Graftcode min smoke (remote customer node, original store) ==");
        Console.WriteLine("caller pid          = " + callerPid);
        Console.WriteLine("customer host       = " + customerHost);

        var customer = new CustomerClient(customerHost);

        var customerPid = customer.HostPid();
        Console.WriteLine("customer.HostPid()  = " + customerPid);

        if (customerPid == callerPid)
        {
            Fail("customer.HostPid() equals caller pid — call stayed in-process");
        }

        const string wolfgang = "9f35b48d-cb87-4783-bfdb-21e36012930a";
        var valid = customer.IsValidCustomerId(wolfgang);
        var missing = customer.IsValidCustomerId("00000000-0000-0000-0000-000000000000");
        Console.WriteLine("CustomerClient.IsValidCustomerId(Wolfgang) = " + valid);
        Console.WriteLine("CustomerClient.IsValidCustomerId(missing)  = " + missing);
        if (!valid)
        {
            Fail("expected seeded Wolfgang Ofner to be valid");
        }
        if (missing)
        {
            Fail("missing customer id should not exist in Customer store");
        }

        var one = customer.GetCustomerById(wolfgang);
        Console.WriteLine("CustomerClient.GetCustomerById = " + one.FirstName + " " + one.LastName + " id=" + one.Id);
        if (one.FirstName != "Wolfgang" || one.LastName != "Ofner")
        {
            Fail("expected seeded Wolfgang Ofner, got " + one.FirstName + " " + one.LastName);
        }

        Console.WriteLine("REMOTE PROOF: caller pid=" + callerPid + " customer pid=" + customerPid
            + " — CustomerClient crossed WS to another process.");
        Console.WriteLine("SMOKE TEST PASSED");
        return 0;
    }

    private static string Env(string key, string fallback)
    {
        var value = Environment.GetEnvironmentVariable(key);
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }
        return value.Trim();
    }

    private static void Fail(string message)
    {
        Console.WriteLine("SMOKE TEST FAILED: " + message);
        throw new InvalidOperationException(message);
    }
}
