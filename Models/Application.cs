using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CondensateDispatcher.Models
{
    public class Application
    {
        public int ApplicationID { get; set; }
        public int ManagerID { get; set; }
        public double VolumeRequired { get; set; }
        public string ProductType { get; set; } = "СГК";
        public DateTime Deadline { get; set; }
        public string Status { get; set; } = "Создана";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string ManagerName { get; set; } = string.Empty;
        public string StatusColor => Status switch
        {
            "Отгружена" or "Закрыта" => "#43A047",
            "В процессе налива" => "#1E88E5",
            "Запланирована" => "#FB8C00",
            "Ошибка планирования" or "Отменена" => "#E53935",
            _ => "#78909C"
        };
    }
}
