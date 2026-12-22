using System;
using Microsoft.Win32;

namespace Copipe.Services
{
    /// <summary>
    /// Windows のスタートアップへの登録 (サインインしたときに自動で起動する)。
    /// HKCU の Run キーに書くので、管理者権限は要らない。今の状態はいつもレジストリから読み、
    /// settings.ini には持たない (Windows の設定で変えられたときに食い違わないように)。
    /// </summary>
    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        // Windows の設定・タスクマネージャーでオフにすると、Run の値は残ったまま、ここに印が付く
        private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        // installer\Copipe.iss もこの名前で消す。
        // 変えるのは tools\verify.ps1 だけ (利用者の本物の登録に触らずに確かめるため)
        private static string ValueName = "Copipe";

        /// <summary>exePath がスタートアップで起動するか。別の場所の Copipe の登録は数えない。</summary>
        public static bool IsEnabled(string exePath)
        {
            using (RegistryKey run = Registry.CurrentUser.OpenSubKey(RunKey))
            {
                string command = (run == null) ? null : run.GetValue(ValueName) as string;
                if (!string.Equals(command, Command(exePath), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey))
            {
                // 先頭のバイトが奇数ならオフにされている
                byte[] state = (approved == null) ? null : approved.GetValue(ValueName) as byte[];
                return state == null || state.Length == 0 || (state[0] & 1) == 0;
            }
        }

        /// <summary>登録する・登録を消す。書けないときは例外を投げる。</summary>
        public static void SetEnabled(string exePath, bool enabled)
        {
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enabled)
                {
                    run.SetValue(ValueName, Command(exePath));
                }
                else
                {
                    run.DeleteValue(ValueName, false);
                }
            }
            // Windows の設定でオフにされた印が残っていると、登録しても起動しない
            using (RegistryKey approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
            {
                if (approved != null)
                {
                    approved.DeleteValue(ValueName, false);
                }
            }
        }

        private static string Command(string exePath)
        {
            return "\"" + exePath + "\"";
        }
    }
}
