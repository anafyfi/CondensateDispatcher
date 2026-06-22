using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CondensateDispatcher.Models
{
    public class Tank : INotifyPropertyChanged
    {
        private int _tankID;
        private string _tankName;
        private double _maxVolume;
        private double _currentVolume;
        private double _inflowRate;
        private bool _isActive;

        public event PropertyChangedEventHandler PropertyChanged;

        public int TankID
        {
            get => _tankID;
            set { _tankID = value; OnPropertyChanged(); }
        }

        public string TankName
        {
            get => _tankName;
            set { _tankName = value; OnPropertyChanged(); }
        }

        public double MaxVolume
        {
            get => _maxVolume;
            set { _maxVolume = value; OnPropertyChanged(); OnPropertyChanged(nameof(FillPercentage)); }
        }

        public double CurrentVolume
        {
            get => _currentVolume;
            set { _currentVolume = value; OnPropertyChanged(); OnPropertyChanged(nameof(FillPercentage)); }
        }

        public double InflowRate
        {
            get => _inflowRate;
            set { _inflowRate = value; OnPropertyChanged(); }
        }

        public bool IsActive
        {
            get => _isActive;
            set { _isActive = value; OnPropertyChanged(); }
        }

        // Вычисляемое свойство - процент заполнения
        public double FillPercentage
        {
            get
            {
                if (MaxVolume == 0) return 0;
                return (CurrentVolume / MaxVolume) * 100;
            }
        }

        public string Status
        {
            get
            {
                if (FillPercentage >= 95) return "🔴 КРИТИЧЕСКИЙ";
                if (FillPercentage >= 80) return "🟡 ВНИМАНИЕ";
                return "🟢 НОРМА";
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}