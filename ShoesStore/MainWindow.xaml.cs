using ShoesStore.Database;
using ShoesStore.Pages;
using System.Windows;

namespace ShoesStore
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new AuthPage());
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame != null && MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                "Вернуться на экран авторизации?",
                "Выход",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            Core.currentUser = null;

            MainFrame.Navigate(new AuthPage());
        }
        void WindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите выйти?", "Message", MessageBoxButton.YesNo) == MessageBoxResult.No)
            { e.Cancel = true; }
            else { e.Cancel = false; }
        }
    }
}
