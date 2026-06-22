using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CondensateDispatcher.Models
{
    public class Truck
    {
        public int TruckID { get; set; }
        public string LicensePlate { get; set; } = string.Empty;
        public double Capacity { get; set; }
        public string Model { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsBusy { get; set; }
    }
}
