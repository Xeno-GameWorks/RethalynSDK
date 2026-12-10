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
        ulong self;

        void Awake()
        {
            var path = Path.IsPathRooted(modulePath)
                ? modulePath
                : Path.Combine(Application.streamingAssetsPath, "Rethalyn", modulePath);
            try { module = RethalynModule.Load(path); }
            catch (System.Exception e) { Debug.LogException(e, this); enabled = false; return; }
            self = RethalynHost.HandleFor(transform);
        }

        void Start() => module?.Start(self);
        void Update() => module?.Update(self, Time.deltaTime);

        void OnDestroy()
        {
            if (module == null) return;
            module.Destroy(self);
            module.Dispose();
            RethalynHost.Release(transform);
        }
    }
}
