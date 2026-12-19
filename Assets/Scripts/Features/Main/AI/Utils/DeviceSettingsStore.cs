using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System.IO;
using System.ComponentModel;
#endif

/// <summary>只在本机保存玩家自行输入的配置。系统存储不可用时报告失败，不降级为明文。</summary>
internal static class DeviceSettingsStore
{
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    [StructLayout(LayoutKind.Sequential)]
    private struct Blob
    {
        public int length;
        public IntPtr data;
    }

    private const int NoUi = 1;
    private static string PathName => Path.Combine(Application.persistentDataPath, "ai-settings.dat");

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptProtectData(ref Blob input, IntPtr description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("crypt32.dll", SetLastError = true)]
    private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, out Blob output);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr address);

    private static byte[] Protect(byte[] bytes, bool write)
    {
        var pin = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        var input = new Blob { length = bytes.Length, data = pin.AddrOfPinnedObject() };
        Blob output = default;
        try
        {
            IntPtr none = IntPtr.Zero;
            bool success = write
                ? CryptProtectData(ref input, none, none, none, none, NoUi, out output)
                : CryptUnprotectData(ref input, none, none, none, none, NoUi, out output);
            if (!success) throw new Win32Exception(Marshal.GetLastWin32Error());
            byte[] result = new byte[output.length];
            Marshal.Copy(output.data, result, 0, output.length);
            return result;
        }
        finally
        {
            pin.Free();
            if (output.data != IntPtr.Zero) LocalFree(output.data);
        }
    }

    internal static string Load()
    {
        if (!File.Exists(PathName)) return "";
        var bytes = Protect(File.ReadAllBytes(PathName), false);
        try { return Encoding.UTF8.GetString(bytes); }
        finally { Array.Clear(bytes, 0, bytes.Length); }
    }

    internal static void Save(string json)
    {
        string path = PathName;
        string temp = path + ".tmp";
        if (json.Length == 0)
        {
            File.Delete(temp);
            File.Delete(path);
            return;
        }
        var bytes = Encoding.UTF8.GetBytes(json);
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllBytes(temp, Protect(bytes, true));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
        finally { Array.Clear(bytes, 0, bytes.Length); }
    }
#elif UNITY_ANDROID && !UNITY_EDITOR
    private const string Plugin = "com.cultivation.local.SettingsVault";

    internal static string Load()
    {
        using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
        using var bridge = new AndroidJavaClass(Plugin);
        return bridge.CallStatic<string>("load", activity);
    }

    internal static void Save(string json)
    {
        using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
        using var bridge = new AndroidJavaClass(Plugin);
        bridge.CallStatic("save", activity, json);
    }
#elif UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int CultivationReadSettings(out IntPtr data);
    [DllImport("__Internal")] private static extern void CultivationFreeSettings(IntPtr data);
    [DllImport("__Internal")] private static extern int CultivationWriteSettings(byte[] value, int length);

    internal static string Load()
    {
        int size = CultivationReadSettings(out IntPtr data);
        if (size < 0) throw new InvalidOperationException();
        if (size == 0) return "";
        try { return Marshal.PtrToStringUTF8(data, size); }
        finally { CultivationFreeSettings(data); }
    }

    internal static void Save(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        try
        {
            if (CultivationWriteSettings(bytes, bytes.Length) != 0) throw new InvalidOperationException();
        }
        finally { Array.Clear(bytes, 0, bytes.Length); }
    }
#else
    internal static string Load() => "";
    internal static void Save(string json) => throw new PlatformNotSupportedException();
#endif
}
