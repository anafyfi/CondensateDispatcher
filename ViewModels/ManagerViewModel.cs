using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CondensateDispatcher.Models;
using CondensateDispatcher.Services;

namespace CondensateDispatcher.ViewModels
{
    public class ManagerViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _dbService;
        private readonly User _currentUser;
        private ObservableCollection<Application> _applications;
        private Application _selectedApplication;

        // Поля для создания новой заявки
        private double _newVolume;
        private DateTime _newDeadline;
        private string _newProductType;

        public event PropertyChangedEventHandler PropertyChanged;

        public ManagerViewModel(User currentUser)
        {
            _dbService = new DatabaseService();
            _currentUser = currentUser;
            Applications = new ObservableCollection<Application>();

            CreateApplicationCommand = new RelayCommand(CreateApplication, CanCreateApplication);
            DeleteApplicationCommand = new RelayCommand(DeleteApplication, () => SelectedApplication != null);
            RefreshCommand = new RelayCommand(LoadApplications);

            NewDeadline = DateTime.Now.AddDays(1);
            NewProductType = "СГК";

            LoadApplications();
        }

        public ObservableCollection<Application> Applications
        {
            get => _applications;
            set { _applications = value; OnPropertyChanged(); }
        }

        public Application SelectedApplication
        {
            get => _selectedApplication;
            set { _selectedApplication = value; OnPropertyChanged(); }
        }

        public double NewVolume
        {
            get => _newVolume;
            set { _newVolume = value; OnPropertyChanged(); }
        }

        public DateTime NewDeadline
        {
            get => _newDeadline;
            set { _newDeadline = value; OnPropertyChanged(); }
        }

        public string NewProductType
        {
            get => _newProductType;
            set { _newProductType = value; OnPropertyChanged(); }
        }

        public ICommand CreateApplicationCommand { get; }
        public ICommand DeleteApplicationCommand { get; }
        public ICommand RefreshCommand { get; }

        private bool CanCreateApplication()
        {
            return NewVolume > 0 && NewDeadline > DateTime.Now;
        }

        private void CreateApplication()
        {
            var newApp = new Application
            {
                ManagerID = _currentUser.UserID,
                VolumeRequired = NewVolume,
                ProductType = NewProductType,
                Deadline = NewDeadline,
                Status = "Создана"
            };

            _dbService.AddApplication(newApp);
            LoadApplications();

            // Сбрасываем форму
            NewVolume = 0;
            NewDeadline = DateTime.Now.AddDays(1);
        }

        private void DeleteApplication()
        {
            if (SelectedApplication == null) return;
            _dbService.DeleteApplication(SelectedApplication.ApplicationID);
            LoadApplications();
        }

        private void LoadApplications()
        {
            Applications.Clear();
            foreach (var app in _dbService.GetApplicationsByManager(_currentUser.UserID))
                Applications.Add(app);
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
