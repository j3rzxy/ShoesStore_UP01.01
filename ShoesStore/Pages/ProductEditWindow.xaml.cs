using Microsoft.Win32;
using ShoesStore.Database;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoesStore.Pages
{
    public partial class ProductEditWindow : Window
    {
        private readonly DB_Bulatov_ShoesEntities _context;

        private readonly Products_ _product;

        private readonly bool _isNew;

        private string _selectedImagePath;

        private string _oldImagePath;

        public ProductEditWindow(
            DB_Bulatov_ShoesEntities context,
            Products_ product)
        {
            InitializeComponent();

            _context = context;

            _isNew = product == null;

            _product = product ?? new Products_();

            LoadRelatedData();

            ConfigureForm();
        }

        // Загрузка категорий, производителей и поставщиков.
        private void LoadRelatedData()
        {
            CategoryComboBox.ItemsSource =
                GetRelatedItems("Category_");

            ProducerComboBox.ItemsSource =
                GetRelatedItems("Producers_");

            SupplierComboBox.ItemsSource =
                GetRelatedItems("Suppliers_");

            CategoryComboBox.DisplayMemberPath = "Name";

            ProducerComboBox.DisplayMemberPath = "Name";

            SupplierComboBox.DisplayMemberPath = "Name";
        }

        // Получение связанных справочников через EF6.
        private List<object> GetRelatedItems(string propertyName)
        {
            PropertyInfo navigationProperty =
                typeof(Products_).GetProperty(propertyName);

            if (navigationProperty == null)
            {
                throw new InvalidOperationException(
                    $"Не найдено свойство {propertyName}.");
            }

            Type entityType = navigationProperty.PropertyType;

            MethodInfo setMethod = typeof(DbContext)
                .GetMethods()
                .First(method =>
                    method.Name == "Set" &&
                    method.IsGenericMethod &&
                    method.GetParameters().Length == 0);

            object entitySet = setMethod
                .MakeGenericMethod(entityType)
                .Invoke(_context, null);

            return ((IEnumerable)entitySet)
                .Cast<object>()
                .ToList();
        }

        // Настройка формы для добавления или редактирования.
        private void ConfigureForm()
        {
            ArticlePanel.Visibility =
                typeof(Products_).GetProperty("Article") != null
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (_isNew)
            {
                Title = "Добавление товара";

                WindowTitleTextBlock.Text = "Добавление товара";

                IdTextBlock.Text = "Будет назначен автоматически";

                DiscountTextBox.Text = "0";

                StockTextBox.Text = "0";

                UnitTextBox.Text = "шт.";

                return;
            }

            Title = "Редактирование товара";

            WindowTitleTextBlock.Text = "Редактирование товара";

            IdTextBlock.Text = GetProductId();

            FillForm();
        }

        // Заполнение полей существующими данными.
        private void FillForm()
        {
            ArticleTextBox.Text =
                GetStringValue(_product, "Article");

            ProductNameTextBox.Text =
                GetStringValue(_product, "ProductName");

            DescriptionTextBox.Text =
                GetStringValue(_product, "Description");

            PriceTextBox.Text =
                GetStringValue(_product, "Price");

            UnitTextBox.Text =
                GetStringValue(_product, "Unit");

            StockTextBox.Text =
                GetStringValue(_product, "Stock");

            DiscountTextBox.Text =
                GetStringValue(_product, "Discount");

            CategoryComboBox.SelectedItem =
                GetPropertyValue(_product, "Category_");

            ProducerComboBox.SelectedItem =
                GetPropertyValue(_product, "Producer_");

            SupplierComboBox.SelectedItem =
                GetPropertyValue(_product, "Supplier_");

            _oldImagePath = _product.Photo;

            LoadImagePreview(_oldImagePath);
        }

        // Выбор фотографии.
        private void SelectImageButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Выберите фотографию товара",
                Filter =
                    "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dialog.ShowDialog() != true)
                return;

            _selectedImagePath = dialog.FileName;

            ImagePathTextBlock.Text = _selectedImagePath;

            LoadImagePreview(_selectedImagePath);
        }

        // Сохранение товара.
        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields())
                return;

            string newImagePath = null;

            try
            {
                SetPropertyValue(
                    _product,
                    "ProductName",
                    ProductNameTextBox.Text.Trim());

                SetPropertyValue(
                    _product,
                    "Description",
                    DescriptionTextBox.Text.Trim());

                SetPropertyValue(
                    _product,
                    "Price",
                    ParseDecimal(PriceTextBox.Text));

                SetPropertyValue(
                    _product,
                    "Unit",
                    UnitTextBox.Text.Trim());

                SetPropertyValue(
                    _product,
                    "Stock",
                    int.Parse(StockTextBox.Text));

                SetPropertyValue(
                    _product,
                    "Discount",
                    ParseDecimal(DiscountTextBox.Text));

                SetPropertyValue(
                    _product,
                    "Category_",
                    CategoryComboBox.SelectedItem);

                SetPropertyValue(
                    _product,
                    "Producer_",
                    ProducerComboBox.SelectedItem);

                SetPropertyValue(
                    _product,
                    "Supplier_",
                    SupplierComboBox.SelectedItem);

                PropertyInfo articleProperty =
                    typeof(Products_).GetProperty("Article");

                if (articleProperty != null)
                {
                    SetPropertyValue(
                        _product,
                        "Article",
                        ArticleTextBox.Text.Trim());
                }

                // Сохраняем изображение в папку приложения.
                if (!string.IsNullOrWhiteSpace(_selectedImagePath))
                {
                    string imageDirectory = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Images");

                    Directory.CreateDirectory(imageDirectory);

                    string fileName =
                        "product_" + Guid.NewGuid().ToString("N") + ".jpg";

                    newImagePath = Path.Combine(
                        imageDirectory,
                        fileName);

                    SaveResizedImage(
                        _selectedImagePath,
                        newImagePath);

                    _product.Photo = fileName;
                }

                _context.SaveChanges();

                if (newImagePath != null)
                {
                    DeleteImageFile(_oldImagePath);
                }

                // Удаляем старую фотографию после успешного сохранения.
                if (newImagePath != null)
                {
                    DeleteImageFile(_oldImagePath);
                }

                MessageBox.Show(
                    _isNew
                        ? "Товар успешно добавлен."
                        : "Данные товара успешно изменены.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                // Убираем новую фотографию, если БД не сохранилась.
                if (newImagePath != null)
                {
                    DeleteImageFile(newImagePath);
                }

                // Восстанавливаем состояние контекста после ошибки.
                if (_isNew)
                {
                    _context.Products_.Remove(_product);
                }
                else
                {
                    _context.Entry(_product).Reload();
                }

                MessageBox.Show(
                    $"Не удалось сохранить товар:\n{ex.GetBaseException().Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Проверка введённых значений.
        private bool ValidateFields()
        {
            if (string.IsNullOrWhiteSpace(ProductNameTextBox.Text))
            {
                ShowValidationError("Введите наименование товара.");
                return false;
            }

            if (CategoryComboBox.SelectedItem == null)
            {
                ShowValidationError("Выберите категорию товара.");
                return false;
            }

            if (ProducerComboBox.SelectedItem == null)
            {
                ShowValidationError("Выберите производителя.");
                return false;
            }

            if (SupplierComboBox.SelectedItem == null)
            {
                ShowValidationError("Выберите поставщика.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(UnitTextBox.Text))
            {
                ShowValidationError("Введите единицу измерения.");
                return false;
            }

            decimal price;
            if (!TryParseDecimal(PriceTextBox.Text, out price) || price < 0)
            {
                ShowValidationError("Цена должна быть числом не меньше нуля.");
                return false;
            }

            int stock;
            if (!int.TryParse(StockTextBox.Text, out stock) || stock < 0)
            {
                ShowValidationError(
                    "Количество на складе должно быть целым числом не меньше нуля.");
                return false;
            }

            decimal discount;
            if (!TryParseDecimal(DiscountTextBox.Text, out discount) ||
                discount < 0 || discount > 100)
            {
                ShowValidationError(
                    "Скидка должна находиться в диапазоне от 0 до 100%.");

                return false;
            }

            PropertyInfo articleProperty =
                typeof(Products_).GetProperty("Article");

            if (articleProperty != null &&
                string.IsNullOrWhiteSpace(ArticleTextBox.Text))
            {
                ShowValidationError("Введите артикул товара.");
                return false;
            }

            return true;
        }

        private void ShowValidationError(string message)
        {
            MessageBox.Show(
                message,
                "Проверка данных",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        private static bool TryParseDecimal(
            string value,
            out decimal result)
        {
            return decimal.TryParse(
                value,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out result)
                ||
                decimal.TryParse(
                    value.Replace(',', '.'),
                    NumberStyles.Number,
                    CultureInfo.InvariantCulture,
                    out result);
        }

        private static decimal ParseDecimal(string value)
        {
            decimal.TryParse(
                value.Replace(',', '.'),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal result);

            return result;
        }

        // Изменение значения свойства сущности.
        private static void SetPropertyValue(
            object entity,
            string propertyName,
            object value)
        {
            PropertyInfo property =
                entity.GetType().BaseType.GetProperty(propertyName)
                ?? typeof(Products_).GetProperty(propertyName);

            if (property == null || !property.CanWrite)
                return;

            if (value != null &&
                !property.PropertyType.IsInstanceOfType(value))
            {
                Type targetType =
                    Nullable.GetUnderlyingType(property.PropertyType)
                    ?? property.PropertyType;

                value = Convert.ChangeType(
                    value,
                    targetType,
                    CultureInfo.CurrentCulture);
            }

            property.SetValue(entity, value, null);
        }

        private static object GetPropertyValue(
            object entity,
            string propertyName)
        {
            PropertyInfo property =
                typeof(Products_).GetProperty(propertyName);

            return property?.GetValue(entity, null);
        }

        private static string GetStringValue(
            object entity,
            string propertyName)
        {
            object value = GetPropertyValue(entity, propertyName);

            return Convert.ToString(
                value,
                CultureInfo.CurrentCulture);
        }

        // Определение поля изображения в модели.
        private static PropertyInfo FindImageProperty()
        {
            PropertyInfo[] properties =
                typeof(Products_).GetProperties();

            string[] possibleNames =
            {
                "Photo",
                "PhotoPath",
                "Image",
                "ImagePath",
                "Picture",
                "PicturePath"
            };

            foreach (string name in possibleNames)
            {
                PropertyInfo property = properties.FirstOrDefault(p =>
                    p.Name.Equals(
                        name,
                        StringComparison.OrdinalIgnoreCase) &&
                    p.PropertyType == typeof(string) &&
                    p.CanWrite);

                if (property != null)
                    return property;
            }

            return properties.FirstOrDefault(p =>
                p.PropertyType == typeof(string) &&
                p.CanWrite &&
                p.Name != "FullPhotoPath" &&
                (p.Name.IndexOf(
                    "Photo",
                    StringComparison.OrdinalIgnoreCase) >= 0 ||
                 p.Name.IndexOf(
                    "Image",
                    StringComparison.OrdinalIgnoreCase) >= 0 ||
                 p.Name.IndexOf(
                    "Picture",
                    StringComparison.OrdinalIgnoreCase) >= 0));
        }


        public static string GetStoredImagePath(Products_ product)
        {
            return product?.Photo;
        }

        // Получение пути к фотографии в папке Images.
        private static string ResolveImagePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            if (Path.IsPathRooted(path))
                return path;

            string fileName = Path.GetFileName(
                path.Trim().Replace('\\', '/'));

            return Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Images",
                fileName);
        }

        // Удаление старой фотографии.
        public static void DeleteImageFile(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path))
                    return;

                string fileName = Path.GetFileName(
                    path.Trim().Replace('\\', '/'));

                if (fileName.Equals(
                    "picture.png",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                string fullPath = ResolveImagePath(path);

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось удалить старую фотографию: {ex.Message}",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // Отображение фотографии или заглушки.
        private void LoadImagePreview(string path)
        {
            try
            {
                string fullPath = ResolveImagePath(path);

                if (string.IsNullOrWhiteSpace(fullPath) ||
                    !File.Exists(fullPath))
                {
                    fullPath = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "Images",
                        "picture.png");
                }

                if (!File.Exists(fullPath))
                {
                    PhotoPreview.Source = null;
                    return;
                }

                BitmapImage image = new BitmapImage();

                image.BeginInit();

                image.UriSource = new Uri(fullPath);

                image.CacheOption = BitmapCacheOption.OnLoad;

                image.EndInit();

                PhotoPreview.Source = image;
            }
            catch
            {
                PhotoPreview.Source = null;
            }
        }

        // Сохранение фотографии размером не более 300x200.
        private static void SaveResizedImage(
            string sourcePath,
            string destinationPath)
        {
            BitmapImage image = new BitmapImage();

            image.BeginInit();

            image.UriSource = new Uri(sourcePath);

            image.CacheOption = BitmapCacheOption.OnLoad;

            image.EndInit();

            double scale = Math.Min(
                1.0,
                Math.Min(
                    300.0 / image.PixelWidth,
                    200.0 / image.PixelHeight));

            TransformedBitmap resizedImage =
                new TransformedBitmap(
                    image,
                    new ScaleTransform(scale, scale));

            JpegBitmapEncoder encoder = new JpegBitmapEncoder();

            encoder.QualityLevel = 90;

            encoder.Frames.Add(
                BitmapFrame.Create(resizedImage));

            using (FileStream stream = new FileStream(
                destinationPath,
                FileMode.Create))
            {
                encoder.Save(stream);
            }
        }


        // Получение ID через метаданные EF6.
        private string GetProductId()
        {
            try
            {
                IObjectContextAdapter adapter = _context;

                var objectContext = adapter.ObjectContext;

                System.Data.Entity.Core.Objects.ObjectStateEntry entry;

                if (objectContext.ObjectStateManager.TryGetObjectStateEntry(
                    _product,
                    out entry))
                {
                    if (entry.EntityKey != null)
                    {
                        return string.Join(
                            ", ",
                            entry.EntityKey.EntityKeyValues
                                .Select(k => k.Value.ToString()));
                    }
                }
            }
            catch
            {
                // Для отображения ID достаточно доступных метаданных EF.
            }

            return "Автоматически";
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
