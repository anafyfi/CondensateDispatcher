using System.Windows;
using System.Windows.Controls;
using CondensateDispatcher.ViewModels;

namespace CondensateDispatcher.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();

            // Подписываемся на изменение пароля
            PasswordBox.PasswordChanged += PasswordBox_PasswordChanged;
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Передаем пароль в ViewModel
            if (DataContext is LoginViewModel viewModel)
            {
                viewModel.Password = PasswordBox.Password;
            }
        }

        // ДОБАВЬТЕ ЭТОТ МЕТОД:
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            // Вызываем команду из ViewModel
            if (DataContext is LoginViewModel viewModel)
            {
                if (viewModel.LoginCommand.CanExecute(null))
                {
                    viewModel.LoginCommand.Execute(null);
                }
            }
        }
    }
}