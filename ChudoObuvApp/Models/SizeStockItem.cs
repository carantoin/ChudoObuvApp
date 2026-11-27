using System.Globalization;

namespace ChudoObuvApp.Models
{
    public class SizeStockItem
    {
        public int StockItemId { get; set; }

        public int SizeId { get; set; }

        public decimal SizeValue { get; set; }

        public int AvailableQuantity { get; set; }

        public string SizeDisplay => SizeValue.ToString("0.#", CultureInfo.InvariantCulture);

        public string SelectionLabel => $"Размер {SizeDisplay} (доступно: {AvailableQuantity} шт.)";

        public override string ToString() => SelectionLabel;
    }
}
