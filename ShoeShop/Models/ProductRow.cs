using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ShoeShop.Helpers;

namespace ShoeShop.Models
{
    public class ProductRow
    {
        public Product Product { get; set; }
        public string Category { get; set; }
        public string Manufacturer { get; set; }
        public string Supplier { get; set; }
        public string Unit { get; set; }
        public int Quantity { get; set; }
        public string Sizes { get; set; }
        public string Heading => Category + " | " + Product.Name;
        public string Description => "Артикул: " + Product.Article + "\nОписание: " + Product.Description +
            "\nПроизводитель: " + Manufacturer + "\nПоставщик: " + Supplier;
        public string StockText => "Единица измерения: " + Unit + "\nКоличество на складе: " + Quantity +
            "\nРазмерный ряд: " + Product.SizeRange + "; остатки: " + Sizes;
        public string Price => Product.Price.ToString("N2") + " ₽";
        public string DiscountedPrice => (Product.Price * (100 - Product.Discount) / 100m).ToString("N2") + " ₽";
        public string DiscountText => "Скидка\n" + Product.Discount + "%";
        public bool HasDiscount => Product.Discount > 0;
        public Brush Background => Quantity == 0 ? Brushes.LightBlue :
            Product.Discount > 15 ? Brushes.SeaGreen : Brushes.White;
        public BitmapImage Photo { get; set; }
        public string SearchText => string.Join(" ", Product.Article, Product.Name, Product.Description,
            Category, Manufacturer, Supplier, Unit, Product.SizeRange, Sizes);
    }
}
