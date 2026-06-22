using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CondensateDispatcher.Models
{
    public class Shipment
    {
        public int ShipmentID { get; set; }
        public int ApplicationID { get; set; }
        public int TankID { get; set; }
        public int TruckID { get; set; }
        public int DispatcherID { get; set; }
        public DateTime PlannedStartTime { get; set; }
        public double PlannedVolume { get; set; }
        public string Status { get; set; } = "Запланировано";
        public DateTime? ActualStartTime { get; set; }
        public DateTime? ActualEndTime { get; set; }
        public double? ActualVolume { get; set; }

        public string TankName { get; set; } = string.Empty;
        public string TruckPlate { get; set; } = string.Empty;
        public string DispatcherName { get; set; } = string.Empty;
        public string TruckLicensePlate { get; set; } = string.Empty;

        public string StatusColor => Status switch
        {
            "Отгружено" => "#43A047",
            "В процессе" => "#1E88E5",
            "Запланировано" => "#FB8C00",
            _ => "#78909C"
        };
    }
}
