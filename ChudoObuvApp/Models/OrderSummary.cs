namespace ChudoObuvApp.Models
{
    public class OrderSummary
    {
        public int Id { get; set; }

        public int OrderNumber { get; set; }

        public DateTime OrderDate { get; set; }

        public int UserId { get; set; }

        public string CustomerFullName { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public int ItemsCount { get; set; }

        public string OrderDateFormatted => OrderDate.ToString("dd.MM.yyyy");

        public string TotalAmountFormatted => $"{TotalAmount:N2} ₽";
    }
}
