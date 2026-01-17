namespace DoAnCoSo.Models
{
    public class ImportRequest
    {
        public int ImportRequestID { get; set; }
        public int ProductID { get; set; }
        public int Quantity { get; set; }
        public int CustomerID { get; set; } // <-- trỏ tới Customers
        public string Status { get; set; } // Pending, Approved, Rejected
        public DateTime RequestDate { get; set; }

        public Customer Customer { get; set; }
        public Product Product { get; set; }
    }
}
