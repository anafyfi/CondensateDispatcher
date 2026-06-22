using System.Windows;
using System.Windows.Controls;
using CondensateDispatcher.ViewModels;
using CondensateDispatcher.Views;

namespace CondensateDispatcher.Views
{
    public partial class MainWindow : Window
    {
        private ManagerViewModel _managerViewModel;
        private DispatcherViewModel _dispatcherViewModel;
        private AdminViewModel _adminViewModel;

        public MainWindow()
        {
            InitializeComponent();

            // Инициализируем ViewModels с тестовыми пользователями
            InitializeViewModels();

            // Устанавливаем роль по умолчанию (Диспетчер)
            RoleSelector.SelectedIndex = 1;
        }

        private void InitializeViewModels()
        {
            // Создаем тестовые пользователи
            var managerUser = new Models.User
            {
                UserID = 1,
                FullName = "Иванов И.И.",
                Login = "ivanov",
                RoleID = 1,
                RoleName = "Менеджер"
            };

            var dispatcherUser = new Models.User
            {
                UserID = 2,
                FullName = "Петров П.П.",
                Login = "petrov",
                RoleID = 2,
                RoleName = "Диспетчер"
            };

            var adminUser = new Models.User
            {
                UserID = 3,
                FullName = "Сидоров С.С.",
                Login = "sidorov",
                RoleID = 3,
                RoleName = "Администратор"
            };

            // Создаем ViewModels
            _managerViewModel = new ManagerViewModel(managerUser);
            _dispatcherViewModel = new DispatcherViewModel(dispatcherUser);
            _adminViewModel = new AdminViewModel();
        }

        private void RoleSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RoleSelector.SelectedItem is ComboBoxItem selectedItem)
            {
                int roleId = int.Parse(selectedItem.Tag.ToString());
                SwitchRole(roleId);
            }
        }

        private void SwitchRole(int roleId)
        {
            string roleName = "";

            switch (roleId)
            {
                case 1: // Менеджер
                    MainContent.Content = new ManagerView
                    {
                        DataContext = _managerViewModel
                    };
                    roleName = "Менеджер (Иванов И.И.)";
                    break;

                case 2: // Диспетчер
                    MainContent.Content = new DispatcherView
                    {
                        DataContext = _dispatcherViewModel
                    };
                    roleName = "Диспетчер (Петров П.П.)";
                    break;

                case 3: // Администратор
                    MainContent.Content = new AdminView
                    {
                        DataContext = _adminViewModel
                    };
                    roleName = "Администратор (Сидоров С.С.)";
                    break;
            }

            CurrentRoleText.Text = roleName;
        }
    }
}