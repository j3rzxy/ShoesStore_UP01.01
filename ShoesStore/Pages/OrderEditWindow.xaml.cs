using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using ShoesStore.Database;

namespace ShoesStore.Pages
{
    public partial class OrderEditWindow : Window
    {
        private readonly DB_Bulatov_ShoesEntities _context =
            Core.Context;

        private Orders_ _order;

        private readonly bool _isNew;

        public OrderEditWindow(Orders_ order = null)
        {
            InitializeComponent();

            _isNew = order == null;

            _order = order;

            LoadReferenceData();

            ConfigureForm();
        }

        // Загрузка справочников.
        private void LoadReferenceData()
        {
            CustomerComboBox.ItemsSource = _context.Set<Users_>()
                .Where(u => u.RoleID == 3)
                .OrderBy(u => u.FullName)
                .ToList();

            CustomerComboBox.DisplayMemberPath = "FullName";
            CustomerComboBox.SelectedValuePath = "ID";

            StatusComboBox.ItemsSource =
                _context.Set<OrderStatus_>()
                    .OrderBy(s => s.ID)
                    .ToList();

            StatusComboBox.DisplayMemberPath = "Name";
            StatusComboBox.SelectedValuePath = "ID";

            PickupPointComboBox.ItemsSource =
                _context.Set<OPP_>()
                    .OrderBy(p => p.Address)
                    .ToList();

            PickupPointComboBox.DisplayMemberPath = "Address";
            PickupPointComboBox.SelectedValuePath = "ID";
        }

        // Настройка формы.
        private void ConfigureForm()
        {
            if (_isNew)
            {
                Title = "Добавление заказа";

                WindowTitleTextBlock.Text = "Добавление заказа";

                OrderIdTextBlock.Text = "Будет назначен автоматически";

                OrderDatePicker.SelectedDate = DateTime.Today;

                DeliveryDatePicker.SelectedDate =
                    DateTime.Today.AddDays(1);

                StatusComboBox.SelectedItem =
                    ((List<OrderStatus_>)StatusComboBox.ItemsSource)
                    .FirstOrDefault(s => s.Name == "Новый")
                    ?? StatusComboBox.Items
                        .Cast<OrderStatus_>()
                        .FirstOrDefault();

                if (CustomerComboBox.Items.Count > 0)
                    CustomerComboBox.SelectedIndex = 0;

                if (PickupPointComboBox.Items.Count > 0)
                    PickupPointComboBox.SelectedIndex = 0;

                int nextCode =
                    (_context.Set<Orders_>()
                        .Select(o => (int?)o.GetCode)
                        .Max() ?? 900) + 1;

                GetCodeTextBlock.Text = nextCode.ToString();

                return;
            }

            Title = "Редактирование заказа";

            WindowTitleTextBlock.Text = "Редактирование заказа";

            OrderIdTextBlock.Text = _order.ID.ToString();

            GetCodeTextBlock.Text = _order.GetCode.ToString();

            OrderDatePicker.SelectedDate = _order.OrderDate;

            DeliveryDatePicker.SelectedDate = _order.DeliveryDate;

            CustomerComboBox.SelectedValue = _order.UserID;

            StatusComboBox.SelectedValue = _order.StatusID;

            PickupPointComboBox.SelectedValue = _order.OPP_;

            // Загружаем все артикулы существующего заказа.
            var orderItems = _context.Set<OrderProduct_>()
                .Where(p => p.OrderID == _order.ID)
                .ToList();

            ArticlesTextBox.Text = string.Join(
                Environment.NewLine,
                orderItems.Select(p =>
                    p.Article + ", " + p.Quantity));
        }

        // Проверка и разбор состава заказа.
        private bool TryGetOrderItems(
            out List<OrderLineInput> orderItems)
        {
            orderItems = new List<OrderLineInput>();

            string[] lines = ArticlesTextBox.Text
                .Split(new[] { '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length == 0)
            {
                MessageBox.Show(
                    "Добавьте хотя бы один товар в заказ.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return false;
            }

            foreach (string line in lines)
            {
                string[] parts = line.Split(',');

                if (parts.Length != 2)
                {
                    MessageBox.Show(
                        $"Неверный формат строки:\n{line}\n\n" +
                        "Используйте формат: А112Т4, 2",
                        "Ошибка состава заказа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return false;
                }

                string article = parts[0].Trim();

                int quantity;

                if (string.IsNullOrWhiteSpace(article) ||
                    !int.TryParse(parts[1].Trim(), out quantity) ||
                    quantity <= 0)
                {
                    MessageBox.Show(
                        $"Проверьте артикул и количество:\n{line}",
                        "Ошибка состава заказа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return false;
                }

                // Проверяем наличие артикула в каталоге.
                bool productExists = _context.Set<Products_>()
                    .Any(p => p.Article == article);

                if (!productExists)
                {
                    MessageBox.Show(
                        $"Товар с артикулом «{article}» не найден.\n" +
                        "Проверьте правильность введённого артикула.",
                        "Товар не найден",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return false;
                }

                orderItems.Add(new OrderLineInput
                {
                    Article = article,
                    Quantity = quantity
                });
            }

            return true;
        }

        // Сохранение заказа.
        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (CustomerComboBox.SelectedValue == null ||
                StatusComboBox.SelectedValue == null ||
                PickupPointComboBox.SelectedValue == null)
            {
                MessageBox.Show(
                    "Выберите клиента, статус и пункт выдачи.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!OrderDatePicker.SelectedDate.HasValue ||
                !DeliveryDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show(
                    "Укажите дату заказа и дату выдачи.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            DateTime orderDate =
                OrderDatePicker.SelectedDate.Value.Date;

            DateTime deliveryDate =
                DeliveryDatePicker.SelectedDate.Value.Date;

            if (deliveryDate < orderDate)
            {
                MessageBox.Show(
                    "Дата выдачи не может быть раньше даты заказа.",
                    "Проверка дат",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            List<OrderLineInput> orderItems;

            if (!TryGetOrderItems(out orderItems))
                return;

            using (var transaction =
                _context.Database.BeginTransaction())
            {
                try
                {
                    int orderId;

                    if (_isNew)
                    {
                        _order = new Orders_
                        {
                            OrderDate = orderDate,
                            DeliveryDate = deliveryDate,
                            UserID = Convert.ToInt32(
                                CustomerComboBox.SelectedValue),
                            OPPID = Convert.ToInt32(
                                PickupPointComboBox.SelectedValue),
                            StatusID = Convert.ToInt32(
                                StatusComboBox.SelectedValue),
                            GetCode = Convert.ToInt32(
                                GetCodeTextBlock.Text)
                        };

                        _context.Set<Orders_>().Add(_order);

                        // Сначала сохраняем заказ для получения ID.
                        _context.SaveChanges();

                        orderId = _order.ID;
                    }
                    else
                    {
                        orderId = _order.ID;

                        _order.OrderDate = orderDate;
                        _order.DeliveryDate = deliveryDate;

                        _order.UserID = Convert.ToInt32(
                            CustomerComboBox.SelectedValue);

                        _order.OPPID = Convert.ToInt32(
                            PickupPointComboBox.SelectedValue);

                        _order.StatusID = Convert.ToInt32(
                            StatusComboBox.SelectedValue);
                    }

                    // При редактировании заменяем состав заказа.
                    if (!_isNew)
                    {
                        var oldItems = _context.Set<OrderProduct_>()
                            .Where(p => p.OrderID == orderId)
                            .ToList();

                        _context.Set<OrderProduct_>()
                            .RemoveRange(oldItems);
                    }

                    // Добавляем новые позиции заказа.
                    foreach (OrderLineInput item in orderItems)
                    {
                        var product = _context.Set<Products_>()
                            .First(p => p.Article == item.Article);

                        _context.Set<OrderProduct_>().Add(
                            new OrderProduct_
                            {
                                OrderID = orderId,
                                Article = item.Article,
                                Quantity = item.Quantity,
                                Orders_ = _order,
                                Products_ = product
                            });
                    }

                    _context.SaveChanges();

                    transaction.Commit();

                    MessageBox.Show(
                        _isNew
                            ? "Заказ успешно добавлен."
                            : "Заказ успешно изменён.",
                        "Информация",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    DialogResult = true;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();

                    MessageBox.Show(
                        "Не удалось сохранить заказ:\n" +
                        ex.GetBaseException().Message,
                        "Ошибка сохранения",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private class OrderLineInput
        {
            public string Article { get; set; }

            public int Quantity { get; set; }
        }
    }
}
