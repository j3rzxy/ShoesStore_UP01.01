using ShoesStore.Database;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShoesStore.Pages
{
    public partial class ViewPage : Page
    {
        private const string AllProducersOption = "Все производители";

        private readonly bool _isAuthenticated;
        private readonly bool _isAdmin;
        private readonly bool _canUseFilters;
        private readonly DB_Bulatov_ShoesEntities _context;
        private bool _isProductEditorOpen;
        private List<Products_> _allProducts = new List<Products_>();

        private bool _isInitialized;

        public ViewPage(
            bool isAuthenticated = false,
            bool isAdmin = false,
            bool canUseFilters = false)
        {
            InitializeComponent();

            _isAuthenticated = isAuthenticated;
            _isAdmin = isAdmin;
            _canUseFilters = canUseFilters || isAdmin;

            _context = new DB_Bulatov_ShoesEntities();

            ConfigureAccessForUser();
            LoadProducts();

            _isInitialized = true;

            ApplyFiltersAndSort();
        }

        private void ConfigureAccessForUser()
        {
            FilterSortPanel.Visibility = _canUseFilters
                ? Visibility.Visible
                : Visibility.Collapsed;

            FilterSortPanel.IsEnabled = _canUseFilters;

            GuestNoticeTextBlock.Visibility = _isAuthenticated
                ? Visibility.Collapsed
                : Visibility.Visible;

            Visibility adminVisibility = _isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            AddProductButton.Visibility = adminVisibility;
            EditProductButton.Visibility = adminVisibility;
            DeleteProductButton.Visibility = adminVisibility;

            if (!_isAuthenticated)
            {
                ResetControlsWithoutTrigger();
            }

            CurrentUserTextBlock.Text = _isAuthenticated ? Core.currentUser?.FullName ?? "" : "";

            CurrentUserTextBlock.Visibility =
                string.IsNullOrWhiteSpace(CurrentUserTextBlock.Text)
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void LoadProducts()
        {
            try
            {
                string selectedProducer =
                    ProducerComboBox.SelectedItem as string;

                _allProducts = _context.Products_
                    .Include(p => p.Category_)
                    .Include(p => p.Producers_)
                    .Include(p => p.Suppliers_)
                    .ToList();

                var producers = _allProducts
                    .Select(p => p.Producers_?.Name)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct()
                    .OrderBy(name => name)
                    .ToList();

                producers.Insert(0, AllProducersOption);

                ProducerComboBox.ItemsSource = producers;

                ProducerComboBox.SelectedItem =
                    producers.Contains(selectedProducer)
                    ? selectedProducer
                    : AllProducersOption;

            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки товаров: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void FilterOrSortChanged(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized)
                return;

            ApplyFiltersAndSort();
        }
        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_canUseFilters)
                return;

            NavigationService?.Navigate(
                new OrdersPage(_isAdmin));
        }
        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_canUseFilters)
                return;
            ResetControlsWithoutTrigger();
            ApplyFiltersAndSort();
        }

        private void ResetControlsWithoutTrigger()
        {
            bool previousState = _isInitialized;

            _isInitialized = false;

            SearchTextBox.Text = string.Empty;

            if (ProducerComboBox.Items.Count > 0)
                ProducerComboBox.SelectedIndex = 0;

            if (DiscountComboBox.Items.Count > 0)
                DiscountComboBox.SelectedIndex = 0;

            if (SortComboBox.Items.Count > 0)
                SortComboBox.SelectedIndex = 0;

            _isInitialized = previousState;
        }
        private void SetProductsItemsSource(IEnumerable<Products_> products)
        {
            var items = products.ToList();

            ProductsListBox.ItemsSource = null;
            ProductsListBox.Items.Clear();
            ProductsListBox.ItemsSource = items;
        }
        private void OpenProductEditor(Products_ product)
        {
            if (!_isAdmin)
                return;

            if (_isProductEditorOpen)
                return;

            _isProductEditorOpen = true;

            try
            {
                ProductEditWindow window =
                    new ProductEditWindow(_context, product);

                window.Owner = Window.GetWindow(this);

                if (window.ShowDialog() == true)
                {
                    RefreshProducts();
                }
            }
            finally
            {
                _isProductEditorOpen = false;
            }
        }
        private void ApplyFiltersAndSort()
        {
            if (!_canUseFilters)
            {
                SetProductsItemsSource(_allProducts);
                return;
            }

            IEnumerable<Products_> query = _allProducts;

            // 1. Поиск по всем текстовым характеристикам.
            string search = SearchTextBox.Text?.Trim() ?? "";

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    ContainsText(p.Article, search) ||
                    ContainsText(p.ProductName, search) ||
                    ContainsText(p.Description, search) ||
                    ContainsText(p.Category_?.Name, search) ||
                    ContainsText(p.Producers_?.Name, search) ||
                    ContainsText(p.Suppliers_?.Name, search) ||
                    ContainsText(p.Unit, search));
            }

            // 2. Фильтрация по производителю.
            string selectedProducer =
                ProducerComboBox.SelectedItem as string;

            if (!string.IsNullOrEmpty(selectedProducer) &&
                selectedProducer != AllProducersOption)
            {
                query = query.Where(p =>
                    p.Producers_?.Name == selectedProducer);
            }

            // 3. Фильтрация по диапазону скидки.
            string selectedDiscount =
                (DiscountComboBox.SelectedItem as ComboBoxItem)
                ?.Content?.ToString();

            switch (selectedDiscount)
            {
                case "0-11,99%":
                    query = query.Where(p =>
                        Convert.ToDecimal(p.Discount) <= 11.99m);
                    break;

                case "12-18,99%":
                    query = query.Where(p =>
                        Convert.ToDecimal(p.Discount) >= 12m &&
                        Convert.ToDecimal(p.Discount) <= 18.99m);
                    break;

                case "19% и более":
                    query = query.Where(p =>
                        Convert.ToDecimal(p.Discount) >= 19m);
                    break;
            }

            // 4. Сортировка.
            string selectedSort =
                (SortComboBox.SelectedItem as ComboBoxItem)
                ?.Content?.ToString();

            switch (selectedSort)
            {
                case "Цена: по возрастанию":
                    query = query.OrderBy(p => p.Price);
                    break;

                case "Цена: по убыванию":
                    query = query.OrderByDescending(p => p.Price);
                    break;

                case "Остаток: по возрастанию":
                    query = query.OrderBy(p => p.StockQuantity);
                    break;

                case "Остаток: по убыванию":
                    query = query.OrderByDescending(p => p.StockQuantity);
                    break;

                case "Скидка: по возрастанию":
                    query = query.OrderBy(p => p.Discount);
                    break;

                case "Скидка: по убыванию":
                    query = query.OrderByDescending(p => p.Discount);
                    break;

                case "А-Я":
                    query = query.OrderBy(p => p.ProductName);
                    break;

                case "Я-А":
                    query = query.OrderByDescending(p => p.ProductName);
                    break;
            }

            SetProductsItemsSource(query);
        }

        // Проверка вхождения поискового текста без учета регистра.
        private bool ContainsText(string source, string search)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(
                       search,
                       StringComparison.OrdinalIgnoreCase) >= 0;
        }


        // Обновление каталога после изменений.
        private void RefreshProducts()
        {
            LoadProducts();

            ApplyFiltersAndSort();

            ProductsListBox.SelectedItem = null;

            UpdateProductButtons();
        }

        // Добавление товара.
        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProductEditor(null);
        }

        // Редактирование выбранного товара.
        private void EditProductButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedProduct();
        }

        private void EditSelectedProduct()
        {
            Products_ selectedProduct =
                ProductsListBox.SelectedItem as Products_;

            if (selectedProduct == null)
            {
                MessageBox.Show(
                    "Сначала выберите товар.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            OpenProductEditor(selectedProduct);
        }

        // Открытие редактирования двойным щелчком.
        private void ProductsListBox_MouseDoubleClick(
            object sender,
            MouseButtonEventArgs e)
        {
            if (_isAdmin &&
                ProductsListBox.SelectedItem != null)
            {
                EditSelectedProduct();
            }
        }

        // Удаление товара.
        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin)
                return;

            Products_ selectedProduct = ProductsListBox.SelectedItem as Products_;

            if (selectedProduct == null)
            {
                MessageBox.Show(
                    "Выберите товар для удаления.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }
            bool isUsedInOrders = _context.Set<OrderProduct_>().Any(item => item.Article == selectedProduct.Article);

            if (isUsedInOrders)
            {
                MessageBox.Show(
                    "Невозможно удалить данный товар.\n\n" +
                    "Он присутствует в одном или нескольких заказах.\n" +
                    "Сначала необходимо удалить связанные заказы " +
                    "или изменить их состав.",
                    "Удаление запрещено",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }
            MessageBoxResult result = MessageBox.Show(
                $"Вы действительно хотите удалить товар " +
                $"«{selectedProduct.ProductName}»?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            string oldImagePath =
                ProductEditWindow.GetStoredImagePath(selectedProduct);

            try
            {
                _context.Products_.Remove(selectedProduct);

                _context.SaveChanges();

                ProductEditWindow.DeleteImageFile(oldImagePath);

                MessageBox.Show(
                    "Товар успешно удалён.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                RefreshProducts();
            }
            catch (DbUpdateException ex)
            {
                _context.Entry(selectedProduct).State =
                    EntityState.Unchanged;

                MessageBox.Show(
                    "Невозможно удалить товар.\n\n" +
                    "Возможно, он присутствует в одном или нескольких " +
                    "заказах. Удаление таких товаров запрещено.\n\n" +
                    "Подробности: " + ex.GetBaseException().Message,
                    "Ошибка удаления",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                RefreshProducts();
            }
            catch (Exception ex)
            {
                if (_context.Entry(selectedProduct).State ==
                    EntityState.Deleted)
                {
                    _context.Entry(selectedProduct).State =
                        EntityState.Unchanged;
                }

                MessageBox.Show(
                    $"Ошибка удаления товара: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Управление доступностью кнопок по выбору товара.
        private void ProductsListBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            UpdateProductButtons();
        }

        private void UpdateProductButtons()
        {
            bool hasSelection =
                ProductsListBox.SelectedItem is Products_;

            EditProductButton.IsEnabled =
                _isAdmin && hasSelection;

            DeleteProductButton.IsEnabled =
                _isAdmin && hasSelection;
        }
    }
}
