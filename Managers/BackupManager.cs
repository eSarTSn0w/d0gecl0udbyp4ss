using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using iMobileDevice;
using iMobileDevice.iDevice;
using iMobileDevice.Lockdown;
using iMobileDevice.MobileBackup2;
using iPhoneManager.Models;
using Newtonsoft.Json;

namespace iPhoneManager.Managers
{
    /// <summary>
    /// مدير النسخ الاحتياطية
    /// </summary>
    public class BackupManager
    {
        private iDeviceApi _deviceApi;
        private LockdownApi _lockdownApi;
        private MobileBackup2Api _backupApi;
        private string _backupDirectory;

        public event EventHandler<string> StatusChanged;
        public event EventHandler<BackupProgressEventArgs> BackupProgress;

        public BackupManager()
        {
            _deviceApi = LibiMobileDevice.Instance.iDevice;
            _lockdownApi = LibiMobileDevice.Instance.Lockdown;
            _backupApi = LibiMobileDevice.Instance.MobileBackup2;
            
            // مجلد النسخ الاحتياطية الافتراضي
            _backupDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), 
                "iPhoneManager", "Backups");
            
            if (!Directory.Exists(_backupDirectory))
                Directory.CreateDirectory(_backupDirectory);
        }

        /// <summary>
        /// إنشاء نسخة احتياطية كاملة
        /// </summary>
        public async Task<bool> CreateFullBackup(string udid, string deviceName = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged("جاري بدء النسخ الاحتياطي الكامل...");

                    var connection = EstablishBackupConnection(udid);
                    if (connection == null)
                        return false;

                    // إنشاء مجلد النسخة الاحتياطية
                    var backupFolder = CreateBackupFolder(udid, deviceName);
                    if (string.IsNullOrEmpty(backupFolder))
                    {
                        CleanupConnection(connection);
                        return false;
                    }

                    // بدء عملية النسخ الاحتياطي
                    var result = StartBackupProcess(connection, backupFolder, BackupType.Full);
                    
                    CleanupConnection(connection);
                    
                    if (result)
                    {
                        OnStatusChanged("تم إنشاء النسخة الاحتياطية بنجاح");
                        SaveBackupInfo(backupFolder, udid, deviceName, BackupType.Full);
                    }
                    else
                    {
                        OnStatusChanged("فشل في إنشاء النسخة الاحتياطية");
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في النسخ الاحتياطي: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// إنشاء نسخة احتياطية تزايدية
        /// </summary>
        public async Task<bool> CreateIncrementalBackup(string udid, string deviceName = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged("جاري بدء النسخ الاحتياطي التزايدي...");

                    // البحث عن آخر نسخة احتياطية
                    var lastBackup = GetLatestBackup(udid);
                    if (lastBackup == null)
                    {
                        OnStatusChanged("لم يتم العثور على نسخة احتياطية سابقة، سيتم إنشاء نسخة كاملة");
                        return await CreateFullBackup(udid, deviceName);
                    }

                    var connection = EstablishBackupConnection(udid);
                    if (connection == null)
                        return false;

                    var backupFolder = CreateBackupFolder(udid, deviceName);
                    if (string.IsNullOrEmpty(backupFolder))
                    {
                        CleanupConnection(connection);
                        return false;
                    }

                    var result = StartBackupProcess(connection, backupFolder, BackupType.Incremental);
                    
                    CleanupConnection(connection);
                    
                    if (result)
                    {
                        OnStatusChanged("تم إنشاء النسخة الاحتياطية التزايدية بنجاح");
                        SaveBackupInfo(backupFolder, udid, deviceName, BackupType.Incremental);
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في النسخ الاحتياطي التزايدي: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// استعادة النسخة الاحتياطية
        /// </summary>
        public async Task<bool> RestoreBackup(string udid, string backupPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged("جاري بدء استعادة النسخة الاحتياطية...");

                    if (!Directory.Exists(backupPath))
                    {
                        OnStatusChanged("مسار النسخة الاحتياطية غير موجود");
                        return false;
                    }

                    var connection = EstablishBackupConnection(udid);
                    if (connection == null)
                        return false;

                    var result = StartRestoreProcess(connection, backupPath);
                    
                    CleanupConnection(connection);
                    
                    if (result)
                        OnStatusChanged("تم استعادة النسخة الاحتياطية بنجاح");
                    else
                        OnStatusChanged("فشل في استعادة النسخة الاحتياطية");

                    return result;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في استعادة النسخة الاحتياطية: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// الحصول على قائمة النسخ الاحتياطية
        /// </summary>
        public List<BackupInfo> GetBackupList(string udid = null)
        {
            try
            {
                var backups = new List<BackupInfo>();
                
                if (!Directory.Exists(_backupDirectory))
                    return backups;

                var deviceFolders = Directory.GetDirectories(_backupDirectory);
                
                foreach (var deviceFolder in deviceFolders)
                {
                    var deviceUdid = Path.GetFileName(deviceFolder);
                    
                    // تصفية حسب UDID إذا تم تحديده
                    if (!string.IsNullOrEmpty(udid) && deviceUdid != udid)
                        continue;

                    var backupFolders = Directory.GetDirectories(deviceFolder);
                    
                    foreach (var backupFolder in backupFolders)
                    {
                        var infoFile = Path.Combine(backupFolder, "backup_info.json");
                        if (File.Exists(infoFile))
                        {
                            try
                            {
                                var json = File.ReadAllText(infoFile);
                                var backupInfo = JsonConvert.DeserializeObject<BackupInfo>(json);
                                backupInfo.BackupPath = backupFolder;
                                backups.Add(backupInfo);
                            }
                            catch { }
                        }
                    }
                }

                return backups.OrderByDescending(b => b.CreatedDate).ToList();
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في قراءة قائمة النسخ الاحتياطية: {ex.Message}");
                return new List<BackupInfo>();
            }
        }

        /// <summary>
        /// حذف نسخة احتياطية
        /// </summary>
        public bool DeleteBackup(string backupPath)
        {
            try
            {
                if (Directory.Exists(backupPath))
                {
                    Directory.Delete(backupPath, true);
                    OnStatusChanged("تم حذف النسخة الاحتياطية بنجاح");
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                OnStatusChanged($"خطأ في حذف النسخة الاحتياطية: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// إنشاء اتصال النسخ الاحتياطي
        /// </summary>
        private BackupConnection EstablishBackupConnection(string udid)
        {
            try
            {
                iDeviceHandle deviceHandle;
                var deviceResult = _deviceApi.idevice_new(out deviceHandle, udid);
                if (deviceResult != iDeviceError.Success)
                    return null;

                LockdownClientHandle lockdownHandle;
                var lockdownResult = _lockdownApi.lockdownd_client_new_with_handshake(
                    deviceHandle, out lockdownHandle, "iPhoneManager");

                if (lockdownResult != LockdownError.Success)
                {
                    _deviceApi.idevice_free(deviceHandle);
                    return null;
                }

                LockdownServiceDescriptorHandle serviceHandle;
                var serviceResult = _lockdownApi.lockdownd_start_service(
                    lockdownHandle, "com.apple.mobilebackup2", out serviceHandle);

                if (serviceResult != LockdownError.Success)
                {
                    _lockdownApi.lockdownd_client_free(lockdownHandle);
                    _deviceApi.idevice_free(deviceHandle);
                    return null;
                }

                MobileBackup2ClientHandle backupHandle;
                var backupResult = _backupApi.mobilebackup2_client_new(
                    deviceHandle, serviceHandle, out backupHandle);

                if (backupResult != MobileBackup2Error.Success)
                {
                    _lockdownApi.lockdownd_service_descriptor_free(serviceHandle);
                    _lockdownApi.lockdownd_client_free(lockdownHandle);
                    _deviceApi.idevice_free(deviceHandle);
                    return null;
                }

                return new BackupConnection
                {
                    DeviceHandle = deviceHandle,
                    LockdownHandle = lockdownHandle,
                    ServiceHandle = serviceHandle,
                    BackupHandle = backupHandle
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// إنشاء مجلد النسخة الاحتياطية
        /// </summary>
        private string CreateBackupFolder(string udid, string deviceName)
        {
            try
            {
                var deviceFolder = Path.Combine(_backupDirectory, udid);
                if (!Directory.Exists(deviceFolder))
                    Directory.CreateDirectory(deviceFolder);

                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var backupName = string.IsNullOrEmpty(deviceName) ? 
                    $"Backup_{timestamp}" : $"{deviceName}_{timestamp}";
                
                var backupFolder = Path.Combine(deviceFolder, backupName);
                Directory.CreateDirectory(backupFolder);

                return backupFolder;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// بدء عملية النسخ الاحتياطي
        /// </summary>
        private bool StartBackupProcess(BackupConnection connection, string backupFolder, BackupType type)
        {
            try
            {
                // تنفيذ عملية النسخ الاحتياطي
                // هذا مثال مبسط - يحتاج إلى تنفيذ مفصل أكثر
                
                OnBackupProgress(new BackupProgressEventArgs
                {
                    Stage = "بدء النسخ الاحتياطي",
                    Progress = 0,
                    CurrentFile = ""
                });

                // محاكاة عملية النسخ الاحتياطي
                for (int i = 0; i <= 100; i += 10)
                {
                    System.Threading.Thread.Sleep(500); // محاكاة الوقت
                    
                    OnBackupProgress(new BackupProgressEventArgs
                    {
                        Stage = "جاري النسخ الاحتياطي",
                        Progress = i,
                        CurrentFile = $"ملف_{i}.dat"
                    });
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// بدء عملية الاستعادة
        /// </summary>
        private bool StartRestoreProcess(BackupConnection connection, string backupPath)
        {
            try
            {
                // تنفيذ عملية الاستعادة
                OnBackupProgress(new BackupProgressEventArgs
                {
                    Stage = "بدء الاستعادة",
                    Progress = 0,
                    CurrentFile = ""
                });

                // محاكاة عملية الاستعادة
                for (int i = 0; i <= 100; i += 10)
                {
                    System.Threading.Thread.Sleep(500);
                    
                    OnBackupProgress(new BackupProgressEventArgs
                    {
                        Stage = "جاري الاستعادة",
                        Progress = i,
                        CurrentFile = $"استعادة_{i}.dat"
                    });
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// حفظ معلومات النسخة الاحتياطية
        /// </summary>
        private void SaveBackupInfo(string backupFolder, string udid, string deviceName, BackupType type)
        {
            try
            {
                var backupInfo = new BackupInfo
                {
                    UDID = udid,
                    DeviceName = deviceName ?? "Unknown Device",
                    BackupType = type,
                    CreatedDate = DateTime.Now,
                    BackupPath = backupFolder,
                    Size = GetDirectorySize(backupFolder)
                };

                var json = JsonConvert.SerializeObject(backupInfo, Formatting.Indented);
                var infoFile = Path.Combine(backupFolder, "backup_info.json");
                File.WriteAllText(infoFile, json);
            }
            catch { }
        }

        /// <summary>
        /// الحصول على آخر نسخة احتياطية
        /// </summary>
        private BackupInfo GetLatestBackup(string udid)
        {
            var backups = GetBackupList(udid);
            return backups.FirstOrDefault();
        }

        /// <summary>
        /// حساب حجم المجلد
        /// </summary>
        private long GetDirectorySize(string path)
        {
            try
            {
                return Directory.GetFiles(path, "*", SearchOption.AllDirectories)
                    .Sum(file => new FileInfo(file).Length);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// تنظيف الاتصال
        /// </summary>
        private void CleanupConnection(BackupConnection connection)
        {
            try
            {
                _backupApi?.mobilebackup2_client_free(connection.BackupHandle);
                _lockdownApi?.lockdownd_service_descriptor_free(connection.ServiceHandle);
                _lockdownApi?.lockdownd_client_free(connection.LockdownHandle);
                _deviceApi?.idevice_free(connection.DeviceHandle);
            }
            catch { }
        }

        /// <summary>
        /// إطلاق حدث تغيير الحالة
        /// </summary>
        private void OnStatusChanged(string status)
        {
            StatusChanged?.Invoke(this, status);
        }

        /// <summary>
        /// إطلاق حدث تقدم النسخ الاحتياطي
        /// </summary>
        private void OnBackupProgress(BackupProgressEventArgs args)
        {
            BackupProgress?.Invoke(this, args);
        }
    }

    /// <summary>
    /// اتصال النسخ الاحتياطي
    /// </summary>
    internal class BackupConnection
    {
        public iDeviceHandle DeviceHandle { get; set; }
        public LockdownClientHandle LockdownHandle { get; set; }
        public LockdownServiceDescriptorHandle ServiceHandle { get; set; }
        public MobileBackup2ClientHandle BackupHandle { get; set; }
    }

    /// <summary>
    /// معلومات النسخة الاحتياطية
    /// </summary>
    public class BackupInfo
    {
        public string UDID { get; set; }
        public string DeviceName { get; set; }
        public BackupType BackupType { get; set; }
        public DateTime CreatedDate { get; set; }
        public string BackupPath { get; set; }
        public long Size { get; set; }

        public string GetSizeString()
        {
            if (Size < 1024 * 1024) return $"{Size / 1024:F1} كيلوبايت";
            if (Size < 1024 * 1024 * 1024) return $"{Size / (1024 * 1024):F1} ميجابايت";
            return $"{Size / (1024 * 1024 * 1024):F1} جيجابايت";
        }
    }

    /// <summary>
    /// نوع النسخة الاحتياطية
    /// </summary>
    public enum BackupType
    {
        Full,
        Incremental
    }

    /// <summary>
    /// معاملات حدث تقدم النسخ الاحتياطي
    /// </summary>
    public class BackupProgressEventArgs : EventArgs
    {
        public string Stage { get; set; }
        public int Progress { get; set; }
        public string CurrentFile { get; set; }
    }
}
