using System;
using System.Runtime.InteropServices;

namespace Mechrevo.Hardware.Core;

/// <summary>
/// Detects whether the optional C++ bridge (Mechrevo.Hardware.Native.dll) is present at runtime.
/// The managed fallbacks in <see cref="ManagedUefiBridge"/> are used when it is missing.
/// </summary>
internal static class NativeBridgeAvailability
{
    private static readonly Lazy<bool> UefiAvailableLazy = new(() => CanLoad(NativeDllName), isThreadSafe: true);

    internal const string NativeDllName = "Mechrevo.Hardware.Native.dll";

    public static bool UefiBridgeAvailable => UefiAvailableLazy.Value;

    private static bool CanLoad(string dllName)
    {
        try
        {
            if (!NativeLibrary.TryLoad(dllName, out IntPtr handle))
            {
                return false;
            }

            NativeLibrary.Free(handle);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Managed UEFI variable access used when the native bridge DLL is not deployed.
/// Reads/writes firmware NVRAM through kernel32 Get/SetFirmwareEnvironmentVariableW
/// after enabling SeSystemEnvironmentPrivilege on the current token.
/// </summary>
internal static class ManagedUefiBridge
{
    internal const string UniwillVariableGuid = "{9f33f85c-13ca-4fd1-9c4a-96217722c593}";

    private const uint TokenQuery = 0x0008;
    private const uint TokenAdjustPrivileges = 0x0020;
    private const uint SePrivilegeEnabled = 0x00000002;

    private static readonly object PrivilegeLock = new();
    private static bool _privilegeEnsured;

    [StructLayout(LayoutKind.Sequential)]
    private struct Luid
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LuidAndAttributes
    {
        public Luid Luid;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TokenPrivileges
    {
        public uint PrivilegeCount;
        public LuidAndAttributes Privilege;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern uint GetFirmwareEnvironmentVariableW(
        string lpName,
        string lpGuid,
        [Out] byte[] pBuffer,
        uint nSize);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFirmwareEnvironmentVariableW(
        string lpName,
        string lpGuid,
        [In] byte[] pBuffer,
        uint nSize);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LookupPrivilegeValueW(string? lpSystemName, string lpName, out Luid lpLuid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AdjustTokenPrivileges(
        IntPtr tokenHandle,
        [MarshalAs(UnmanagedType.Bool)] bool disableAllPrivileges,
        ref TokenPrivileges newState,
        uint bufferLength,
        IntPtr previousState,
        IntPtr returnLength);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);

    public static bool EnsurePrivilege()
    {
        lock (PrivilegeLock)
        {
            if (_privilegeEnsured)
            {
                return true;
            }

            _privilegeEnsured = TryEnableSystemEnvironmentPrivilege();
            return _privilegeEnsured;
        }
    }

    private static bool TryEnableSystemEnvironmentPrivilege()
    {
        IntPtr token = IntPtr.Zero;
        try
        {
            if (!OpenProcessToken(GetCurrentProcess(), TokenQuery | TokenAdjustPrivileges, out token))
            {
                return false;
            }

            if (!LookupPrivilegeValueW(null, "SeSystemEnvironmentPrivilege", out Luid luid))
            {
                return false;
            }

            var state = new TokenPrivileges
            {
                PrivilegeCount = 1,
                Privilege = new LuidAndAttributes { Luid = luid, Attributes = SePrivilegeEnabled }
            };

            if (!AdjustTokenPrivileges(token, false, ref state, 0, IntPtr.Zero, IntPtr.Zero))
            {
                return false;
            }

            return Marshal.GetLastWin32Error() == 0;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (token != IntPtr.Zero)
            {
                CloseHandle(token);
            }
        }
    }

    /// <summary>Reads a firmware variable through the managed Win32 path.</summary>
    public static bool TryRead(string name, int bufferSize, out byte[] bytes, out uint win32Error)
    {
        bytes = Array.Empty<byte>();
        win32Error = 0;
        if (string.IsNullOrWhiteSpace(name) || bufferSize <= 0)
        {
            return false;
        }

        EnsurePrivilege();

        try
        {
            var buffer = new byte[bufferSize];
            uint read = GetFirmwareEnvironmentVariableW(name, UniwillVariableGuid, buffer, (uint)bufferSize);
            if (read == 0)
            {
                win32Error = (uint)Marshal.GetLastWin32Error();
                return false;
            }

            int copyLen = (int)Math.Min(read, (uint)bufferSize);
            bytes = new byte[copyLen];
            Array.Copy(buffer, bytes, copyLen);
            return copyLen > 0;
        }
        catch
        {
            win32Error = 1;
            return false;
        }
    }

    /// <summary>Writes a firmware variable through the managed Win32 path.</summary>
    public static bool TryWrite(string name, byte[] fullBuffer, out uint win32Error)
    {
        win32Error = 0;
        if (string.IsNullOrWhiteSpace(name) || fullBuffer is null || fullBuffer.Length == 0)
        {
            return false;
        }

        EnsurePrivilege();

        try
        {
            if (SetFirmwareEnvironmentVariableW(name, UniwillVariableGuid, fullBuffer, (uint)fullBuffer.Length))
            {
                return true;
            }

            win32Error = (uint)Marshal.GetLastWin32Error();
            return false;
        }
        catch
        {
            win32Error = 1;
            return false;
        }
    }
}
