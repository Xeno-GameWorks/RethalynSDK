using System;
using System.Runtime.InteropServices;

namespace Rethalyn
{
    public enum RthLogLevel { Info = 0, Warn = 1, Error = 2 }

    [StructLayout(LayoutKind.Sequential)]
    public struct RthVec3 { public float x, y, z; }

    [StructLayout(LayoutKind.Sequential)]
    public struct RthQuat { public float x, y, z, w; }

    // Delegates mirror rethalyn.h exactly. Keep in sync with abi/include/rethalyn.h.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void LogFn(RthLogLevel level, IntPtr utf8);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate ulong FindEntityFn(IntPtr utf8);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int GetVec3Fn(ulong e, out RthVec3 v);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int SetVec3Fn(ulong e, RthVec3 v);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int GetQuatFn(ulong e, out RthQuat q);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int SetQuatFn(ulong e, RthQuat q);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate float TimeFn();

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate IntPtr CreateInstanceFn(IntPtr user, ulong self);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void LifecycleFn(IntPtr user, ulong self);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void UpdateFn(IntPtr user, ulong self, float dt);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate void UnloadFn(IntPtr user);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int ModuleInitFn(ref RthHostApi host, ref RthModule module);

    [StructLayout(LayoutKind.Sequential)]
    public struct RthHostApi
    {
        public uint size, abiVersion;
        public IntPtr log, findEntity, getPosition, setPosition, getRotation, setRotation, timeSeconds;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RthModule
    {
        public uint size, abiVersion;
        public IntPtr name, user;
        public IntPtr createInstance, onStart, onUpdate, onDestroy, onUnload;
    }

    /// Cross-platform dlopen/LoadLibrary so modules can be reloaded at runtime
    /// (Unity's [DllImport] cannot unload a library).
    internal static class NativeLoader
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW(string path);
        [DllImport("kernel32")] static extern IntPtr GetProcAddress(IntPtr h, string name);
        [DllImport("kernel32")] static extern bool FreeLibrary(IntPtr h);
        public static IntPtr Open(string p) => LoadLibraryW(p);
        public static IntPtr Sym(IntPtr h, string n) => GetProcAddress(h, n);
        public static void Close(IntPtr h) => FreeLibrary(h);
        public static string LastError() => "LoadLibrary error " + Marshal.GetLastWin32Error();
#else
        const string Lib =
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
            "libSystem.dylib";
#else
            "libdl.so.2";
#endif
        [DllImport(Lib)] static extern IntPtr dlopen(string path, int flags);
        [DllImport(Lib)] static extern IntPtr dlsym(IntPtr h, string name);
        [DllImport(Lib)] static extern int dlclose(IntPtr h);
        [DllImport(Lib)] static extern IntPtr dlerror();
        public static IntPtr Open(string p) => dlopen(p, 2 /* RTLD_NOW */);
        public static IntPtr Sym(IntPtr h, string n) => dlsym(h, n);
        public static void Close(IntPtr h) => dlclose(h);
        public static string LastError() => Marshal.PtrToStringAnsi(dlerror()) ?? "unknown dlopen error";
#endif
    }
}
