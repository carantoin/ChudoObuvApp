using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChudoObuvApp.Models
{
    public partial class CartOrderItem : ObservableObject
    {
        public int StockItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string ManufacturerName { get; set; } = string.Empty;

        public decimal SizeValue { get; set; }

        public int MaxAvailableQuantity { get; set; }

        public decimal UnitPrice { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(LineTotal))]
        [NotifyPropertyChangedFor(nameof(LineTotalFormatted))]
        private int _quantity;

        public string ModelDisplay => $"{ManufacturerName} | {ProductName}";

        public string SizeDisplay => SizeValue.ToString("0.#", CultureInfo.InvariantCulture);

        public decimal LineTotal => Quantity * UnitPrice;

        public string UnitPriceFormatted => $"{UnitPrice:N2} ₽";

        public string LineTotalFormatted => $"{LineTotal:N2} ₽";
    }
}
