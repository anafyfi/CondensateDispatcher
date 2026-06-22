using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SQLite;
using CondensateDispatcher.Models;

namespace CondensateDispatcher.Services
{
    public class DatabaseService
    {
        private string connectionString = "Data Source=condensate.db;Version=3;";

        public DatabaseService()
        {
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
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
                        Status TEXT NOT NULL DEFAULT 'Создана',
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
                        Status TEXT NOT NULL DEFAULT 'Запланировано',
                        ActualStartTime TEXT,
                        ActualEndTime TEXT,
                        ActualVolume REAL CHECK(ActualVolume >= 0),
                        FOREIGN KEY(ApplicationID) REFERENCES Applications(ApplicationID) ON DELETE CASCADE,
                        FOREIGN KEY(TankID) REFERENCES Tanks(TankID),
                        FOREIGN KEY(TruckID) REFERENCES Trucks(TruckID),
                        FOREIGN KEY(DispatcherID) REFERENCES Users(UserID)
                    );
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }

                // Добавляем тестовые данные, если таблицы пустые
                InsertTestDataIfEmpty(conn);
            }
        }

        private void InsertTestDataIfEmpty(SQLiteConnection conn)
        {
            using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Roles", conn))
            {
                long count = (long)cmd.ExecuteScalar();
                if (count == 0)
                {
                    string insertSql = @"
                        INSERT INTO Roles(RoleName) VALUES ('Менеджер'), ('Диспетчер'), ('Администратор');
                        
                        INSERT INTO Users(FullName, Login, PasswordHash, RoleID) VALUES
                        ('Иванов И.И.', 'ivanov', 'manager123', 1),
                        ('Петров П.П.', 'petrov', 'dispatcher123', 2),
                        ('Сидоров С.С.', 'sidorov', 'admin123', 3);
                        
                        INSERT INTO Tanks(TankName, MaxVolume, CurrentVolume, InflowRate) VALUES
                        ('РВС-1', 5000.0, 3200.0, 15.5),
                        ('РВС-2', 5000.0, 4850.0, 12.0),
                        ('РВС-3', 2000.0, 500.0, 8.0);
                        
                        INSERT INTO Trucks(LicensePlate, Capacity, Model) VALUES
                        ('А123БВ 77', 30.0, 'Scania R400'),
                        ('Е456ОП 77', 40.0, 'Volvo FH16'),
                        ('К789НР 77', 20.0, 'KAMAZ-65115');
                    ";

                    using (var insertCmd = new SQLiteCommand(insertSql, conn))
                    {
                        insertCmd.ExecuteNonQuery();
                    }
                }
            }
        }

        // Пользователи
        public User AuthenticateUser(string login, string password)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT u.UserID, u.FullName, u.Login, u.RoleID, r.RoleName
                    FROM Users u
                    JOIN Roles r ON u.RoleID = r.RoleID
                    WHERE u.Login = @login AND u.PasswordHash = @password
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@password", password);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new User
                            {
                                UserID = reader.GetInt32(0),
                                FullName = reader.GetString(1),
                                Login = reader.GetString(2),
                                RoleID = reader.GetInt32(3),
                                RoleName = reader.GetString(4)
                            };
                        }
                    }
                }
            }
            return null;
        }

        public List<User> GetAllUsers()
        {
            var users = new List<User>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT u.UserID, u.FullName, u.Login, u.RoleID, r.RoleName
                    FROM Users u
                    JOIN Roles r ON u.RoleID = r.RoleID
                    ORDER BY u.FullName
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new User
                        {
                            UserID = reader.GetInt32(0),
                            FullName = reader.GetString(1),
                            Login = reader.GetString(2),
                            RoleID = reader.GetInt32(3),
                            RoleName = reader.GetString(4)
                        });
                    }
                }
            }
            return users;
        }

        public void AddUser(User user)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    INSERT INTO Users(FullName, Login, PasswordHash, RoleID)
                    VALUES(@fullName, @login, @password, @roleId)
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@fullName", user.FullName);
                    cmd.Parameters.AddWithValue("@login", user.Login);
                    cmd.Parameters.AddWithValue("@password", user.PasswordHash);
                    cmd.Parameters.AddWithValue("@roleId", user.RoleID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateUser(User user)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    UPDATE Users
                    SET FullName = @fullName, Login = @login, PasswordHash = @password, RoleID = @roleId
                    WHERE UserID = @userId
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@userId", user.UserID);
                    cmd.Parameters.AddWithValue("@fullName", user.FullName);
                    cmd.Parameters.AddWithValue("@login", user.Login);
                    cmd.Parameters.AddWithValue("@password", user.PasswordHash);
                    cmd.Parameters.AddWithValue("@roleId", user.RoleID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteUser(int userId)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Users WHERE UserID = @userId";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Резервуары
        public List<Tank> GetAllTanks()
        {
            var tanks = new List<Tank>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Tanks ORDER BY TankName";

                using (var cmd = new SQLiteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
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
            }
            return tanks;
        }

        public void AddTank(Tank tank)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    INSERT INTO Tanks(TankName, MaxVolume, CurrentVolume, InflowRate, IsActive)
                    VALUES(@name, @maxVol, @curVol, @inflow, @isActive)
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", tank.TankName);
                    cmd.Parameters.AddWithValue("@maxVol", tank.MaxVolume);
                    cmd.Parameters.AddWithValue("@curVol", tank.CurrentVolume);
                    cmd.Parameters.AddWithValue("@inflow", tank.InflowRate);
                    cmd.Parameters.AddWithValue("@isActive", tank.IsActive ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateTank(Tank tank)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    UPDATE Tanks
                    SET TankName = @name, MaxVolume = @maxVol, CurrentVolume = @curVol, 
                        InflowRate = @inflow, IsActive = @isActive
                    WHERE TankID = @id
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", tank.TankID);
                    cmd.Parameters.AddWithValue("@name", tank.TankName);
                    cmd.Parameters.AddWithValue("@maxVol", tank.MaxVolume);
                    cmd.Parameters.AddWithValue("@curVol", tank.CurrentVolume);
                    cmd.Parameters.AddWithValue("@inflow", tank.InflowRate);
                    cmd.Parameters.AddWithValue("@isActive", tank.IsActive ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteTank(int tankId)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Tanks WHERE TankID = @id";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", tankId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Автоцистерны
        public List<Truck> GetAllTrucks()
        {
            var trucks = new List<Truck>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "SELECT * FROM Trucks ORDER BY LicensePlate";

                using (var cmd = new SQLiteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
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
            }
            return trucks;
        }

        public void AddTruck(Truck truck)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    INSERT INTO Trucks(LicensePlate, Capacity, Model, IsActive)
                    VALUES(@plate, @capacity, @model, @isActive)
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@plate", truck.LicensePlate);
                    cmd.Parameters.AddWithValue("@capacity", truck.Capacity);
                    cmd.Parameters.AddWithValue("@model", truck.Model);
                    cmd.Parameters.AddWithValue("@isActive", truck.IsActive ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateTruck(Truck truck)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    UPDATE Trucks
                    SET LicensePlate = @plate, Capacity = @capacity, Model = @model, IsActive = @isActive
                    WHERE TruckID = @id
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", truck.TruckID);
                    cmd.Parameters.AddWithValue("@plate", truck.LicensePlate);
                    cmd.Parameters.AddWithValue("@capacity", truck.Capacity);
                    cmd.Parameters.AddWithValue("@model", truck.Model);
                    cmd.Parameters.AddWithValue("@isActive", truck.IsActive ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteTruck(int truckId)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Trucks WHERE TruckID = @id";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", truckId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Заявки
        public List<Application> GetAllApplications()
        {
            var applications = new List<Application>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT a.*, u.FullName as ManagerName
                    FROM Applications a
                    JOIN Users u ON a.ManagerID = u.UserID
                    ORDER BY a.CreatedAt DESC
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        applications.Add(new Application
                        {
                            ApplicationID = reader.GetInt32(0),
                            ManagerID = reader.GetInt32(1),
                            VolumeRequired = reader.GetDouble(2),
                            ProductType = reader.GetString(3),
                            Deadline = DateTime.Parse(reader.GetString(4)),
                            Status = reader.GetString(5),
                            CreatedAt = DateTime.Parse(reader.GetString(6)),
                            ManagerName = reader.GetString(7)
                        });
                    }
                }
            }
            return applications;
        }

        public List<Application> GetApplicationsByManager(int managerId)
        {
            var applications = new List<Application>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT a.*, u.FullName as ManagerName
                    FROM Applications a
                    JOIN Users u ON a.ManagerID = u.UserID
                    WHERE a.ManagerID = @managerId
                    ORDER BY a.CreatedAt DESC
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@managerId", managerId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            applications.Add(new Application
                            {
                                ApplicationID = reader.GetInt32(0),
                                ManagerID = reader.GetInt32(1),
                                VolumeRequired = reader.GetDouble(2),
                                ProductType = reader.GetString(3),
                                Deadline = DateTime.Parse(reader.GetString(4)),
                                Status = reader.GetString(5),
                                CreatedAt = DateTime.Parse(reader.GetString(6)),
                                ManagerName = reader.GetString(7)
                            });
                        }
                    }
                }
            }
            return applications;
        }

        public void AddApplication(Application application)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    INSERT INTO Applications(ManagerID, VolumeRequired, ProductType, Deadline, Status)
                    VALUES(@managerId, @volume, @productType, @deadline, @status)
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@managerId", application.ManagerID);
                    cmd.Parameters.AddWithValue("@volume", application.VolumeRequired);
                    cmd.Parameters.AddWithValue("@productType", application.ProductType);
                    cmd.Parameters.AddWithValue("@deadline", application.Deadline.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.Parameters.AddWithValue("@status", application.Status);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateApplication(Application application)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    UPDATE Applications
                    SET VolumeRequired = @volume, ProductType = @productType, 
                        Deadline = @deadline, Status = @status
                    WHERE ApplicationID = @id
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", application.ApplicationID);
                    cmd.Parameters.AddWithValue("@volume", application.VolumeRequired);
                    cmd.Parameters.AddWithValue("@productType", application.ProductType);
                    cmd.Parameters.AddWithValue("@deadline", application.Deadline.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.Parameters.AddWithValue("@status", application.Status);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteApplication(int applicationId)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = "DELETE FROM Applications WHERE ApplicationID = @id";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", applicationId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Отгрузки
        public List<Shipment> GetAllShipments()
        {
            var shipments = new List<Shipment>();
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT s.*, t.TankName, tr.LicensePlate, u.FullName as DispatcherName
                    FROM Shipments s
                    JOIN Tanks t ON s.TankID = t.TankID
                    JOIN Trucks tr ON s.TruckID = tr.TruckID
                    JOIN Users u ON s.DispatcherID = u.UserID
                    ORDER BY s.PlannedStartTime DESC
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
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
                            ActualStartTime = reader.IsDBNull(8) ? (DateTime?)null : DateTime.Parse(reader.GetString(8)),
                            ActualEndTime = reader.IsDBNull(9) ? (DateTime?)null : DateTime.Parse(reader.GetString(9)),
                            ActualVolume = reader.IsDBNull(10) ? (double?)null : reader.GetDouble(10),
                            TankName = reader.GetString(11),
                            TruckLicensePlate = reader.GetString(12),
                            DispatcherName = reader.GetString(13)
                        });
                    }
                }
            }
            return shipments;
        }

        public void AddShipment(Shipment shipment)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                    INSERT INTO Shipments(ApplicationID, TankID, TruckID, DispatcherID, 
                        PlannedStartTime, PlannedVolume, Status)
                    VALUES(@appId, @tankId, @truckId, @dispId, @plannedStart, @plannedVol, @status)
                ";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@appId", shipment.ApplicationID);
                    cmd.Parameters.AddWithValue("@tankId", shipment.TankID);
                    cmd.Parameters.AddWithValue("@truckId", shipment.TruckID);
                    cmd.Parameters.AddWithValue("@dispId", shipment.DispatcherID);
                    cmd.Parameters.AddWithValue("@plannedStart", shipment.PlannedStartTime.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.Parameters.AddWithValue("@plannedVol", shipment.PlannedVolume);
                    cmd.Parameters.AddWithValue("@status", shipment.Status);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void ConfirmShipment(int shipmentId, double actualVolume)
        {
            using (var conn = new SQLiteConnection(connectionString))
            {
                conn.Open();

                // Получаем данные отгрузки
                string selectSql = "SELECT TankID, PlannedVolume FROM Shipments WHERE ShipmentID = @id";
                int tankId;
                double plannedVolume;

                using (var selectCmd = new SQLiteCommand(selectSql, conn))
                {
                    selectCmd.Parameters.AddWithValue("@id", shipmentId);
                    using (var reader = selectCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            tankId = reader.GetInt32(0);
                            plannedVolume = reader.GetDouble(1);
                        }
                        else return;
                    }
                }

                // Обновляем отгрузку
                string updateSql = @"
                    UPDATE Shipments
                    SET Status = 'Отгружено', 
                        ActualStartTime = datetime('now'),
                        ActualEndTime = datetime('now'),
                        ActualVolume = @actualVol
                    WHERE ShipmentID = @id
                ";

                using (var cmd = new SQLiteCommand(updateSql, conn))
                {
                    cmd.Parameters.AddWithValue("@actualVol", actualVolume);
                    cmd.Parameters.AddWithValue("@id", shipmentId);
                    cmd.ExecuteNonQuery();
                }

                // Обновляем объем в резервуаре
                string updateTankSql = @"
                    UPDATE Tanks
                    SET CurrentVolume = CurrentVolume - @volume
                    WHERE TankID = @tankId
                ";

                using (var cmd = new SQLiteCommand(updateTankSql, conn))
                {
                    cmd.Parameters.AddWithValue("@volume", actualVolume);
                    cmd.Parameters.AddWithValue("@tankId", tankId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
