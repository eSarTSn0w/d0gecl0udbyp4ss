using System;
using System.Collections.Generic;

namespace iPhoneManager.Models
{
    /// <summary>
    /// معلومات جهاز الآيفون
    /// </summary>
    public class DeviceInfo
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string DeviceModel { get; set; }
        public string ProductType { get; set; }
        public string ProductVersion { get; set; }
        public string BuildVersion { get; set; }
        public string SerialNumber { get; set; }
        public string UDID { get; set; }
        public string IMEI { get; set; }
        public string WiFiAddress { get; set; }
        public string BluetoothAddress { get; set; }
        public long TotalDiskCapacity { get; set; }
        public long TotalSystemCapacity { get; set; }
        public long TotalSystemAvailable { get; set; }
        public long TotalDataCapacity { get; set; }
        public long TotalDataAvailable { get; set; }
        public DateTime ActivationDate { get; set; }
        public bool IsJailbroken { get; set; }
        public bool IsSupervised { get; set; }
        public bool IsPasswordProtected { get; set; }
        public string TimeZone { get; set; }
        public string Locale { get; set; }
        public Dictionary<string, object> AdditionalInfo { get; set; }

        public DeviceInfo()
        {
            AdditionalInfo = new Dictionary<string, object>();
        }

        /// <summary>
        /// تحويل السعة من بايت إلى جيجابايت
        /// </summary>
        public double GetTotalCapacityGB()
        {
            return TotalDiskCapacity / (1024.0 * 1024.0 * 1024.0);
        }

        /// <summary>
        /// تحويل المساحة المتاحة من بايت إلى جيجابايت
        /// </summary>
        public double GetAvailableSpaceGB()
        {
            return (TotalSystemAvailable + TotalDataAvailable) / (1024.0 * 1024.0 * 1024.0);
        }

        /// <summary>
        /// حساب نسبة المساحة المستخدمة
        /// </summary>
        public double GetUsedSpacePercentage()
        {
            if (TotalDiskCapacity == 0) return 0;
            long usedSpace = TotalDiskCapacity - (TotalSystemAvailable + TotalDataAvailable);
            return (usedSpace * 100.0) / TotalDiskCapacity;
        }
    }
}
