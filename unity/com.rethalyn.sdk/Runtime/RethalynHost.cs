using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;

namespace Rethalyn
{
    /// Owns the host API table and the entity handle registry shared by all modules.
    public static class RethalynHost
    {
        static readonly Dictionary<ulong, Transform> entities = new Dictionary<ulong, Transform>();
        static readonly Dictionary<Transform, ulong> handles = new Dictionary<Transform, ulong>();
        static ulong nextHandle = 1;

        // Delegates are held in static fields so the GC never collects them
        // while native code holds the function pointers.
        static readonly LogFn sLog = Log;
        static readonly FindEntityFn sFind = FindEntity;
        static readonly GetVec3Fn sGetPos = GetPosition;
        static readonly SetVec3Fn sSetPos = SetPosition;
        static readonly GetQuatFn sGetRot = GetRotation;
        static readonly SetQuatFn sSetRot = SetRotation;
        static readonly TimeFn sTime = TimeSeconds;

        public static RthHostApi Api => new RthHostApi
        {
            size = (uint)Marshal.SizeOf<RthHostApi>(),
            abiVersion = RethalynModule.AbiVersion,
            log = Marshal.GetFunctionPointerForDelegate(sLog),
            findEntity = Marshal.GetFunctionPointerForDelegate(sFind),
            getPosition = Marshal.GetFunctionPointerForDelegate(sGetPos),
            setPosition = Marshal.GetFunctionPointerForDelegate(sSetPos),
            getRotation = Marshal.GetFunctionPointerForDelegate(sGetRot),
            setRotation = Marshal.GetFunctionPointerForDelegate(sSetRot),
            timeSeconds = Marshal.GetFunctionPointerForDelegate(sTime),
        };

        public static ulong HandleFor(Transform t)
        {
            if (t == null) return 0;
            if (handles.TryGetValue(t, out var h)) return h;
            h = nextHandle++;
            handles[t] = h; entities[h] = t;
            return h;
        }

        public static void Release(Transform t)
        {
            if (t != null && handles.TryGetValue(t, out var h)) { handles.Remove(t); entities.Remove(h); }
        }

        static bool TryGet(ulong h, out Transform t) => entities.TryGetValue(h, out t) && t != null;

        [MonoPInvokeCallback(typeof(LogFn))]
        static void Log(RthLogLevel level, IntPtr utf8)
        {
            var msg = "[Rethalyn] " + Utf8(utf8);
            if (level == RthLogLevel.Error) Debug.LogError(msg);
            else if (level == RthLogLevel.Warn) Debug.LogWarning(msg);
            else Debug.Log(msg);
        }

        [MonoPInvokeCallback(typeof(FindEntityFn))]
        static ulong FindEntity(IntPtr utf8)
        {
            var go = GameObject.Find(Utf8(utf8));
            return go ? HandleFor(go.transform) : 0;
        }

        [MonoPInvokeCallback(typeof(GetVec3Fn))]
        static int GetPosition(ulong e, out RthVec3 v)
        {
            v = default;
            if (!TryGet(e, out var t)) return -1;
            var p = t.position; v.x = p.x; v.y = p.y; v.z = p.z; return 0;
        }

        [MonoPInvokeCallback(typeof(SetVec3Fn))]
        static int SetPosition(ulong e, RthVec3 v)
        {
            if (!TryGet(e, out var t)) return -1;
            t.position = new Vector3(v.x, v.y, v.z); return 0;
        }

        [MonoPInvokeCallback(typeof(GetQuatFn))]
        static int GetRotation(ulong e, out RthQuat q)
        {
            q = default;
            if (!TryGet(e, out var t)) return -1;
            var r = t.rotation; q.x = r.x; q.y = r.y; q.z = r.z; q.w = r.w; return 0;
        }

        [MonoPInvokeCallback(typeof(SetQuatFn))]
        static int SetRotation(ulong e, RthQuat q)
        {
            if (!TryGet(e, out var t)) return -1;
            t.rotation = new Quaternion(q.x, q.y, q.z, q.w); return 0;
        }

        [MonoPInvokeCallback(typeof(TimeFn))]
        static float TimeSeconds() => Time.time;

        static string Utf8(IntPtr p)
        {
            if (p == IntPtr.Zero) return string.Empty;
            int len = 0; while (Marshal.ReadByte(p, len) != 0) len++;
            var buf = new byte[len]; Marshal.Copy(p, buf, 0, len);
            return System.Text.Encoding.UTF8.GetString(buf);
        }
    }
}
