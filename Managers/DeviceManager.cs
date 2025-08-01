using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using iMobileDevice;
using iMobileDevice.iDevice;
using iMobileDevice.Lockdown;
using iMobileDevice.PropertyListService;
using iPhoneManager.Models;

namespace iPhoneManager.Managers
{
    /// <summary>
    /// مدير الأجهزة المتصلة
    /// </summary>
    public class DeviceManager
    {
        private static DeviceManager _instance;
        private List<DeviceInfo> _connectedDevices;
        private iDeviceApi _deviceApi;
        private LockdownApi _lockdownApi;

        public static DeviceManager Instance => _instance ?? (_instance = new DeviceManager());

        public event EventHandler<DeviceEventArgs> DeviceConnected;
        public event EventHandler<DeviceEventArgs> DeviceDisconnected;
        public event EventHandler<string> StatusChanged;

        private DeviceManager()
        {
            _connectedDevices = new List<DeviceInfo>();
            InitializeLibimobiledevice();
        }

        /// <summary>
        /// تهيئة مكتبة libimobiledevice
        /// </summary>
        private void InitializeLibimobiledevice()
        {
            try
            {
                _deviceApi = LibiMobileDevice.Instance.iDevice;
                _lockdownApi = LibiMobileDevice.Instance.Lockdown;
                
                // تسجيل أحداث الاتصال والانقطاع
                _deviceApi.idevice_event_subscribe(OnDeviceEvent, IntPtr.Zero);
                
                OnStatusChanged("تم تهيئة مدير الأجهزة بنجاح");
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في تهيئة مدير الأجهزة: {ex.Message}");
            }
        }

        /// <summary>
        /// معالج أحداث الأجهزة
        /// </summary>
        private void OnDeviceEvent(ref iDeviceEvent deviceEvent, IntPtr userData)
        {
            try
            {
                switch (deviceEvent.@event)
                {
                    case iDeviceEventType.Add:
                        Task.Run(() => HandleDeviceConnected(deviceEvent.udid));
                        break;
                    case iDeviceEventType.Remove:
                        HandleDeviceDisconnected(deviceEvent.udid);
                        break;
                }
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في معالجة حدث الجهاز: {ex.Message}");
            }
        }

        /// <summary>
        /// معالجة اتصال جهاز جديد
        /// </summary>
        private async Task HandleDeviceConnected(string udid)
        {
            try
            {
                OnStatusChanged($"جاري اكتشاف الجهاز: {udid}");
                
                var deviceInfo = await GetDeviceInfo(udid);
                if (deviceInfo != null)
                {
                    _connectedDevices.Add(deviceInfo);
                    DeviceConnected?.Invoke(this, new DeviceEventArgs(deviceInfo));
                    OnStatusChanged($"تم اتصال الجهاز: {deviceInfo.DeviceName}");
                }
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في معالجة اتصال الجهاز: {ex.Message}");
            }
        }

        /// <summary>
        /// معالجة انقطاع الجهاز
        /// </summary>
        private void HandleDeviceDisconnected(string udid)
        {
            try
            {
                var device = _connectedDevices.FirstOrDefault(d => d.UDID == udid);
                if (device != null)
                {
                    _connectedDevices.Remove(device);
                    DeviceDisconnected?.Invoke(this, new DeviceEventArgs(device));
                    OnStatusChanged($"تم قطع اتصال الجهاز: {device.DeviceName}");
                }
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في معالجة انقطاع الجهاز: {ex.Message}");
            }
        }

        /// <summary>
        /// الحصول على معلومات الجهاز
        /// </summary>
        public async Task<DeviceInfo> GetDeviceInfo(string udid)
        {
            return await Task.Run(() =>
            {
                try
                {
                    iDeviceHandle deviceHandle;
                    var result = _deviceApi.idevice_new(out deviceHandle, udid);
                    if (result != iDeviceError.Success)
                        return null;

                    LockdownClientHandle lockdownHandle;
                    var lockdownResult = _lockdownApi.lockdownd_client_new_with_handshake(
                        deviceHandle, out lockdownHandle, "iPhoneManager");
                    
                    if (lockdownResult != LockdownError.Success)
                    {
                        _deviceApi.idevice_free(deviceHandle);
                        return null;
                    }

                    var deviceInfo = new DeviceInfo { UDID = udid };
                    
                    // الحصول على معلومات أساسية
                    GetBasicDeviceInfo(lockdownHandle, deviceInfo);
                    
                    // الحصول على معلومات التخزين
                    GetStorageInfo(lockdownHandle, deviceInfo);
                    
                    // تنظيف الموارد
                    _lockdownApi.lockdownd_client_free(lockdownHandle);
                    _deviceApi.idevice_free(deviceHandle);
                    
                    return deviceInfo;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في الحصول على معلومات الجهاز: {ex.Message}");
                    return null;
                }
            });
        }

        /// <summary>
        /// الحصول على المعلومات الأساسية للجهاز
        /// </summary>
        private void GetBasicDeviceInfo(LockdownClientHandle lockdownHandle, DeviceInfo deviceInfo)
        {
            try
            {
                deviceInfo.DeviceName = GetDeviceValue(lockdownHandle, "DeviceName");
                deviceInfo.DeviceModel = GetDeviceValue(lockdownHandle, "ModelNumber");
                deviceInfo.ProductType = GetDeviceValue(lockdownHandle, "ProductType");
                deviceInfo.ProductVersion = GetDeviceValue(lockdownHandle, "ProductVersion");
                deviceInfo.BuildVersion = GetDeviceValue(lockdownHandle, "BuildVersion");
                deviceInfo.SerialNumber = GetDeviceValue(lockdownHandle, "SerialNumber");
                deviceInfo.IMEI = GetDeviceValue(lockdownHandle, "InternationalMobileEquipmentIdentity");
                deviceInfo.WiFiAddress = GetDeviceValue(lockdownHandle, "WiFiAddress");
                deviceInfo.BluetoothAddress = GetDeviceValue(lockdownHandle, "BluetoothAddress");
                deviceInfo.TimeZone = GetDeviceValue(lockdownHandle, "TimeZone");
                deviceInfo.Locale = GetDeviceValue(lockdownHandle, "Locale");
                
                // تحويل تاريخ التفعيل
                var activationDateStr = GetDeviceValue(lockdownHandle, "ActivationDate");
                if (DateTime.TryParse(activationDateStr, out DateTime activationDate))
                    deviceInfo.ActivationDate = activationDate;
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في الحصول على المعلومات الأساسية: {ex.Message}");
            }
        }

        /// <summary>
        /// الحصول على معلومات التخزين
        /// </summary>
        private void GetStorageInfo(LockdownClientHandle lockdownHandle, DeviceInfo deviceInfo)
        {
            try
            {
                var diskUsage = GetDeviceValue(lockdownHandle, "com.apple.disk_usage");
                // معالجة معلومات التخزين هنا
                // يمكن إضافة المزيد من التفاصيل حسب الحاجة
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في الحصول على معلومات التخزين: {ex.Message}");
            }
        }

        /// <summary>
        /// الحصول على قيمة من الجهاز
        /// </summary>
        private string GetDeviceValue(LockdownClientHandle lockdownHandle, string key)
        {
            try
            {
                PlistHandle plist;
                var result = _lockdownApi.lockdownd_get_value(lockdownHandle, null, key, out plist);
                if (result == LockdownError.Success && plist != IntPtr.Zero)
                {
                    // تحويل plist إلى string
                    // يحتاج إلى تنفيذ مناسب حسب نوع البيانات
                    return ""; // مؤقت
                }
                return "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// البحث عن الأجهزة المتصلة
        /// </summary>
        public async Task<List<DeviceInfo>> ScanForDevices()
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged("جاري البحث عن الأجهزة المتصلة...");
                    
                    ReadOnlyCollection<string> deviceList;
                    var result = _deviceApi.idevice_get_device_list(out deviceList, out int count);
                    
                    if (result != iDeviceError.Success || count == 0)
                    {
                        OnStatusChanged("لم يتم العثور على أجهزة متصلة");
                        return new List<DeviceInfo>();
                    }

                    var devices = new List<DeviceInfo>();
                    foreach (var udid in deviceList)
                    {
                        var deviceInfo = GetDeviceInfo(udid).Result;
                        if (deviceInfo != null)
                            devices.Add(deviceInfo);
                    }

                    OnStatusChanged($"تم العثور على {devices.Count} جهاز متصل");
                    return devices;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في البحث عن الأجهزة: {ex.Message}");
                    return new List<DeviceInfo>();
                }
            });
        }

        /// <summary>
        /// الحصول على قائمة الأجهزة المتصلة
        /// </summary>
        public List<DeviceInfo> GetConnectedDevices()
        {
            return _connectedDevices.ToList();
        }

        /// <summary>
        /// إطلاق حدث تغيير الحالة
        /// </summary>
        private void OnStatusChanged(string status)
        {
            StatusChanged?.Invoke(this, status);
        }

        /// <summary>
        /// تنظيف الموارد
        /// </summary>
        public void Dispose()
        {
            try
            {
                _deviceApi?.idevice_event_unsubscribe();
            }
            catch { }
        }
    }

    /// <summary>
    /// معاملات حدث الجهاز
    /// </summary>
    public class DeviceEventArgs : EventArgs
    {
        public DeviceInfo Device { get; }

        public DeviceEventArgs(DeviceInfo device)
        {
            Device = device;
        }
    }
}
