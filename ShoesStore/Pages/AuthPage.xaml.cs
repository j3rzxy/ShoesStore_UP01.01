using ShoesStore.Database;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShoesStore.Pages
{
    public partial class AuthPage : Page
    {
        public AuthPage()
        {
            InitializeComponent();
        }


        private void Login(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = LogPassBox.Password;

            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Введите логин.");
                LoginBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите пароль.");
                LogPassBox.Focus();
                return;
            }

            try
            {
                var user = Core.Context.Users_
                    .FirstOrDefault(u => u.Login == login);

                if (user == null || user.Password != password)
                {
                    MessageBox.Show("Неверный логин или пароль.");
                    return;
                }

                // Получаем роль непосредственно из таблицы Roles_.
                var role = Core.Context.Roles_
                    .FirstOrDefault(r => r.ID == user.RoleID);

                if (role == null)
                {
                    MessageBox.Show(
                        $"Для пользователя не найдена роль с ID {user.RoleID}.",
                        "Ошибка авторизации",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);

                    return;
                }

                string roleName = role.Name.Trim();

                bool isAdmin = roleName == "Администратор";
                bool isManager = roleName == "Менеджер";

                bool canUseFilters = isAdmin || isManager;

                Core.currentUser = user;

                NavigationService?.Navigate(
                    new ViewPage(true, isAdmin, canUseFilters));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка авторизации: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }


        private void LabelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigationService?.Navigate(new RegisterPage());
        }

        private void GuestButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Core.currentUser = null;

            NavigationService?.Navigate(new ViewPage());
        }
    }
}