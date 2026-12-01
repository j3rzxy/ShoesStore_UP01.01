using System;
using System.IO;

namespace ShoesStore.Database
{
    public partial class Products_
    {
        public string FullPhotoPath
        {
            get
            {
                string imagesDir = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Images");

                string placeholder = Path.Combine(
                    imagesDir,
                    "picture.png");

                if (string.IsNullOrWhiteSpace(Photo))
                    return placeholder;

                string fileName = Path.GetFileName(Photo.Trim());

                string fullPath = Path.Combine(
                    imagesDir,
                    fileName);

                if (File.Exists(fullPath))
                    return fullPath;

                return placeholder;
            }
        }

        // Итоговая цена с учетом скидки.
        public decimal FinalPrice
        {
            get
            {
                decimal price = Convert.ToDecimal(Price);
                decimal discount = Convert.ToDecimal(Discount);

                return price * (1 - discount / 100);
            }
        }

        // Есть ли скидка.
        public bool HasDiscount
        {
            get
            {
                return Convert.ToDecimal(Discount) > 0;
            }
        }

        // Скидка превышает 15%.
        public bool IsHighDiscount
        {
            get
            {
                return Convert.ToDecimal(Discount) > 15;
            }
        }

        // Товара нет на складе.
        public bool IsOutOfStock
        {
            get
            {
                return Convert.ToInt32(StockQuantity) <= 0;
            }
        }
    }
}
