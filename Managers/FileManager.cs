using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using iMobileDevice;
using iMobileDevice.iDevice;
using iMobileDevice.Afc;
using iMobileDevice.Lockdown;
using iPhoneManager.Models;

namespace iPhoneManager.Managers
{
    /// <summary>
    /// مدير الملفات للجهاز
    /// </summary>
    public class FileManager
    {
        private iDeviceApi _deviceApi;
        private LockdownApi _lockdownApi;
        private AfcApi _afcApi;

        public event EventHandler<string> StatusChanged;
        public event EventHandler<FileTransferEventArgs> FileTransferProgress;

        public FileManager()
        {
            _deviceApi = LibiMobileDevice.Instance.iDevice;
            _lockdownApi = LibiMobileDevice.Instance.Lockdown;
            _afcApi = LibiMobileDevice.Instance.Afc;
        }

        /// <summary>
        /// الحصول على قائمة الملفات في مجلد
        /// </summary>
        public async Task<List<FileItem>> GetDirectoryContents(string udid, string path = "/")
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged($"جاري قراءة محتويات المجلد: {path}");

                    var connection = EstablishConnection(udid);
                    if (connection == null)
                        return new List<FileItem>();

                    ReadOnlyCollection<string> directoryList;
                    var result = _afcApi.afc_read_directory(connection.AfcHandle, path, out directoryList);

                    if (result != AfcError.Success)
                    {
                        OnStatusChanged($"خطأ في قراءة المجلد: {result}");
                        CleanupConnection(connection);
                        return new List<FileItem>();
                    }

                    var items = new List<FileItem>();
                    foreach (var item in directoryList)
                    {
                        if (item == "." || item == "..") continue;

                        var fullPath = Path.Combine(path, item).Replace('\\', '/');
                        var fileInfo = GetFileInfo(connection.AfcHandle, fullPath);
                        if (fileInfo != null)
                            items.Add(fileInfo);
                    }

                    CleanupConnection(connection);
                    OnStatusChanged($"تم قراءة {items.Count} عنصر من المجلد");
                    return items;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في قراءة محتويات المجلد: {ex.Message}");
                    return new List<FileItem>();
                }
            });
        }

        /// <summary>
        /// رفع ملف إلى الجهاز
        /// </summary>
        public async Task<bool> UploadFile(string udid, string localPath, string remotePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged($"جاري رفع الملف: {Path.GetFileName(localPath)}");

                    if (!File.Exists(localPath))
                    {
                        OnStatusChanged("الملف المحلي غير موجود");
                        return false;
                    }

                    var connection = EstablishConnection(udid);
                    if (connection == null)
                        return false;

                    // فتح الملف للكتابة على الجهاز
                    ulong fileHandle;
                    var result = _afcApi.afc_file_open(connection.AfcHandle, remotePath, 
                        AfcFileMode.Wronly | AfcFileMode.Creat, out fileHandle);

                    if (result != AfcError.Success)
                    {
                        OnStatusChanged($"خطأ في إنشاء الملف على الجهاز: {result}");
                        CleanupConnection(connection);
                        return false;
                    }

                    // قراءة ورفع الملف
                    var fileInfo = new FileInfo(localPath);
                    var totalSize = fileInfo.Length;
                    var buffer = new byte[8192];
                    long totalTransferred = 0;

                    using (var fileStream = File.OpenRead(localPath))
                    {
                        int bytesRead;
                        while ((bytesRead = fileStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            uint bytesWritten;
                            var writeResult = _afcApi.afc_file_write(connection.AfcHandle, fileHandle, 
                                buffer, (uint)bytesRead, out bytesWritten);

                            if (writeResult != AfcError.Success)
                            {
                                OnStatusChanged($"خطأ في كتابة البيانات: {writeResult}");
                                break;
                            }

                            totalTransferred += bytesWritten;
                            var progress = (int)((totalTransferred * 100) / totalSize);
                            
                            FileTransferProgress?.Invoke(this, new FileTransferEventArgs
                            {
                                FileName = Path.GetFileName(localPath),
                                Progress = progress,
                                TotalBytes = totalSize,
                                TransferredBytes = totalTransferred,
                                IsUpload = true
                            });
                        }
                    }

                    _afcApi.afc_file_close(connection.AfcHandle, fileHandle);
                    CleanupConnection(connection);

                    OnStatusChanged($"تم رفع الملف بنجاح: {Path.GetFileName(localPath)}");
                    return true;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في رفع الملف: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// تحميل ملف من الجهاز
        /// </summary>
        public async Task<bool> DownloadFile(string udid, string remotePath, string localPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged($"جاري تحميل الملف: {Path.GetFileName(remotePath)}");

                    var connection = EstablishConnection(udid);
                    if (connection == null)
                        return false;

                    // فتح الملف للقراءة من الجهاز
                    ulong fileHandle;
                    var result = _afcApi.afc_file_open(connection.AfcHandle, remotePath, 
                        AfcFileMode.Rdonly, out fileHandle);

                    if (result != AfcError.Success)
                    {
                        OnStatusChanged($"خطأ في فتح الملف على الجهاز: {result}");
                        CleanupConnection(connection);
                        return false;
                    }

                    // الحصول على حجم الملف
                    var fileInfo = GetFileInfo(connection.AfcHandle, remotePath);
                    var totalSize = fileInfo?.Size ?? 0;

                    // إنشاء المجلد المحلي إذا لم يكن موجوداً
                    var localDir = Path.GetDirectoryName(localPath);
                    if (!Directory.Exists(localDir))
                        Directory.CreateDirectory(localDir);

                    var buffer = new byte[8192];
                    long totalTransferred = 0;

                    using (var fileStream = File.Create(localPath))
                    {
                        uint bytesRead;
                        while (true)
                        {
                            var readResult = _afcApi.afc_file_read(connection.AfcHandle, fileHandle, 
                                buffer, (uint)buffer.Length, out bytesRead);

                            if (readResult != AfcError.Success || bytesRead == 0)
                                break;

                            fileStream.Write(buffer, 0, (int)bytesRead);
                            totalTransferred += bytesRead;

                            if (totalSize > 0)
                            {
                                var progress = (int)((totalTransferred * 100) / totalSize);
                                
                                FileTransferProgress?.Invoke(this, new FileTransferEventArgs
                                {
                                    FileName = Path.GetFileName(remotePath),
                                    Progress = progress,
                                    TotalBytes = totalSize,
                                    TransferredBytes = totalTransferred,
                                    IsUpload = false
                                });
                            }
                        }
                    }

                    _afcApi.afc_file_close(connection.AfcHandle, fileHandle);
                    CleanupConnection(connection);

                    OnStatusChanged($"تم تحميل الملف بنجاح: {Path.GetFileName(remotePath)}");
                    return true;
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في تحميل الملف: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// حذف ملف من الجهاز
        /// </summary>
        public async Task<bool> DeleteFile(string udid, string remotePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged($"جاري حذف الملف: {Path.GetFileName(remotePath)}");

                    var connection = EstablishConnection(udid);
                    if (connection == null)
                        return false;

                    var result = _afcApi.afc_remove_path(connection.AfcHandle, remotePath);
                    CleanupConnection(connection);

                    if (result == AfcError.Success)
                    {
                        OnStatusChanged($"تم حذف الملف بنجاح: {Path.GetFileName(remotePath)}");
                        return true;
                    }
                    else
                    {
                        OnStatusChanged($"خطأ في حذف الملف: {result}");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في حذف الملف: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// إنشاء مجلد جديد
        /// </summary>
        public async Task<bool> CreateDirectory(string udid, string remotePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    OnStatusChanged($"جاري إنشاء المجلد: {remotePath}");

                    var connection = EstablishConnection(udid);
                    if (connection == null)
                        return false;

                    var result = _afcApi.afc_make_directory(connection.AfcHandle, remotePath);
                    CleanupConnection(connection);

                    if (result == AfcError.Success)
                    {
                        OnStatusChanged($"تم إنشاء المجلد بنجاح: {remotePath}");
                        return true;
                    }
                    else
                    {
                        OnStatusChanged($"خطأ في إنشاء المجلد: {result}");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    OnStatusChanged($"خطأ في إنشاء المجلد: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// الحصول على معلومات الملف
        /// </summary>
        private FileItem GetFileInfo(AfcClientHandle afcHandle, string path)
        {
            try
            {
                ReadOnlyCollection<string> infoList;
                var result = _afcApi.afc_get_file_info(afcHandle, path, out infoList);

                if (result != AfcError.Success)
                    return null;

                var fileItem = new FileItem
                {
                    Name = Path.GetFileName(path),
                    FullPath = path
                };

                for (int i = 0; i < infoList.Count; i += 2)
                {
                    var key = infoList[i];
                    var value = i + 1 < infoList.Count ? infoList[i + 1] : "";

                    switch (key)
                    {
                        case "st_size":
                            if (long.TryParse(value, out long size))
                                fileItem.Size = size;
                            break;
                        case "st_mtime":
                            if (long.TryParse(value, out long mtime))
                                fileItem.ModifiedDate = DateTimeOffset.FromUnixTimeSeconds(mtime).DateTime;
                            break;
                        case "st_ifmt":
                            fileItem.IsDirectory = value == "S_IFDIR";
                            break;
                    }
                }

                return fileItem;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// إنشاء اتصال AFC
        /// </summary>
        private AfcConnection EstablishConnection(string udid)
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
                    lockdownHandle, "com.apple.afc", out serviceHandle);

                if (serviceResult != LockdownError.Success)
                {
                    _lockdownApi.lockdownd_client_free(lockdownHandle);
                    _deviceApi.idevice_free(deviceHandle);
                    return null;
                }

                AfcClientHandle afcHandle;
                var afcResult = _afcApi.afc_client_new(deviceHandle, serviceHandle, out afcHandle);

                if (afcResult != AfcError.Success)
                {
                    _lockdownApi.lockdownd_service_descriptor_free(serviceHandle);
                    _lockdownApi.lockdownd_client_free(lockdownHandle);
                    _deviceApi.idevice_free(deviceHandle);
                    return null;
                }

                return new AfcConnection
                {
                    DeviceHandle = deviceHandle,
                    LockdownHandle = lockdownHandle,
                    ServiceHandle = serviceHandle,
                    AfcHandle = afcHandle
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// تنظيف الاتصال
        /// </summary>
        private void CleanupConnection(AfcConnection connection)
        {
            try
            {
                _afcApi?.afc_client_free(connection.AfcHandle);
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
    }

    /// <summary>
    /// اتصال AFC
    /// </summary>
    internal class AfcConnection
    {
        public iDeviceHandle DeviceHandle { get; set; }
        public LockdownClientHandle LockdownHandle { get; set; }
        public LockdownServiceDescriptorHandle ServiceHandle { get; set; }
        public AfcClientHandle AfcHandle { get; set; }
    }

    /// <summary>
    /// عنصر ملف
    /// </summary>
    public class FileItem
    {
        public string Name { get; set; }
        public string FullPath { get; set; }
        public long Size { get; set; }
        public DateTime ModifiedDate { get; set; }
        public bool IsDirectory { get; set; }

        public string GetSizeString()
        {
            if (IsDirectory) return "مجلد";
            
            if (Size < 1024) return $"{Size} بايت";
            if (Size < 1024 * 1024) return $"{Size / 1024:F1} كيلوبايت";
            if (Size < 1024 * 1024 * 1024) return $"{Size / (1024 * 1024):F1} ميجابايت";
            return $"{Size / (1024 * 1024 * 1024):F1} جيجابايت";
        }
    }

    /// <summary>
    /// معاملات حدث نقل الملف
    /// </summary>
    public class FileTransferEventArgs : EventArgs
    {
        public string FileName { get; set; }
        public int Progress { get; set; }
        public long TotalBytes { get; set; }
        public long TransferredBytes { get; set; }
        public bool IsUpload { get; set; }
    }
}
