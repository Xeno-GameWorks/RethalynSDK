using System;
using System.IO;
using UnityEngine;

namespace Rethalyn
{
    /// Attach to a GameObject to drive it from a native Rethalyn module.
    /// `modulePath` is relative to StreamingAssets/Rethalyn, or absolute.
    public sealed class RethalynBehaviour : MonoBehaviour
    {
        [Tooltip("Module library, e.g. libspinner.so / spinner.dll (relative to StreamingAssets/Rethalyn)")]
        public string modulePath;

        RethalynModule module;
        IntPtr instance;
        ulong self;

        void Awake()
        {
            var path = Path.IsPathRooted(modulePath)
                ? modulePath
                : Path.Combine(Application.streamingAssetsPath, "Rethalyn", modulePath);
            try
            {
                module = RethalynModule.Acquire(path);
                self = RethalynHost.HandleFor(transform);
                instance = module.CreateInstance(self);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                module?.Release();
                module = null;
                enabled = false;
            }
        }

        void Start() => module?.Start(instance, self);
        void Update() => module?.Update(instance, self, Time.deltaTime);

        void OnDestroy()
        {
            if (module == null) return;
            module.Destroy(instance, self);
            module.Release();
            module = null;
            RethalynHost.Release(transform);
        }
    }
}
