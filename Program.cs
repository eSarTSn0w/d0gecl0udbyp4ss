using System;
using System.Windows.Forms;
using iPhoneManager.Forms;

namespace iPhoneManager
{
    /// <summary>
    /// نقطة دخول التطبيق الرئيسية
    /// </summary>
    static class Program
    {
        /// <summary>
        /// نقطة دخول التطبيق الرئيسية
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            // تشغيل النافذة الرئيسية
            Application.Run(new MainForm());
        }
    }
}
