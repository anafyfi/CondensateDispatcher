using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CondensateDispatcher.Models;
using CondensateDispatcher.Services;

namespace CondensateDispatcher.ViewModels
{
    public class DispatcherViewModel : INotifyPropertyChanged
    {
        private readonly DatabaseService _dbService;
        private readonly User _currentUser;
        private ObservableCollection<Tank> _tanks;
        private ObservableCollection<Application> _applications;
        private ObservableCollection<Shipment> _shipments;

        private Tank _selectedTank;
        private Shipment _selectedShipment;
        private double _actualVolume;

        public event PropertyChangedEventHandler PropertyChanged;

        public DispatcherViewModel(User currentUser)
        {
            _dbService = new DatabaseService();
            _currentUser = currentUser;

            Tanks = new ObservableCollection<Tank>();
            Applications = new ObservableCollection<Application>();
            Shipments = new ObservableCollection<Shipment>();

            // Инициализация команд
            GenerateScheduleCommand = new RelayCommand(GenerateSchedule);
            RefreshCommand = new RelayCommand(LoadData);
            ConfirmShipmentCommand = new RelayCommand(ConfirmShipment, () => SelectedShipment != null && ActualVolume > 0);
            GenerateReportCommand = new RelayCommand(GenerateReport);
            // Загружаем данные
            LoadData();
        }

        public ObservableCollection<Tank> Tanks
        {
            get => _tanks;
            set { _tanks = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Application> Applications
        {
            get => _applications;
            set { _applications = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Shipment> Shipments
        {
            get => _shipments;
            set { _shipments = value; OnPropertyChanged(); }
        }

        public Tank SelectedTank
        {
            get => _selectedTank;
            set { _selectedTank = value; OnPropertyChanged(); }
        }

        public Shipment SelectedShipment
        {
            get => _selectedShipment;
            set { _selectedShipment = value; OnPropertyChanged(); }
        }

        public double ActualVolume
        {
            get => _actualVolume;
            set { _actualVolume = value; OnPropertyChanged(); }
        }

        // KPI метрики
        public int TotalApplications => Applications.Count;
        public int CriticalAlerts => Tanks.Count(t => t.FillPercentage > 90);
        public int FreeTrucks => _dbService.GetAllTrucks().Count(t => t.IsActive);
        public double TotalShippedToday => Shipments.Where(s => s.Status == "Отгружено").Sum(s => s.ActualVolume ?? 0);

        public ICommand GenerateScheduleCommand { get; }
        public ICommand ConfirmShipmentCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand GenerateReportCommand { get; }

        private void LoadData()
        {
            // Очищаем коллекции
            Tanks.Clear();
            Applications.Clear();
            Shipments.Clear();

            // Загружаем резервуары
            foreach (var tank in _dbService.GetAllTanks())
            {
                Tanks.Add(tank);
            }

            // Загружаем заявки со статусом "В очереди на планирование"
            var allApplications = _dbService.GetAllApplications();
            foreach (var app in allApplications.Where(a => a.Status == "В очереди на планирование" || a.Status == "Создана"))
            {
                Applications.Add(app);
            }

            // Загружаем отгрузки
            foreach (var shipment in _dbService.GetAllShipments())
            {
                Shipments.Add(shipment);
            }

            // Обновляем KPI
            OnPropertyChanged(nameof(TotalApplications));
            OnPropertyChanged(nameof(CriticalAlerts));
            OnPropertyChanged(nameof(FreeTrucks));
            OnPropertyChanged(nameof(TotalShippedToday));
        }

        private void GenerateSchedule()
        {
            System.Diagnostics.Debug.WriteLine("Генерация расписания...");

            var activeApplications = Applications.Where(a => a.Status == "В очереди на планирование" || a.Status == "Создана").ToList();
            var availableTanks = Tanks.Where(t => t.IsActive && t.FillPercentage < 90).ToList();
            var availableTrucks = _dbService.GetAllTrucks().Where(t => t.IsActive).ToList();

            System.Diagnostics.Debug.WriteLine($"Заявок: {activeApplications.Count}, Резервуаров: {availableTanks.Count}, Машин: {availableTrucks.Count}");

            foreach (var app in activeApplications)
            {
                double remainingVolume = app.VolumeRequired;

                foreach (var tank in availableTanks)
                {
                    if (remainingVolume <= 0) break;

                    double availableVolume = tank.MaxVolume - tank.CurrentVolume;

                    foreach (var truck in availableTrucks)
                    {
                        if (remainingVolume <= 0) break;
                        if (truck.Capacity > availableVolume) continue;

                        double volumeToLoad = Math.Min(truck.Capacity, remainingVolume);

                        var shipment = new Shipment
                        {
                            ApplicationID = app.ApplicationID,
                            TankID = tank.TankID,
                            TruckID = truck.TruckID,
                            DispatcherID = _currentUser.UserID,
                            PlannedStartTime = DateTime.Now.AddHours(1),
                            PlannedVolume = volumeToLoad,
                            Status = "Запланировано"
                        };

                        _dbService.AddShipment(shipment);
                        remainingVolume -= volumeToLoad;

                        System.Diagnostics.Debug.WriteLine($"Создана отгрузка: {truck.LicensePlate}, объем: {volumeToLoad}");
                    }
                }

                // Обновляем статус заявки
                if (remainingVolume <= 0)
                {
                    app.Status = "Запланирована";
                    _dbService.UpdateApplication(app);
                }
            }

            // Перезагружаем данные
            LoadData();

            System.Diagnostics.Debug.WriteLine("Расписание сгенерировано!");
        }

        private void ConfirmShipment()
        {
            if (SelectedShipment == null || ActualVolume <= 0)
            {
                System.Diagnostics.Debug.WriteLine("Не выбрано отгрузка или объем = 0");
                return;
            }

            System.Diagnostics.Debug.WriteLine($"Подтверждение отгрузки: {SelectedShipment.ShipmentID}, объем: {ActualVolume}");

            _dbService.ConfirmShipment(SelectedShipment.ShipmentID, ActualVolume);
            ActualVolume = 0;
            LoadData();
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        private void GenerateReport()
        {
            System.Text.StringBuilder report = new System.Text.StringBuilder();

            report.AppendLine("=== ОТЧЁТ ДИСПЕТЧЕРА ===\n");
            report.AppendLine($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n");

            // Статистика по резервуарам
            report.AppendLine("📦 РЕЗЕРВУАРЫ:");
            report.AppendLine("-------------------");
            foreach (var tank in Tanks)
            {
                report.AppendLine($"{tank.TankName}: {tank.CurrentVolume:F0}/{tank.MaxVolume:F0} м³ ({tank.FillPercentage:F0}%) - {tank.Status}");
            }

            // Статистика по отгрузкам
            report.AppendLine($"\n📊 ОТГРУЗКИ:");
            report.AppendLine("-------------------");
            report.AppendLine($"Всего отгрузок: {Shipments.Count}");
            report.AppendLine($"Запланировано: {Shipments.Count(s => s.Status == "Запланировано")}");
            report.AppendLine($"Отгружено: {Shipments.Count(s => s.Status == "Отгружено")}");

            double totalVolume = Shipments.Where(s => s.Status == "Отгружено").Sum(s => s.ActualVolume ?? 0);
            report.AppendLine($"\nОбщий объём отгружено: {totalVolume:F1} м³");

            // Свободные машины
            var trucks = _dbService.GetAllTrucks();
            report.AppendLine($"\n🚚 АВТОПАРК:");
            report.AppendLine("-------------------");
            report.AppendLine($"Всего машин: {trucks.Count}");
            report.AppendLine($"Активных: {trucks.Count(t => t.IsActive)}");

            // Показать отчёт
            System.Windows.MessageBox.Show(report.ToString(), "Отчёт диспетчера",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
    }
}