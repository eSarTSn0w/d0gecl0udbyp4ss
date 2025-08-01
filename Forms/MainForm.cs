using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using iPhoneManager.Managers;
using iPhoneManager.Models;

namespace iPhoneManager.Forms
{
    /// <summary>
    /// النافذة الرئيسية لبرنامج إدارة الآيفون
    /// </summary>
    public partial class MainForm : Form
    {
        private DeviceManager _deviceManager;
        private FileManager _fileManager;
        private BackupManager _backupManager;
        private AppManager _appManager;
        private BatteryMonitor _batteryMonitor;
        private UpdateManager _updateManager;

        private DeviceInfo _selectedDevice;
        private Timer _refreshTimer;

        public MainForm()
        {
            InitializeComponent();
            InitializeManagers();
            SetupEventHandlers();
            SetupRefreshTimer();
            
            // تطبيق الثيم العربي
            ApplyArabicTheme();
        }

        /// <summary>
        /// تهيئة المدراء
        /// </summary>
        private void InitializeManagers()
        {
            _deviceManager = DeviceManager.Instance;
            _fileManager = new FileManager();
            _backupManager = new BackupManager();
            _appManager = new AppManager();
            _batteryMonitor = new BatteryMonitor();
            _updateManager = new UpdateManager();
        }

        /// <summary>
        /// إعداد معالجات الأحداث
        /// </summary>
        private void SetupEventHandlers()
        {
            // أحداث مدير الأجهزة
            _deviceManager.DeviceConnected += OnDeviceConnected;
            _deviceManager.DeviceDisconnected += OnDeviceDisconnected;
            _deviceManager.StatusChanged += OnStatusChanged;

            // أحداث مراقب البطارية
            _batteryMonitor.BatteryInfoUpdated += OnBatteryInfoUpdated;
            _batteryMonitor.BatteryAlert += OnBatteryAlert;

            // أحداث مدير الملفات
            _fileManager.FileTransferProgress += OnFileTransferProgress;

            // أحداث مدير النسخ الاحتياطية
            _backupManager.BackupProgress += OnBackupProgress;

            // أحداث مدير التطبيقات
            _appManager.AppOperationProgress += OnAppOperationProgress;

            // أحداث مدير التحديثات
            _updateManager.UpdateProgress += OnUpdateProgress;
            _updateManager.AppUpdatesAvailable += OnAppUpdatesAvailable;
        }

        /// <summary>
        /// إعداد مؤقت التحديث
        /// </summary>
        private void SetupRefreshTimer()
        {
            _refreshTimer = new Timer();
            _refreshTimer.Interval = 10000; // 10 ثواني
            _refreshTimer.Tick += OnRefreshTimer;
            _refreshTimer.Start();
        }

        /// <summary>
        /// تطبيق الثيم العربي
        /// </summary>
        private void ApplyArabicTheme()
        {
            // تطبيق الخط العربي
            var arabicFont = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.Font = arabicFont;

            // تطبيق اتجاه النص من اليمين لليسار
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;

            // تطبيق الألوان
            this.BackColor = Color.FromArgb(240, 240, 240);
            
            // تطبيق الثيم على العناصر
            ApplyThemeToControls(this.Controls);
        }

        /// <summary>
        /// تطبيق الثيم على العناصر
        /// </summary>
        private void ApplyThemeToControls(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                control.Font = this.Font;
                
                if (control is Button button)
                {
                    button.BackColor = Color.FromArgb(0, 120, 215);
                    button.ForeColor = Color.White;
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderSize = 0;
                }
                else if (control is ListView listView)
                {
                    listView.BackColor = Color.White;
                    listView.GridLines = true;
                    listView.FullRowSelect = true;
                    listView.View = View.Details;
                }
                else if (control is TreeView treeView)
                {
                    treeView.BackColor = Color.White;
                    treeView.LineColor = Color.Gray;
                }
                else if (control is ProgressBar progressBar)
                {
                    progressBar.Style = ProgressBarStyle.Continuous;
                }

                // تطبيق الثيم على العناصر الفرعية
                if (control.HasChildren)
                    ApplyThemeToControls(control.Controls);
            }
        }

        /// <summary>
        /// معالج اتصال الجهاز
        /// </summary>
        private void OnDeviceConnected(object sender, DeviceEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                RefreshDeviceList();
                UpdateStatusBar($"تم اتصال الجهاز: {e.Device.DeviceName}");
                
                // تحديد الجهاز تلقائياً إذا لم يكن هناك جهاز محدد
                if (_selectedDevice == null)
                {
                    SelectDevice(e.Device);
                }
            }));
        }

        /// <summary>
        /// معالج انقطاع الجهاز
        /// </summary>
        private void OnDeviceDisconnected(object sender, DeviceEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                RefreshDeviceList();
                UpdateStatusBar($"تم قطع اتصال الجهاز: {e.Device.DeviceName}");
                
                // إلغاء تحديد الجهاز إذا كان هو المحدد
                if (_selectedDevice?.UDID == e.Device.UDID)
                {
                    _selectedDevice = null;
                    ClearDeviceInfo();
                }
            }));
        }

        /// <summary>
        /// معالج تغيير الحالة
        /// </summary>
        private void OnStatusChanged(object sender, string status)
        {
            this.Invoke(new Action(() =>
            {
                UpdateStatusBar(status);
            }));
        }

        /// <summary>
        /// معالج تحديث معلومات البطارية
        /// </summary>
        private void OnBatteryInfoUpdated(object sender, BatteryInfo batteryInfo)
        {
            this.Invoke(new Action(() =>
            {
                UpdateBatteryDisplay(batteryInfo);
            }));
        }

        /// <summary>
        /// معالج تنبيه البطارية
        /// </summary>
        private void OnBatteryAlert(object sender, BatteryAlertEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                ShowBatteryAlert(e);
            }));
        }

        /// <summary>
        /// معالج تقدم نقل الملفات
        /// </summary>
        private void OnFileTransferProgress(object sender, FileTransferEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                UpdateFileTransferProgress(e);
            }));
        }

        /// <summary>
        /// معالج تقدم النسخ الاحتياطي
        /// </summary>
        private void OnBackupProgress(object sender, BackupProgressEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                UpdateBackupProgress(e);
            }));
        }

        /// <summary>
        /// معالج تقدم عمليات التطبيقات
        /// </summary>
        private void OnAppOperationProgress(object sender, AppOperationEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                UpdateAppOperationProgress(e);
            }));
        }

        /// <summary>
        /// معالج تقدم التحديثات
        /// </summary>
        private void OnUpdateProgress(object sender, UpdateProgressEventArgs e)
        {
            this.Invoke(new Action(() =>
            {
                UpdateUpdateProgress(e);
            }));
        }

        /// <summary>
        /// معالج توفر تحديثات التطبيقات
        /// </summary>
        private void OnAppUpdatesAvailable(object sender, List<AppUpdateInfo> updates)
        {
            this.Invoke(new Action(() =>
            {
                ShowAppUpdatesNotification(updates);
            }));
        }

        /// <summary>
        /// معالج مؤقت التحديث
        /// </summary>
        private void OnRefreshTimer(object sender, EventArgs e)
        {
            if (_selectedDevice != null)
            {
                Task.Run(() => RefreshDeviceData());
            }
        }

        /// <summary>
        /// تحديث قائمة الأجهزة
        /// </summary>
        private void RefreshDeviceList()
        {
            var devices = _deviceManager.GetConnectedDevices();
            
            cmbDevices.Items.Clear();
            foreach (var device in devices)
            {
                cmbDevices.Items.Add($"{device.DeviceName} ({device.ProductType})");
            }

            if (devices.Count > 0 && cmbDevices.SelectedIndex == -1)
            {
                cmbDevices.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// تحديد جهاز
        /// </summary>
        private void SelectDevice(DeviceInfo device)
        {
            _selectedDevice = device;
            
            // تحديث معلومات الجهاز
            UpdateDeviceInfo(device);
            
            // بدء مراقبة البطارية
            _batteryMonitor.StartMonitoring(device.UDID);
            
            // تحديث البيانات
            Task.Run(() => RefreshDeviceData());
        }

        /// <summary>
        /// تحديث معلومات الجهاز
        /// </summary>
        private void UpdateDeviceInfo(DeviceInfo device)
        {
            lblDeviceName.Text = device.DeviceName;
            lblDeviceModel.Text = device.DeviceModel;
            lbliOSVersion.Text = device.ProductVersion;
            lblSerialNumber.Text = device.SerialNumber;
            lblUDID.Text = device.UDID;
            
            // تحديث معلومات التخزين
            var totalGB = device.GetTotalCapacityGB();
            var availableGB = device.GetAvailableSpaceGB();
            var usedPercentage = device.GetUsedSpacePercentage();
            
            lblTotalStorage.Text = $"{totalGB:F1} جيجابايت";
            lblAvailableStorage.Text = $"{availableGB:F1} جيجابايت";
            progressStorage.Value = (int)usedPercentage;
            lblStorageUsage.Text = $"{usedPercentage:F1}% مستخدم";
        }

        /// <summary>
        /// تحديث عرض البطارية
        /// </summary>
        private void UpdateBatteryDisplay(BatteryInfo batteryInfo)
        {
            progressBattery.Value = batteryInfo.BatteryLevel;
            lblBatteryLevel.Text = $"{batteryInfo.BatteryLevel}%";
            lblBatteryStatus.Text = batteryInfo.GetBatteryStatus();
            lblBatteryHealth.Text = $"{batteryInfo.GetBatteryHealthPercentage():F1}%";
            
            // تغيير لون البطارية حسب المستوى
            if (batteryInfo.BatteryLevel <= 20)
                progressBattery.ForeColor = Color.Red;
            else if (batteryInfo.BatteryLevel <= 50)
                progressBattery.ForeColor = Color.Orange;
            else
                progressBattery.ForeColor = Color.Green;
        }

        /// <summary>
        /// عرض تنبيه البطارية
        /// </summary>
        private void ShowBatteryAlert(BatteryAlertEventArgs e)
        {
            var icon = MessageBoxIcon.Warning;
            if (e.AlertType == BatteryAlertType.LowBattery)
                icon = MessageBoxIcon.Exclamation;
            
            MessageBox.Show(e.Message, "تنبيه البطارية", MessageBoxButtons.OK, icon);
        }

        /// <summary>
        /// تحديث تقدم نقل الملفات
        /// </summary>
        private void UpdateFileTransferProgress(FileTransferEventArgs e)
        {
            progressFileTransfer.Value = e.Progress;
            lblFileTransferStatus.Text = $"{(e.IsUpload ? "رفع" : "تحميل")}: {e.FileName} ({e.Progress}%)";
        }

        /// <summary>
        /// تحديث تقدم النسخ الاحتياطي
        /// </summary>
        private void UpdateBackupProgress(BackupProgressEventArgs e)
        {
            progressBackup.Value = e.Progress;
            lblBackupStatus.Text = $"{e.Stage}: {e.CurrentFile} ({e.Progress}%)";
        }

        /// <summary>
        /// تحديث تقدم عمليات التطبيقات
        /// </summary>
        private void UpdateAppOperationProgress(AppOperationEventArgs e)
        {
            progressAppOperation.Value = e.Progress;
            lblAppOperationStatus.Text = $"{e.Operation}: {e.AppName} ({e.Progress}%)";
        }

        /// <summary>
        /// تحديث تقدم التحديثات
        /// </summary>
        private void UpdateUpdateProgress(UpdateProgressEventArgs e)
        {
            progressUpdate.Value = e.Progress;
            lblUpdateStatus.Text = $"{e.Operation}: {e.CurrentItem} ({e.CompletedItems}/{e.TotalItems})";
        }

        /// <summary>
        /// عرض إشعار تحديثات التطبيقات
        /// </summary>
        private void ShowAppUpdatesNotification(List<AppUpdateInfo> updates)
        {
            var message = $"يتوفر {updates.Count} تحديث للتطبيقات. هل تريد تحديثها الآن؟";
            var result = MessageBox.Show(message, "تحديثات متاحة", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            
            if (result == DialogResult.Yes)
            {
                Task.Run(() => _updateManager.UpdateAllApps(_selectedDevice.UDID));
            }
        }

        /// <summary>
        /// تحديث بيانات الجهاز
        /// </summary>
        private async Task RefreshDeviceData()
        {
            if (_selectedDevice == null) return;

            try
            {
                // تحديث معلومات البطارية
                var batteryInfo = await _batteryMonitor.GetBatteryInfo(_selectedDevice.UDID);
                if (batteryInfo != null)
                {
                    this.Invoke(new Action(() => UpdateBatteryDisplay(batteryInfo)));
                }

                // فحص التحديثات المتاحة
                var appUpdates = await _updateManager.CheckAppUpdates(_selectedDevice.UDID);
                if (appUpdates.Count > 0)
                {
                    this.Invoke(new Action(() => 
                    {
                        lblUpdatesAvailable.Text = $"{appUpdates.Count} تحديث متاح";
                        lblUpdatesAvailable.ForeColor = Color.Red;
                    }));
                }
                else
                {
                    this.Invoke(new Action(() => 
                    {
                        lblUpdatesAvailable.Text = "لا توجد تحديثات";
                        lblUpdatesAvailable.ForeColor = Color.Green;
                    }));
                }
            }
            catch (Exception ex)
            {
                this.Invoke(new Action(() => 
                    UpdateStatusBar($"خطأ في تحديث البيانات: {ex.Message}")));
            }
        }

        /// <summary>
        /// مسح معلومات الجهاز
        /// </summary>
        private void ClearDeviceInfo()
        {
            lblDeviceName.Text = "غير متصل";
            lblDeviceModel.Text = "-";
            lbliOSVersion.Text = "-";
            lblSerialNumber.Text = "-";
            lblUDID.Text = "-";
            lblTotalStorage.Text = "-";
            lblAvailableStorage.Text = "-";
            progressStorage.Value = 0;
            lblStorageUsage.Text = "-";
            progressBattery.Value = 0;
            lblBatteryLevel.Text = "-";
            lblBatteryStatus.Text = "-";
            lblBatteryHealth.Text = "-";
            
            _batteryMonitor.StopMonitoring();
        }

        /// <summary>
        /// تحديث شريط الحالة
        /// </summary>
        private void UpdateStatusBar(string message)
        {
            lblStatus.Text = $"{DateTime.Now:HH:mm:ss} - {message}";
        }

        /// <summary>
        /// تنظيف الموارد عند إغلاق النافذة
        /// </summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _refreshTimer?.Stop();
            _refreshTimer?.Dispose();
            _batteryMonitor?.Dispose();
            _updateManager?.Dispose();
            _deviceManager?.Dispose();
            
            base.OnFormClosed(e);
        }
    }
}
