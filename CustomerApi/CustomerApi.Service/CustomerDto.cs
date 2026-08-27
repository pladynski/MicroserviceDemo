namespace CustomerApi.Service
{
    /// <summary>
    /// Portable Graftcode DTO for customers (primitives + string only).
    /// </summary>
    public class CustomerDto
    {
        public string Id;
        public string FirstName;
        public string LastName;
        public string Birthday;
        public int Age;
    }
}
