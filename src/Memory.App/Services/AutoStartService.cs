using Microsoft.Win32;

namespace Memory.App.Services;

/// <summary>
/// 开机自启：写 HKCU 的 Run 键，不需要管理员权限。
/// 以 <c>--autostart</c> 参数启动，让程序静默进托盘而不是弹窗口。
/// </summary>
public static class AutoStartService
{
    public const string AutoStartArgument = "--autostart";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Memory";

    /// <summary>
    /// 让系统状态与设置一致。每次启动都调用一次，路径变了会自动改写。
    /// </summary>
    public static bool TryApply(bool enabled, out string? error)
    {
        error = null;

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

            if (key is null)
            {
                error = "打不开注册表的启动项";
                return false;
            }

            if (enabled)
            {
                var exe = Environment.ProcessPath;

                if (string.IsNullOrEmpty(exe))
                {
                    error = "找不到程序自身的路径";
                    return false;
                }

                key.SetValue(ValueName, $"\"{exe}\" {AutoStartArgument}");
                return true;
            }

            // 只删自己的那条，同名但指向别处的值不动
            if (key.GetValue(ValueName) is string current &&
                current.Contains("Memory.exe", StringComparison.OrdinalIgnoreCase))
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(ValueName) is string;
        }
        catch
        {
            return false;
        }
    }
}
