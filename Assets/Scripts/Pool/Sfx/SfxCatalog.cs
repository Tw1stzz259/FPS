using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "Game/SFX/SfxCatalog")]
public class SfxCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public SfxEvent key;

        [Header("Clip")]
        public AudioClip clip;

        [Header("Mix / 2D-3D")]
        [Range(0f, 1f)] public float spatialBlend; // 0=2D, 1=3D
        public AudioMixerGroup mixerGroup;

        [Header("Volume / Pitch (Randomized)")]
        [Range(0f, 1f)] public float volumeMin;
        [Range(0f, 1f)] public float volumeMax;
        public float pitchMin; // e.g. 0.95
        public float pitchMax; // e.g. 1.05

        [Header("3D Distance (only meaningful if spatialBlend>0)")]
        public float minDistance;
        public float maxDistance;

        [Header("Pooling")]
        public int prewarm;   // 可选：后续在启动时 Warmup
        public int maxSize;   // 可选：如果要按事件分池才用得上（现在是2D/3D两池播放器，所以通常不用）
    }

    public List<Entry> entries = new();

    private Dictionary<SfxEvent, Entry> _map;

    public bool TryGet(SfxEvent key, out Entry entry)
    {
        if (_map == null) BuildMap();
        return _map.TryGetValue(key, out entry) && entry.clip != null;
    }

    private void BuildMap()
    {
        _map = new Dictionary<SfxEvent, Entry>(entries.Count);
        foreach (var e in entries)
        {
            // 后者覆盖前者：方便你在列表里调整、替换
            _map[e.key] = Normalize(e);
        }
    }

    private static Entry Normalize(Entry e)
    {
        // 给一些默认值，避免漏填导致0距离/0音量
        if (e.volumeMin <= 0f && e.volumeMax <= 0f) { e.volumeMin = 1f; e.volumeMax = 1f; }
        if (e.volumeMax < e.volumeMin) (e.volumeMin, e.volumeMax) = (e.volumeMax, e.volumeMin);

        if (Mathf.Abs(e.pitchMin) < 0.0001f && Mathf.Abs(e.pitchMax) < 0.0001f) { e.pitchMin = 1f; e.pitchMax = 1f; }
        if (e.pitchMax < e.pitchMin) (e.pitchMin, e.pitchMax) = (e.pitchMax, e.pitchMin);

        if (e.minDistance <= 0f) e.minDistance = 1f;
        if (e.maxDistance <= 0f) e.maxDistance = 20f;
        if (e.maxDistance < e.minDistance) e.maxDistance = e.minDistance;

        if (e.prewarm < 0) e.prewarm = 0;
        if (e.maxSize < 1) e.maxSize = 1;

        return e;
    }
}
