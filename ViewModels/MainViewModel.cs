using System.ComponentModel;
using System.Runtime.CompilerServices;
using CondensateDispatcher.Models;

namespace CondensateDispatcher.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private User _currentUser;
        private object _currentViewModel;
        private bool _isLoggedIn;

        public event PropertyChangedEventHandler PropertyChanged;

        public MainViewModel()
        {
            IsLoggedIn = false;
            CurrentViewModel = new LoginViewModel();
        }

        public User CurrentUser
        {
            get => _currentUser;
            set
            {
                _currentUser = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(UserRole));
            }
        }

        public object CurrentViewModel
        {
            get => _currentViewModel;
            set { _currentViewModel = value; OnPropertyChanged(); }
        }

        public bool IsLoggedIn
        {
            get => _isLoggedIn;
            set { _isLoggedIn = value; OnPropertyChanged(); }
        }

        public string UserRole => CurrentUser?.RoleName ?? "";

        public void OnLoginSuccessful(User user)
        {
            CurrentUser = user;
            IsLoggedIn = true;
            InitializeViewModel();
        }

        public void Logout()
        {
            CurrentUser = null;
            CurrentViewModel = new LoginViewModel();
            IsLoggedIn = false;
        }

        // ДОБАВЬТЕ ЭТОТ МЕТОД:
        public void RefreshData()
        {
            // Пересоздаем текущую ViewModel для обновления данных
            if (CurrentUser != null)
            {
                InitializeViewModel();
            }
        }

        private void InitializeViewModel()
        {
            if (CurrentUser == null) return;

            switch (CurrentUser.RoleID)
            {
                case 1: // Менеджер
                    CurrentViewModel = new ManagerViewModel(CurrentUser);
                    break;
                case 2: // Диспетчер
                    CurrentViewModel = new DispatcherViewModel(CurrentUser);
                    break;
                case 3: // Администратор
                    CurrentViewModel = new AdminViewModel();
                    break;
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}