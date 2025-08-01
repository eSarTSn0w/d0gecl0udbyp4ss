using System;
using System.Collections.Generic;

namespace iPhoneManager.Models
{
    /// <summary>
    /// معلومات التطبيق
    /// </summary>
    public class AppInfo
    {
        public string BundleId { get; set; }
        public string DisplayName { get; set; }
        public string Version { get; set; }
        public string ShortVersion { get; set; }
        public long ApplicationSize { get; set; }
        public long DocumentSize { get; set; }
        public DateTime InstallDate { get; set; }
        public DateTime LastModified { get; set; }
        public bool IsSystemApp { get; set; }
        public bool IsUserApp { get; set; }
        public string ApplicationType { get; set; }
        public string IconPath { get; set; }
        public List<string> Permissions { get; set; }
        public AppState State { get; set; }

        public AppInfo()
        {
            Permissions = new List<string>();
        }

        /// <summary>
        /// حجم التطبيق بالميجابايت
        /// </summary>
        public double GetSizeMB()
        {
            return (ApplicationSize + DocumentSize) / (1024.0 * 1024.0);
        }

        /// <summary>
        /// حجم التطبيق بالجيجابايت
        /// </summary>
        public double GetSizeGB()
        {
            return (ApplicationSize + DocumentSize) / (1024.0 * 1024.0 * 1024.0);
        }

        /// <summary>
        /// تحديد نوع التطبيق
        /// </summary>
        public string GetAppTypeDescription()
        {
            if (IsSystemApp)
                return "تطبيق نظام";
            else if (IsUserApp)
                return "تطبيق مستخدم";
            else
                return "غير محدد";
        }
    }

    /// <summary>
    /// حالة التطبيق
    /// </summary>
    public enum AppState
    {
        Unknown,
        Installing,
        Installed,
        Uninstalling,
        Failed,
        Waiting,
        Paused
    }

    /// <summary>
    /// معلومات تحديث التطبيق
    /// </summary>
    public class AppUpdateInfo
    {
        public string BundleId { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public bool UpdateAvailable { get; set; }
        public long UpdateSize { get; set; }
        public string ReleaseNotes { get; set; }
        public DateTime ReleaseDate { get; set; }
        public bool IsAutoUpdateEnabled { get; set; }

        /// <summary>
        /// حجم التحديث بالميجابايت
        /// </summary>
        public double GetUpdateSizeMB()
        {
            return UpdateSize / (1024.0 * 1024.0);
        }
    }

    /// <summary>
    /// إحصائيات استخدام التطبيق
    /// </summary>
    public class AppUsageStats
    {
        public string BundleId { get; set; }
        public TimeSpan TotalUsageTime { get; set; }
        public TimeSpan ScreenTime { get; set; }
        public TimeSpan BackgroundTime { get; set; }
        public int LaunchCount { get; set; }
        public DateTime LastUsed { get; set; }
        public DateTime FirstInstall { get; set; }
        public double BatteryUsage { get; set; }
        public long DataUsage { get; set; }
        public long WiFiUsage { get; set; }
        public long CellularUsage { get; set; }

        /// <summary>
        /// متوسط الاستخدام اليومي
        /// </summary>
        public TimeSpan GetDailyAverageUsage()
        {
            var daysSinceInstall = (DateTime.Now - FirstInstall).Days;
            if (daysSinceInstall == 0) daysSinceInstall = 1;
            
            return TimeSpan.FromTicks(TotalUsageTime.Ticks / daysSinceInstall);
        }

        /// <summary>
        /// إجمالي استهلاك البيانات بالميجابايت
        /// </summary>
        public double GetTotalDataUsageMB()
        {
            return DataUsage / (1024.0 * 1024.0);
        }
    }
}
