using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Rethalyn
{
    /// One loaded native module (a .so/.dll/.dylib exporting rethalyn_module_init).
    /// Each library is loaded once and shared by reference count; every object
    /// gets its own instance through CreateInstance.
    public sealed class RethalynModule
    {
        public const uint AbiVersion = 1;

        static readonly Dictionary<string, RethalynModule> loaded = new Dictionary<string, RethalynModule>();

        IntPtr lib;
        RthModule desc;
        int refCount;
        CreateInstanceFn create;
        LifecycleFn onStart, onDestroy;
        UpdateFn onUpdate;
        UnloadFn onUnload;

        public string Name { get; private set; }
        public string Path { get; }

        RethalynModule(string path) { Path = path; }

        /// Returns the shared module for `path`, loading it on first use. Pair with Release().
        public static RethalynModule Acquire(string path)
        {
            path = System.IO.Path.GetFullPath(path);
            if (!loaded.TryGetValue(path, out var m))
            {
                m = Load(path);
                loaded[path] = m;
            }
            m.refCount++;
            return m;
        }

        public void Release()
        {
            if (--refCount > 0 || lib == IntPtr.Zero) return;
            loaded.Remove(Path);
            onUnload?.Invoke(desc.user);
            NativeLoader.Close(lib);
            lib = IntPtr.Zero;
        }

        static RethalynModule Load(string path)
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

            m.Name = m.desc.name != IntPtr.Zero
                ? Marshal.PtrToStringAnsi(m.desc.name)
                : System.IO.Path.GetFileNameWithoutExtension(path);
            m.create = Bind<CreateInstanceFn>(m.desc.createInstance);
            m.onStart = Bind<LifecycleFn>(m.desc.onStart);
            m.onUpdate = Bind<UpdateFn>(m.desc.onUpdate);
            m.onDestroy = Bind<LifecycleFn>(m.desc.onDestroy);
            m.onUnload = Bind<UnloadFn>(m.desc.onUnload);
            return m;
        }

        static T Bind<T>(IntPtr p) where T : Delegate =>
            p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(p);

        /// Creates the per-object state. Without create_instance every object shares `user`.
        public IntPtr CreateInstance(ulong self)
        {
            if (create == null) return desc.user;
            var inst = create(desc.user, self);
            if (inst == IntPtr.Zero)
                throw new InvalidOperationException($"Rethalyn: module '{Name}' failed to create an instance");
            return inst;
        }

        public void Start(IntPtr inst, ulong self) => onStart?.Invoke(inst, self);
        public void Update(IntPtr inst, ulong self, float dt) => onUpdate?.Invoke(inst, self, dt);
        public void Destroy(IntPtr inst, ulong self) => onDestroy?.Invoke(inst, self);
    }
}
