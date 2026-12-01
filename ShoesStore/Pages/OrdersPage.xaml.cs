using ShoesStore.Database;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShoesStore.Pages
{
    public partial class OrdersPage : Page
    {
        private readonly bool _isAdmin;

        private readonly DB_Bulatov_ShoesEntities _context =
            Core.Context;

        public OrdersPage(bool isAdmin)
        {
            InitializeComponent();

            _isAdmin = isAdmin;

            ConfigureAccess();

            LoadOrders();
        }

        // Настройка доступа.
        private void ConfigureAccess()
        {
            Visibility visibility = _isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            AddOrderButton.Visibility = visibility;
            EditOrderButton.Visibility = visibility;
            DeleteOrderButton.Visibility = visibility;

            CurrentUserTextBlock.Text =
                Core.currentUser?.FullName ?? "";

            CurrentUserTextBlock.Visibility =
                _context != null &&
                Core.currentUser != null
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        // Загрузка заказов и связанных данных.
        private void LoadOrders()
        {
            try
            {
                var orders = _context.Set<Orders_>()
                    .Include(o => o.OPP_)
                    .Include(o => o.OrderStatus_)
                    .Include(o => o.Users_)
                    .Include(o => o.OrderProduct_)
                    .OrderByDescending(o => o.OrderDate)
                    .ToList();

                List<OrderRow> rows = orders.Select(o =>
                    new OrderRow
                    {
                        Order = o,

                        Articles = o.OrderProduct_.Any()
                            ? string.Join(
                                ", ",
                                o.OrderProduct_.Select(p =>
                                    p.Article + " × " + p.Quantity))
                            : "Нет товаров",

                        Status = o.OrderStatus_?.Name ?? "Не указан",

                        PickupAddress = o.OPP_?.Address ?? "Не указан",

                        CustomerName = o.Users_?.FullName ?? "Не указан",

                        OrderDateText =
                            o.OrderDate.ToString("dd.MM.yyyy"),

                        DeliveryDateText =
                            o.DeliveryDate.ToString("dd.MM.yyyy")
                    }).ToList();

                OrdersListBox.ItemsSource = rows;

                UpdateButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки заказов:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Добавление заказа.
        private void AddOrderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!_isAdmin)
                return;

            OrderEditWindow window = new OrderEditWindow();

            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        // Редактирование заказа.
        private void EditOrderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            EditSelectedOrder();
        }

        private void EditSelectedOrder()
        {
            if (!_isAdmin)
                return;

            OrderRow selected =
                OrdersListBox.SelectedItem as OrderRow;

            if (selected == null)
            {
                MessageBox.Show(
                    "Выберите заказ для редактирования.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            OrderEditWindow window =
                new OrderEditWindow(selected.Order);

            window.Owner = Window.GetWindow(this);

            if (window.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        // Двойной щелчок открывает редактирование.
        private void OrdersListBox_MouseDoubleClick(
            object sender,
            MouseButtonEventArgs e)
        {
            if (_isAdmin &&
                OrdersListBox.SelectedItem != null)
            {
                EditSelectedOrder();
            }
        }

        // Удаление заказа.
        private void DeleteOrderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!_isAdmin)
                return;

            OrderRow selected =
                OrdersListBox.SelectedItem as OrderRow;

            if (selected == null)
            {
                MessageBox.Show(
                    "Выберите заказ для удаления.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Удалить заказ №{selected.Order.ID}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            using (var transaction =
                _context.Database.BeginTransaction())
            {
                try
                {
                    Orders_ order = selected.Order;

                    List<OrderProduct_> items =
                        _context.Set<OrderProduct_>()
                            .Where(p => p.OrderID == order.ID)
                            .ToList();

                    // Сначала удаляем товары заказа.
                    _context.Set<OrderProduct_>().RemoveRange(items);

                    // Затем сам заказ.
                    _context.Set<Orders_>().Remove(order);

                    _context.SaveChanges();

                    transaction.Commit();

                    MessageBox.Show(
                        "Заказ успешно удалён.",
                        "Информация",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    LoadOrders();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();

                    MessageBox.Show(
                        $"Ошибка удаления заказа:\n{ex.GetBaseException().Message}",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    LoadOrders();
                }
            }
        }

        private void OrdersListBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool hasSelection =
                OrdersListBox.SelectedItem is OrderRow;

            EditOrderButton.IsEnabled =
                _isAdmin && hasSelection;

            DeleteOrderButton.IsEnabled =
                _isAdmin && hasSelection;
        }

        private void BackButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        // Модель для отображения карточки заказа.
        private class OrderRow
        {
            public Orders_ Order { get; set; }

            public string Articles { get; set; }

            public string Status { get; set; }

            public string PickupAddress { get; set; }

            public string CustomerName { get; set; }

            public string OrderDateText { get; set; }

            public string DeliveryDateText { get; set; }
        }
    }
}
