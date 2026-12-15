using System;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UPsystP
{
    public class ProductCardModel
    {
        private const string PlaceholderUri = "pack://application:,,,/Assets/picture.png";
        private const string AssetsUriPrefix = "pack://application:,,,/Assets/";

        public ProductCardModel(Product product)
        {
            Source = product;
            Article = product.article ?? string.Empty;
            Name = product.name ?? string.Empty;
            Category = product.category ?? string.Empty;
            Description = string.IsNullOrEmpty(product.description) ? "—" : product.description;
            Manufacturer = product.manufacturer ?? string.Empty;
            Supplier = product.supplier ?? string.Empty;
            Unit = product.unit ?? string.Empty;
            Price = product.price;
            Discount = product.discount ?? 0;
            TotalQuantity = product.Product_Stock != null ? product.Product_Stock.Sum(s => s.quantity) : 0;
            Photo = ResolvePhoto(product);
        }

        public Product Source { get; }
        public string Article { get; }
        public string Name { get; }
        public string Category { get; }
        public string Description { get; }
        public string Manufacturer { get; }
        public string Supplier { get; }
        public string Unit { get; }
        public decimal Price { get; }
        public int Discount { get; }
        public int TotalQuantity { get; }
        public ImageSource Photo { get; }

        public decimal FinalPrice
        {
            get { return Math.Round(Price * (100 - Discount) / 100m, 2); }
        }

        public bool HasDiscount
        {
            get { return Discount > 0; }
        }

        public bool IsOutOfStock
        {
            get { return TotalQuantity <= 0; }
        }

        public bool IsHighDiscount
        {
            get { return Discount > 15; }
        }

        public Brush CardBackground
        {
            get
            {
                if (IsHighDiscount) return new SolidColorBrush(Color.FromRgb(0x2E, 0x8B, 0x57));
                if (IsOutOfStock) return new SolidColorBrush(Color.FromRgb(0xAD, 0xD8, 0xE6));
                return Brushes.White;
            }
        }

        public Brush TextForeground
        {
            get { return IsHighDiscount ? Brushes.White : Brushes.Black; }
        }

        private static ImageSource ResolvePhoto(Product product)
        {
            ImageSource placeholder = LoadImage(PlaceholderUri);

            if (product.Medium == null
                || string.IsNullOrEmpty(product.Medium.file_name)
                || string.IsNullOrEmpty(product.Medium.file_extension))
            {
                return placeholder;
            }

            string uri = AssetsUriPrefix + product.Medium.file_name + "." + product.Medium.file_extension;
            return LoadImage(uri) ?? placeholder;
        }

        private static ImageSource LoadImage(string uriString)
        {
            try
            {
                BitmapImage bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(uriString, UriKind.RelativeOrAbsolute);
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }
    }
}