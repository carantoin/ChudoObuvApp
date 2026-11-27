using System.Globalization;

namespace ChudoObuvApp.Models
{
    public class ProductCatalogItem
    {
        public int Id { get; set; }

        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public int SubcategoryId { get; set; }

        public string SubcategoryName { get; set; } = string.Empty;

        public int ManufacturerId { get; set; }

        public string ManufacturerName { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? ImagePath { get; set; }

        public string DisplayImagePath { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Composition { get; set; } = string.Empty;

        public decimal BasePrice { get; set; }

        public int DiscountPercent { get; set; }

        public decimal FinalPrice { get; set; }

        public int TotalStockQuantity { get; set; }

        public string StockStatusText { get; set; } = "мало";

        public bool IsLowStockHighlight { get; set; }

        public List<SizeStockItem> AvailableSizes { get; set; } = new List<SizeStockItem>();

        public List<decimal> AllSizeRange { get; set; } = new List<decimal>();

        public bool HasDiscount => DiscountPercent > 0;

        public string TitleHeader => $"{ManufacturerName} | {Name}";

        public string CategoryDisplay => $"Категория: {CategoryName}";

        public string StockDisplay => $"Количество: {StockStatusText}";

        public string CompositionDisplay => $"Состав: {Composition}";

        public string BasePriceFormatted => $"{BasePrice:N2} ₽";

        public string FinalPriceFormatted => $"{FinalPrice:N2} ₽";

        public string AllSizeRangeDisplay
        {
            get
            {
                if (AllSizeRange.Count == 0)
                {
                    return "Не указан";
                }

                IEnumerable<string> formatted = AllSizeRange.Select(
                    size => size.ToString("0.#", CultureInfo.InvariantCulture));
                return string.Join(", ", formatted);
            }
        }

        public string AvailableSizesSummary
        {
            get
            {
                List<SizeStockItem> inStock = AvailableSizes
                    .Where(item => item.AvailableQuantity > 0)
                    .ToList();

                if (inStock.Count == 0)
                {
                    return "Нет в наличии";
                }

                IEnumerable<string> labels = inStock.Select(
                    item => $"{item.SizeDisplay} ({item.AvailableQuantity} шт.)");
                return string.Join(", ", labels);
            }
        }
    }
}
