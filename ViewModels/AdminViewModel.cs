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
    public class AdminViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _dbService;
        private ObservableCollection<User> _users;
        private ObservableCollection<Tank> _tanks;
        private ObservableCollection<Truck> _trucks;
        private User _selectedUser;
        private Tank _selectedTank;
        private Truck _selectedTruck;

        public event PropertyChangedEventHandler PropertyChanged;

        public AdminViewModel()
        {
            _dbService = new DatabaseService();
            Users = new ObservableCollection<User>();
            Tanks = new ObservableCollection<Tank>();
            Trucks = new ObservableCollection<Truck>();

            AddUserCommand = new RelayCommand(AddUser);
            EditUserCommand = new RelayCommand(EditUser, () => SelectedUser != null);
            DeleteUserCommand = new RelayCommand(DeleteUser, () => SelectedUser != null);

            AddTankCommand = new RelayCommand(AddTank);
            EditTankCommand = new RelayCommand(EditTank, () => SelectedTank != null);
            DeleteTankCommand = new RelayCommand(DeleteTank, () => SelectedTank != null);

            AddTruckCommand = new RelayCommand(AddTruck);
            EditTruckCommand = new RelayCommand(EditTruck, () => SelectedTruck != null);
            DeleteTruckCommand = new RelayCommand(DeleteTruck, () => SelectedTruck != null);

            LoadData();
        }

        public ObservableCollection<User> Users
        {
            get => _users;
            set { _users = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Tank> Tanks
        {
            get => _tanks;
            set { _tanks = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Truck> Trucks
        {
            get => _trucks;
            set { _trucks = value; OnPropertyChanged(); }
        }

        public User SelectedUser
        {
            get => _selectedUser;
            set { _selectedUser = value; OnPropertyChanged(); }
        }

        public Tank SelectedTank
        {
            get => _selectedTank;
            set { _selectedTank = value; OnPropertyChanged(); }
        }

        public Truck SelectedTruck
        {
            get => _selectedTruck;
            set { _selectedTruck = value; OnPropertyChanged(); }
        }

        public ICommand AddUserCommand { get; }
        public ICommand EditUserCommand { get; }
        public ICommand DeleteUserCommand { get; }

        public ICommand AddTankCommand { get; }
        public ICommand EditTankCommand { get; }
        public ICommand DeleteTankCommand { get; }

        public ICommand AddTruckCommand { get; }
        public ICommand EditTruckCommand { get; }
        public ICommand DeleteTruckCommand { get; }

        private void LoadData()
        {
            Users.Clear();
            foreach (var user in _dbService.GetAllUsers())
                Users.Add(user);

            Tanks.Clear();
            foreach (var tank in _dbService.GetAllTanks())
                Tanks.Add(tank);

            Trucks.Clear();
            foreach (var truck in _dbService.GetAllTrucks())
                Trucks.Add(truck);
        }

        private void AddUser()
        {
            // В реальном приложении здесь будет модальное окно
            var newUser = new User
            {
                FullName = "Новый Пользователь",
                Login = $"user{Users.Count + 1}",
                PasswordHash = "password123",
                RoleID = 1 // Менеджер
            };
            _dbService.AddUser(newUser);
            LoadData();
        }

        private void EditUser()
        {
            if (SelectedUser == null) return;
            // В реальном приложении здесь будет модальное окно редактирования
            SelectedUser.FullName += " (изменено)";
            _dbService.UpdateUser(SelectedUser);
            LoadData();
        }

        private void DeleteUser()
        {
            if (SelectedUser == null) return;
            _dbService.DeleteUser(SelectedUser.UserID);
            LoadData();
        }

        private void AddTank()
        {
            var newTank = new Tank
            {
                TankName = $"РВС-{Tanks.Count + 4}",
                MaxVolume = 3000,
                CurrentVolume = 1000,
                InflowRate = 10,
                IsActive = true
            };
            _dbService.AddTank(newTank);
            LoadData();
        }

        private void EditTank()
        {
            if (SelectedTank == null) return;
            SelectedTank.CurrentVolume += 100;
            _dbService.UpdateTank(SelectedTank);
            LoadData();
        }

        private void DeleteTank()
        {
            if (SelectedTank == null) return;
            _dbService.DeleteTank(SelectedTank.TankID);
            LoadData();
        }

        private void AddTruck()
        {
            var newTruck = new Truck
            {
                LicensePlate = $"А{Trucks.Count + 1}АА 77",
                Capacity = 25,
                Model = "Новая модель",
                IsActive = true
            };
            _dbService.AddTruck(newTruck);
            LoadData();
        }

        private void EditTruck()
        {
            if (SelectedTruck == null) return;
            SelectedTruck.IsActive = !SelectedTruck.IsActive;
            _dbService.UpdateTruck(SelectedTruck);
            LoadData();
        }

        private void DeleteTruck()
        {
            if (SelectedTruck == null) return;
            _dbService.DeleteTruck(SelectedTruck.TruckID);
            LoadData();
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
