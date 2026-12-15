using System;
using System.Runtime.InteropServices;
using System.Text;

namespace EspKeyboardStudio
{
    /// <summary>
    /// 查询当前进程是否拥有 MSIX 包身份。后台环境光应用必须有包身份。
    /// </summary>
    public static class AppIdentity
    {
        private const int APPMODEL_ERROR_NO_PACKAGE = 15700;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, StringBuilder packageFullName);

        public static bool HasPackageIdentity
        {
            get
            {
                uint length = 0;
                int hr = GetCurrentPackageFullName(ref length, null);
                if (hr == APPMODEL_ERROR_NO_PACKAGE) return false;
                return hr == 0 || hr == ERROR_INSUFFICIENT_BUFFER;
            }
        }

        public static string GetFullName()
        {
            uint length = 0;
            int hr = GetCurrentPackageFullName(ref length, null);
            if (hr == APPMODEL_ERROR_NO_PACKAGE) return string.Empty;
            if (hr != ERROR_INSUFFICIENT_BUFFER && hr != 0) return string.Empty;

            if (length == 0) length = 256;
            StringBuilder sb = new StringBuilder((int)length);
            hr = GetCurrentPackageFullName(ref length, sb);
            if (hr == 0) return sb.ToString();
            return string.Empty;
        }
    }
}
