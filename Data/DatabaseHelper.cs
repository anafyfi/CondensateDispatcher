using System;
using System.IO;
using Microsoft.Data.Sqlite;
using CondensateDispatcher.Models;
using System.Collections.ObjectModel;
using System.Windows;

namespace CondensateDispatcher.Data
{
    public class DatabaseHelper  // Добавлено public
    {
        private readonly string _connectionString;

        public DatabaseHelper()
        {
            // Используем папку AppData для базы данных
            string appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "CondensateDispatcher");

            if (!Directory.Exists(appDataPath))
            {
                Directory.CreateDirectory(appDataPath);
            }

            string dbPath = Path.Combine(appDataPath, "condensate.db");
            _connectionString = $"Data Source={dbPath}";

            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();

                var createTablesCommand = connection.CreateCommand();
                createTablesCommand.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Roles (
                        RoleID INTEGER PRIMARY KEY AUTOINCREMENT,
                        RoleName TEXT NOT NULL UNIQUE
                    );

                    CREATE TABLE IF NOT EXISTS Users (
                        UserID INTEGER PRIMARY KEY AUTOINCREMENT,
                        FullName TEXT NOT NULL,
                        Login TEXT NOT NULL UNIQUE,
                        PasswordHash TEXT NOT NULL,
                        RoleID INTEGER NOT NULL,
                        FOREIGN KEY(RoleID) REFERENCES Roles(RoleID)
                    );

                    CREATE TABLE IF NOT EXISTS Tanks (
                        TankID INTEGER PRIMARY KEY AUTOINCREMENT,
                        TankName TEXT NOT NULL UNIQUE,
                        MaxVolume REAL NOT NULL,
                        CurrentVolume REAL NOT NULL DEFAULT 0.0 CHECK(CurrentVolume >= 0),
                        InflowRate REAL NOT NULL DEFAULT 0.0,
                        IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0, 1))
                    );

                    CREATE TABLE IF NOT EXISTS Trucks (
                        TruckID INTEGER PRIMARY KEY AUTOINCREMENT,
                        LicensePlate TEXT NOT NULL UNIQUE,
                        Capacity REAL NOT NULL CHECK(Capacity > 0),
                        Model TEXT,
                        IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0, 1))
                    );

                    CREATE TABLE IF NOT EXISTS Applications (
                        ApplicationID INTEGER PRIMARY KEY AUTOINCREMENT,
                        ManagerID INTEGER NOT NULL,
                        VolumeRequired REAL NOT NULL CHECK(VolumeRequired > 0),
                        ProductType TEXT NOT NULL DEFAULT 'СГК',
                        Deadline TEXT NOT NULL,
                        Status TEXT NOT NULL DEFAULT 'Создана' 
                            CHECK(Status IN ('Создана', 'В очереди на планирование', 'Запланирована', 
                                            'В процессе налива', 'Отгружена', 'Закрыта', 
                                            'Ошибка планирования', 'Отменена')),
                        CreatedAt TEXT NOT NULL DEFAULT(datetime('now')),
                        FOREIGN KEY(ManagerID) REFERENCES Users(UserID)
                    );

                    CREATE TABLE IF NOT EXISTS Shipments (
                        ShipmentID INTEGER PRIMARY KEY AUTOINCREMENT,
                        ApplicationID INTEGER NOT NULL,
                        TankID INTEGER NOT NULL,
                        TruckID INTEGER NOT NULL,
                        DispatcherID INTEGER NOT NULL,
                        PlannedStartTime TEXT NOT NULL,
                        PlannedVolume REAL NOT NULL CHECK(PlannedVolume > 0),
                        Status TEXT NOT NULL DEFAULT 'Запланировано' 
                            CHECK(Status IN ('Запланировано', 'В процессе', 'Отгружено')),
                        ActualStartTime TEXT,
                        ActualEndTime TEXT,
                        ActualVolume REAL CHECK(ActualVolume >= 0),
                        FOREIGN KEY(ApplicationID) REFERENCES Applications(ApplicationID) ON DELETE CASCADE,
                        FOREIGN KEY(TankID) REFERENCES Tanks(TankID),
                        FOREIGN KEY(TruckID) REFERENCES Trucks(TruckID),
                        FOREIGN KEY(DispatcherID) REFERENCES Users(UserID)
                    );

                    -- Индексы для производительности
                    CREATE INDEX IF NOT EXISTS idx_applications_status ON Applications(Status);
                    CREATE INDEX IF NOT EXISTS idx_shipments_application ON Shipments(ApplicationID);
                    CREATE INDEX IF NOT EXISTS idx_shipments_tank ON Shipments(TankID);
                    CREATE INDEX IF NOT EXISTS idx_users_role ON Users(RoleID);
                ";
                createTablesCommand.ExecuteNonQuery();

                // Проверяем и заполняем данные
                SeedData(connection);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка инициализации базы данных:\n{ex.Message}",
                    "Критическая ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                throw;
            }
        }

        private void SeedData(SqliteConnection connection)
        {
            var checkCommand = connection.CreateCommand();

            // Роли
            checkCommand.CommandText = "SELECT COUNT(*) FROM Roles";
            if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
            {
                var insertRoles = connection.CreateCommand();
                insertRoles.CommandText = @"
                    INSERT INTO Roles (RoleName) VALUES ('Менеджер'), ('Диспетчер'), ('Администратор');
                ";
                insertRoles.ExecuteNonQuery();
            }

            // Пользователи
            checkCommand.CommandText = "SELECT COUNT(*) FROM Users";
            if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
            {
                var insertUsers = connection.CreateCommand();
                insertUsers.CommandText = @"
                    INSERT INTO Users (FullName, Login, PasswordHash, RoleID) VALUES 
                    ('Иванов И.И.', 'ivanov', 'hash_manager_123', 1),
                    ('Петров П.П.', 'petrov', 'hash_dispatch_456', 2),
                    ('Сидоров С.С.', 'sidorov', 'hash_admin_789', 3);
                ";
                insertUsers.ExecuteNonQuery();
            }

            // Резервуары
            checkCommand.CommandText = "SELECT COUNT(*) FROM Tanks";
            if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
            {
                var insertTanks = connection.CreateCommand();
                insertTanks.CommandText = @"
                    INSERT INTO Tanks (TankName, MaxVolume, CurrentVolume, InflowRate) VALUES 
                    ('РВС-1', 5000.0, 3200.0, 15.5),
                    ('РВС-2', 5000.0, 4850.0, 12.0),
                    ('РВС-3', 2000.0, 500.0, 8.0);
                ";
                insertTanks.ExecuteNonQuery();
            }

            // Автоцистерны
            checkCommand.CommandText = "SELECT COUNT(*) FROM Trucks";
            if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
            {
                var insertTrucks = connection.CreateCommand();
                insertTrucks.CommandText = @"
                    INSERT INTO Trucks (LicensePlate, Capacity, Model) VALUES 
                    ('А123БВ77', 30.0, 'Scania R400'),
                    ('Е456ОП77', 40.0, 'Volvo FH16'),
                    ('К789НР77', 20.0, 'KAMAZ-65115');
                ";
                insertTrucks.ExecuteNonQuery();
            }

            // Заявки - ИСПРАВЛЕНО: используем полное имя таблицы
            checkCommand.CommandText = "SELECT COUNT(*) FROM Applications";
            if (Convert.ToInt32(checkCommand.ExecuteScalar()) == 0)
            {
                var insertApplications = connection.CreateCommand();
                insertApplications.CommandText = @"
                    INSERT INTO Applications (ManagerID, VolumeRequired, ProductType, Deadline, Status) VALUES 
                    (1, 60.0, 'СГК', '2026-06-20 18:00:00', 'В очереди на планирование'),
                    (1, 40.0, 'СГК', '2026-06-21 12:00:00', 'Создана');
                ";
                insertApplications.ExecuteNonQuery();
            }
        }

        // Методы получения данных
        public ObservableCollection<Role> GetRoles()
        {
            var roles = new ObservableCollection<Role>();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT RoleID, RoleName FROM Roles";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    roles.Add(new Role
                    {
                        RoleID = reader.GetInt32(0),
                        RoleName = reader.GetString(1)
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения ролей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return roles;
        }

        public ObservableCollection<User> GetUsers()
        {
            var users = new ObservableCollection<User>();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT u.UserID, u.FullName, u.Login, u.PasswordHash, u.RoleID, r.RoleName
                    FROM Users u JOIN Roles r ON u.RoleID = r.RoleID
                ";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    users.Add(new User
                    {
                        UserID = reader.GetInt32(0),
                        FullName = reader.GetString(1),
                        Login = reader.GetString(2),
                        PasswordHash = reader.GetString(3),
                        RoleID = reader.GetInt32(4),
                        RoleName = reader.GetString(5)
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return users;
        }

        public ObservableCollection<Tank> GetTanks()
        {
            var tanks = new ObservableCollection<Tank>();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT TankID, TankName, MaxVolume, CurrentVolume, InflowRate, IsActive FROM Tanks";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    tanks.Add(new Tank
                    {
                        TankID = reader.GetInt32(0),
                        TankName = reader.GetString(1),
                        MaxVolume = reader.GetDouble(2),
                        CurrentVolume = reader.GetDouble(3),
                        InflowRate = reader.GetDouble(4),
                        IsActive = reader.GetInt32(5) == 1
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения резервуаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return tanks;
        }

        public ObservableCollection<Truck> GetTrucks()
        {
            var trucks = new ObservableCollection<Truck>();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT TruckID, LicensePlate, Capacity, Model, IsActive FROM Trucks";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    trucks.Add(new Truck
                    {
                        TruckID = reader.GetInt32(0),
                        LicensePlate = reader.GetString(1),
                        Capacity = reader.GetDouble(2),
                        Model = reader.IsDBNull(3) ? "" : reader.GetString(3),
                        IsActive = reader.GetInt32(4) == 1
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения автоцистерн: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return trucks;
        }

        public ObservableCollection<Models.Application> GetApplications()  // ИСПРАВЛЕНО: полное имя
        {
            var applications = new ObservableCollection<Models.Application>();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT ApplicationID, ManagerID, VolumeRequired, ProductType, Deadline, Status, CreatedAt FROM Applications";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    applications.Add(new Models.Application
                    {
                        ApplicationID = reader.GetInt32(0),
                        ManagerID = reader.GetInt32(1),
                        VolumeRequired = reader.GetDouble(2),
                        ProductType = reader.GetString(3),
                        Deadline = DateTime.Parse(reader.GetString(4)),
                        Status = reader.GetString(5),
                        CreatedAt = DateTime.Parse(reader.GetString(6))
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return applications;
        }

        public ObservableCollection<Shipment> GetShipments()
        {
            var shipments = new ObservableCollection<Shipment>();
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    SELECT s.ShipmentID, s.ApplicationID, s.TankID, s.TruckID, s.DispatcherID,
                           s.PlannedStartTime, s.PlannedVolume, s.Status,
                           t.TankName, tr.LicensePlate, u.FullName,
                           s.ActualVolume
                    FROM Shipments s
                    JOIN Tanks t ON s.TankID = t.TankID
                    JOIN Trucks tr ON s.TruckID = tr.TruckID
                    JOIN Users u ON s.DispatcherID = u.UserID
                ";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    shipments.Add(new Shipment
                    {
                        ShipmentID = reader.GetInt32(0),
                        ApplicationID = reader.GetInt32(1),
                        TankID = reader.GetInt32(2),
                        TruckID = reader.GetInt32(3),
                        DispatcherID = reader.GetInt32(4),
                        PlannedStartTime = DateTime.Parse(reader.GetString(5)),
                        PlannedVolume = reader.GetDouble(6),
                        Status = reader.GetString(7),
                        TankName = reader.GetString(8),
                        TruckPlate = reader.GetString(9),
                        DispatcherName = reader.GetString(10),
                        ActualVolume = reader.IsDBNull(11) ? (double?)null : reader.GetDouble(11)
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения отгрузок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return shipments;
        }

        // Методы обновления данных
        public void UpdateTankVolume(int tankId, double newVolume)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "UPDATE Tanks SET CurrentVolume = @volume WHERE TankID = @id";
                command.Parameters.Add(new SqliteParameter("@volume", SqliteType.Real) { Value = newVolume });
                command.Parameters.Add(new SqliteParameter("@id", SqliteType.Integer) { Value = tankId });
                command.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления объема резервуара: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public void UpdateApplicationStatus(int applicationId, string status)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "UPDATE Applications SET Status = @status WHERE ApplicationID = @id";
                command.Parameters.Add(new SqliteParameter("@status", SqliteType.Text) { Value = status });
                command.Parameters.Add(new SqliteParameter("@id", SqliteType.Integer) { Value = applicationId });
                command.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления статуса заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public void AddShipment(Shipment shipment)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Shipments (ApplicationID, TankID, TruckID, DispatcherID, 
                                          PlannedStartTime, PlannedVolume, Status)
                    VALUES (@appId, @tankId, @truckId, @dispId, @startTime, @volume, @status)
                ";
                command.Parameters.Add(new SqliteParameter("@appId", SqliteType.Integer) { Value = shipment.ApplicationID });
                command.Parameters.Add(new SqliteParameter("@tankId", SqliteType.Integer) { Value = shipment.TankID });
                command.Parameters.Add(new SqliteParameter("@truckId", SqliteType.Integer) { Value = shipment.TruckID });
                command.Parameters.Add(new SqliteParameter("@dispId", SqliteType.Integer) { Value = shipment.DispatcherID });
                command.Parameters.Add(new SqliteParameter("@startTime", SqliteType.Text) { Value = shipment.PlannedStartTime });
                command.Parameters.Add(new SqliteParameter("@volume", SqliteType.Real) { Value = shipment.PlannedVolume });
                command.Parameters.Add(new SqliteParameter("@status", SqliteType.Text) { Value = shipment.Status });
                command.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления отгрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public void DeleteUser(int userId)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM Users WHERE UserID = @id";
                command.Parameters.Add(new SqliteParameter("@id", SqliteType.Integer) { Value = userId });
                command.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления пользователя: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public void AddUser(User user)
        {
            try
            {
                using var connection = new SqliteConnection(_connectionString);
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = @"
                    INSERT INTO Users (FullName, Login, PasswordHash, RoleID)
                    VALUES (@fullName, @login, @password, @roleId)
                ";
                command.Parameters.Add(new SqliteParameter("@fullName", SqliteType.Text) { Value = user.FullName });
                command.Parameters.Add(new SqliteParameter("@login", SqliteType.Text) { Value = user.Login });
                command.Parameters.Add(new SqliteParameter("@password", SqliteType.Text) { Value = user.PasswordHash });
                command.Parameters.Add(new SqliteParameter("@roleId", SqliteType.Integer) { Value = user.RoleID });
                command.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления пользователя: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}