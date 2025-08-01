using System;
using System.Collections.Generic;

namespace iPhoneManager.Models
{
    /// <summary>
    /// معلومات بطارية الجهاز
    /// </summary>
    public class BatteryInfo
    {
        public int BatteryLevel { get; set; }
        public bool IsCharging { get; set; }
        public bool IsCharged { get; set; }
        public string BatteryState { get; set; }
        public int CycleCount { get; set; }
        public int DesignCapacity { get; set; }
        public int MaxCapacity { get; set; }
        public int CurrentCapacity { get; set; }
        public double Temperature { get; set; }
        public double Voltage { get; set; }
        public string SerialNumber { get; set; }
        public DateTime ManufactureDate { get; set; }
        public List<AppBatteryUsage> AppUsage { get; set; }

        public BatteryInfo()
        {
            AppUsage = new List<AppBatteryUsage>();
        }

        /// <summary>
        /// حساب صحة البطارية كنسبة مئوية
        /// </summary>
        public double GetBatteryHealthPercentage()
        {
            if (DesignCapacity == 0) return 0;
            return (MaxCapacity * 100.0) / DesignCapacity;
        }

        /// <summary>
        /// تحديد حالة البطارية
        /// </summary>
        public string GetBatteryStatus()
        {
            if (IsCharging)
                return "جاري الشحن";
            else if (IsCharged)
                return "مشحونة بالكامل";
            else if (BatteryLevel <= 20)
                return "بطارية منخفضة";
            else if (BatteryLevel <= 50)
                return "بطارية متوسطة";
            else
                return "بطارية جيدة";
        }

        /// <summary>
        /// تقدير الوقت المتبقي للبطارية (بالدقائق)
        /// </summary>
        public int EstimateRemainingTime()
        {
            // حساب تقريبي بناءً على مستوى البطارية واستهلاك التطبيقات
            if (IsCharging) return -1; // غير محدد أثناء الشحن
            
            // متوسط استهلاك البطارية في الساعة (تقدير)
            double averageConsumption = 10.0; // 10% في الساعة
            
            return (int)((BatteryLevel / averageConsumption) * 60);
        }
    }

    /// <summary>
    /// استهلاك البطارية لكل تطبيق
    /// </summary>
    public class AppBatteryUsage
    {
        public string AppName { get; set; }
        public string BundleId { get; set; }
        public double BatteryUsagePercentage { get; set; }
        public TimeSpan ScreenTime { get; set; }
        public TimeSpan BackgroundTime { get; set; }
        public DateTime LastUsed { get; set; }

        /// <summary>
        /// إجمالي وقت الاستخدام
        /// </summary>
        public TimeSpan TotalUsageTime => ScreenTime + BackgroundTime;
    }
}
