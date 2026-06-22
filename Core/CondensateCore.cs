using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CondensateDispatcher.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CondensateDispatcher.Core
{
    public static class CondensateCore
    {
        /// <summary>
        /// Расчет доступного объема в резервуаре с учетом прогноза притока
        /// </summary>
        public static double CalculateAvailableVolume(double maxVolume, double currentVolume,
            double inflowRate, double hours)
        {
            if (hours < 0)
                throw new ArgumentException("Время не может быть отрицательным", nameof(hours));

            double projectedVolume = currentVolume + (inflowRate * hours);
            return Math.Min(projectedVolume, maxVolume);
        }

        /// <summary>
        /// Валидация заявки на отгрузку
        /// </summary>
        public static bool ValidateShipment(double requestedVolume, double availableVolume)
        {
            if (requestedVolume < 0)
                throw new ArgumentException("Объем не может быть отрицательным", nameof(requestedVolume));

            return requestedVolume <= availableVolume;
        }

        /// <summary>
        /// Генерация расписания налива (алгоритм Bin Packing)
        /// </summary>
        public static List<Shipment> GenerateSchedule(
            List<Application> applications,
            List<Tank> tanks,
            List<Truck> trucks,
            int dispatcherId)
        {
            var schedule = new List<Shipment>();
            var availableTrucks = trucks.Where(t => t.IsActive && !t.IsBusy).ToList();
            var availableTanks = tanks.Where(t => t.IsActive && t.CurrentVolume > 0).ToList();

            // Сортировка заявок по приоритету (срок, затем объем)
            var sortedApplications = applications
                .Where(a => a.Status == "В очереди на планирование" || a.Status == "Создана")
                .OrderBy(a => a.Deadline)
                .ThenByDescending(a => a.VolumeRequired)
                .ToList();

            foreach (var app in sortedApplications)
            {
                bool assigned = false;

                foreach (var truck in availableTrucks.Where(t => !t.IsBusy))
                {
                    foreach (var tank in availableTanks)
                    {
                        double availableVolume = tank.CurrentVolume;
                        double loadVolume = Math.Min(truck.Capacity, availableVolume);

                        if (loadVolume >= app.VolumeRequired * 0.8) // Минимум 80% от заявки
                        {
                            var shipment = new Shipment
                            {
                                ApplicationID = app.ApplicationID,
                                TankID = tank.TankID,
                                TruckID = truck.TruckID,
                                DispatcherID = dispatcherId,
                                PlannedStartTime = DateTime.Now.AddHours(schedule.Count * 2),
                                PlannedVolume = loadVolume,
                                Status = "Запланировано",
                                TankName = tank.TankName,
                                TruckPlate = truck.LicensePlate
                            };

                            schedule.Add(shipment);
                            truck.IsBusy = true;
                            tank.CurrentVolume -= loadVolume;
                            assigned = true;
                            break;
                        }
                    }

                    if (assigned) break;
                }

                if (!assigned)
                {
                    // Заявка не может быть распланирована
                    app.Status = "Ошибка планирования";
                }
            }

            return schedule;
        }

        /// <summary>
        /// Расчет времени до переполнения резервуара
        /// </summary>
        public static double CalculateHoursToFull(Tank tank)
        {
            if (tank.InflowRate <= 0) return double.PositiveInfinity;
            return (tank.MaxVolume - tank.CurrentVolume) / tank.InflowRate;
        }

        /// <summary>
        /// Подсчет критических резервуаров
        /// </summary>
        public static int CountCriticalTanks(List<Tank> tanks)
        {
            return tanks.Count(t => t.FillPercentage >= 90);
        }

        /// <summary>
        /// Подсчет резервуаров с предупреждением
        /// </summary>
        public static int CountWarningTanks(List<Tank> tanks)
        {
            return tanks.Count(t => t.FillPercentage >= 75 && t.FillPercentage < 90);
        }
    }
}
