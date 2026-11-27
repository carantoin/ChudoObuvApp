using System.Globalization;

namespace ChudoObuvApp.Models
{
    public class OrderDetailItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int StockItemId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string ManufacturerName { get; set; } = string.Empty;

        public decimal SizeValue { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string ModelDisplay => $"{ManufacturerName} | {ProductName}";

        public string SizeDisplay => SizeValue.ToString("0.#", CultureInfo.InvariantCulture);

        public decimal LineTotal => Quantity * UnitPrice;

        public string UnitPriceFormatted => $"{UnitPrice:N2} ₽";

        public string LineTotalFormatted => $"{LineTotal:N2} ₽";
    }
}
