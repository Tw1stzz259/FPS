using NUnit.Framework;
using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Game/VFX/VfxCatalog")]
public class VfxCatalog : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public VfxEvent key;
        public GameObject prefab;
        [Min(0)] public int prewarm;
        [Min(1)] public int maxSize;  //限制一下最大最小值
    }

    public List<Entry> entries = new();

    private Dictionary<VfxEvent, Entry> _map;   //把特效事件的key和具体的数据做映射

    public bool TryGet(VfxEvent key, out Entry entry)  //传特效事件的key和具体信息进来返回所需的预设体信息
    {
        if (_map == null) BuildMap();
        return _map.TryGetValue(key, out entry) && entry.prefab != null;
    }

    private void BuildMap()
    {
        _map = new Dictionary<VfxEvent, Entry>(entries.Count);
        foreach (var e in entries)
            _map[e.key] = e; 
    }

}

