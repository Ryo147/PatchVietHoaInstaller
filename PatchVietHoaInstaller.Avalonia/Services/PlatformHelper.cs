using System.Diagnostics;
using System.Runtime.InteropServices;

namespace VietHoaInstaller.Services
{
    /// <summary>
    /// GHI CHÚ PORT: bản WPF gốc dùng Process.Start(UseShellExecute=true) trực tiếp cho URL/thư mục —
    /// chỉ đúng trên Windows. Linux không có "ShellExecute", cần gọi đúng lệnh mở mặc định theo OS
    /// (xdg-open trên Linux, open trên macOS).
    /// </summary>
    public static class PlatformHelper
    {
        /// <summary>Phiên bản app: "4.3.0", hoặc "4.3.0.1" khi là bản DATA (số thứ 4 &gt; 0, xem VERSIONING.md).
        /// Dùng chung cho hiển thị, kiểm tra cập nhật và báo lỗi để cả 3 luôn khớp nhau.</summary>
        public static string AppVersion
        {
            get
            {
                var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return v is null ? "0.0.0" : v.ToString(v.Revision > 0 ? 4 : 3);
            }
        }

        public static void OpenUrlInBrowser(string url)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                Process.Start("xdg-open", url);
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                Process.Start("open", url);
        }

        public static void OpenFolderInFileManager(string path)
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                Process.Start("xdg-open", path);
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                Process.Start("open", path);
        }
    }
}
