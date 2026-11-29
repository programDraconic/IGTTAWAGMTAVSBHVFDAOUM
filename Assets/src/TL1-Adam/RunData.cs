using System;
using System.Collections.Generic;
using UnityEngine;

// Marker for any team's persistent data container.
// A container is a plain C# class with PUBLIC FIELDS (no properties, no
// Dictionary, no GameObject/ScriptableObject references: store IDs instead).
public interface IRunData
{
    // Called when a new run starts. Run-scoped data resets to defaults;
    // profile-scoped data (kept across runs) does nothing here.
    void ResetForNewRun();
}

// The bag that lives on RunSession. TL1 owns the bag; every team owns its
// own container type. RunData never needs to know what is inside them.
public class RunData
{
    private readonly Dictionary<Type, IRunData> containers = new Dictionary<Type, IRunData>();

    // Returns this type's container, creating it with defaults on first use.
    public T Get<T>() where T : class, IRunData, new()
    {
        IRunData existing;
        if (containers.TryGetValue(typeof(T), out existing))
            return (T)existing;

        T created = new T();
        containers[typeof(T)] = created;
        return created;
    }

    public bool Has<T>() where T : class, IRunData
    {
        return containers.ContainsKey(typeof(T));
    }

    public void ResetForNewRun()
    {
        foreach (IRunData container in containers.Values)
            container.ResetForNewRun();
    }

    // ---- Save/load (feeds the persistence layer, Diagram 0's D1/D2/D3) ----

    [Serializable]
    public class Entry
    {
        public string type;   // assembly-qualified type name
        public string json;   // that container as JSON
    }

    [Serializable]
    public class Snapshot
    {
        public List<Entry> entries = new List<Entry>();
    }

    public string ToJson()
    {
        Snapshot snapshot = new Snapshot();
        foreach (KeyValuePair<Type, IRunData> pair in containers)
        {
            snapshot.entries.Add(new Entry
            {
                type = pair.Key.AssemblyQualifiedName,
                json = JsonUtility.ToJson(pair.Value)
            });
        }
        return JsonUtility.ToJson(snapshot);
    }

    // Loads a snapshot INTO the existing containers (same objects, so anything
    // already holding a reference sees the new values). Containers that exist
    // but are missing from the snapshot are reset to defaults.
    public void LoadJson(string json)
    {
        Snapshot snapshot = JsonUtility.FromJson<Snapshot>(json);
        if (snapshot == null) return;

        HashSet<Type> loaded = new HashSet<Type>();
        foreach (Entry entry in snapshot.entries)
        {
            Type type = Type.GetType(entry.type);
            if (type == null || !typeof(IRunData).IsAssignableFrom(type))
            {
                Debug.LogWarning("RunData: skipped unknown saved type " + entry.type);
                continue;
            }

            IRunData existing;
            if (containers.TryGetValue(type, out existing))
                JsonUtility.FromJsonOverwrite(entry.json, existing);
            else
                containers[type] = (IRunData)JsonUtility.FromJson(entry.json, type);

            loaded.Add(type);
        }

        foreach (KeyValuePair<Type, IRunData> pair in containers)
        {
            if (!loaded.Contains(pair.Key))
                pair.Value.ResetForNewRun();
        }
    }
}
