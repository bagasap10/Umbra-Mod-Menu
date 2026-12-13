using System;
using System.Collections.Generic;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace UmbraMenu
{
    internal static class CatalogIcons
    {
        internal const int MaximumLoads = 128;
        private sealed class Entry
        {
            public AsyncOperationHandle<Sprite> Handle;
            public long Used;
            public bool FailedToStart;
        }
        private static readonly Dictionary<object, Entry> loads = new Dictionary<object, Entry>();
        private static long clock;
        public static Sprite Get(ItemDef def) => def == null ? null : Get(def.GetIcon(), def.GetIconReference());
        public static Sprite Get(EquipmentDef def) => def == null ? null : Get(def.GetIcon(), def.GetIconReference());

        private static Sprite Get(Sprite legacyIcon, AssetReferenceT<Sprite> reference)
        {
            if (legacyIcon) return legacyIcon;
            if (reference == null || !reference.RuntimeKeyIsValid()) return null;
            object key = reference.RuntimeKey;
            if (loads.TryGetValue(key, out var entry) && !entry.FailedToStart && !entry.Handle.IsValid())
            {
                // A stale handle no longer owns an Addressables reference.
                loads.Remove(key);
                entry = null;
            }
            if (entry == null)
            {
                if (loads.Count >= MaximumLoads && !EvictOldestCompleted()) return null;
                entry = new Entry();
                try
                {
                    entry.Handle = Addressables.LoadAssetAsync<Sprite>(key);
                    entry.FailedToStart = !entry.Handle.IsValid();
                }
                catch (Exception error)
                {
                    entry.FailedToStart = true;
                    Debug.LogWarning("Umbra: icon load failed: " + error.Message);
                }
                loads.Add(key, entry);
            }
            entry.Used = ++clock;
            var handle = entry.Handle;
            return handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded ? handle.Result : null;
        }

        private static bool EvictOldestCompleted()
        {
            object oldest = null;
            long used = long.MaxValue;
            foreach (var pair in loads)
            {
                var handle = pair.Value.Handle;
                if (handle.IsValid() && handle.Status == AsyncOperationStatus.None) continue;
                if (pair.Value.Used < used) { used = pair.Value.Used; oldest = pair.Key; }
            }
            if (oldest == null) return false;
            var evicted = loads[oldest].Handle;
            loads.Remove(oldest);
            ReleaseHandle(evicted);
            return true;
        }

        private static void ReleaseHandle(AsyncOperationHandle<Sprite> handle)
        {
            try { if (handle.IsValid()) Addressables.Release(handle); }
            catch (Exception error) { Debug.LogWarning("Umbra: icon cleanup failed: " + error.Message); }
        }

        public static void Release()
        {
            foreach (var entry in loads.Values) ReleaseHandle(entry.Handle);
            loads.Clear();
            clock = 0;
        }
    }
}
