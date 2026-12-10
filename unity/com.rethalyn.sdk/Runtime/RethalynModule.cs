using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Rethalyn
{
    /// One loaded native module (a .so/.dll/.dylib exporting rethalyn_module_init).
    public sealed class RethalynModule : IDisposable
    {
        public const uint AbiVersion = 1;

        IntPtr lib;
        RthModule desc;
        LifecycleFn onStart, onDestroy;
        UpdateFn onUpdate;
        UnloadFn onUnload;

        public string Name { get; private set; }
        public string Path { get; }

        RethalynModule(string path) { Path = path; }

        public static RethalynModule Load(string path)
        {
            var m = new RethalynModule(path);
            m.lib = NativeLoader.Open(path);
            if (m.lib == IntPtr.Zero)
                throw new DllNotFoundException($"Rethalyn: cannot load '{path}': {NativeLoader.LastError()}");

            var sym = NativeLoader.Sym(m.lib, "rethalyn_module_init");
            if (sym == IntPtr.Zero)
            {
                NativeLoader.Close(m.lib);
                throw new EntryPointNotFoundException($"Rethalyn: '{path}' does not export rethalyn_module_init");
            }

            var init = Marshal.GetDelegateForFunctionPointer<ModuleInitFn>(sym);
            var host = RethalynHost.Api;
            m.desc = new RthModule { size = (uint)Marshal.SizeOf<RthModule>(), abiVersion = AbiVersion };
            int rc = init(ref host, ref m.desc);
            if (rc != 0)
            {
                NativeLoader.Close(m.lib);
                throw new InvalidOperationException($"Rethalyn: module '{path}' refused to load (code {rc})");
            }
            if (m.desc.abiVersion != AbiVersion)
                Debug.LogWarning($"Rethalyn: '{path}' built for ABI {m.desc.abiVersion}, host is {AbiVersion}");

            m.Name = m.desc.name != IntPtr.Zero ? Marshal.PtrToStringAnsi(m.desc.name) : System.IO.Path.GetFileNameWithoutExtension(path);
            m.onStart = Bind<LifecycleFn>(m.desc.onStart);
            m.onUpdate = Bind<UpdateFn>(m.desc.onUpdate);
            m.onDestroy = Bind<LifecycleFn>(m.desc.onDestroy);
            m.onUnload = Bind<UnloadFn>(m.desc.onUnload);
            return m;
        }

        static T Bind<T>(IntPtr p) where T : Delegate =>
            p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(p);

        public void Start(ulong self) => onStart?.Invoke(desc.user, self);
        public void Update(ulong self, float dt) => onUpdate?.Invoke(desc.user, self, dt);
        public void Destroy(ulong self) => onDestroy?.Invoke(desc.user, self);

        public void Dispose()
        {
            if (lib == IntPtr.Zero) return;
            onUnload?.Invoke(desc.user);
            NativeLoader.Close(lib);
            lib = IntPtr.Zero;
        }
    }
}
