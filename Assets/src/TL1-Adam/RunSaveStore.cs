using System;
using System.IO;
using UnityEngine;

// Reads and writes the one save file. Plain C# + a path, so tests can point
// it at a temp file.
public class RunSaveStore
{
    private const int CurrentVersion = 1;

    [Serializable]
    public class SaveFile
    {
        public int version;
        public string data;   // RunData snapshot JSON
    }

    private readonly string path;

    public RunSaveStore(string path)
    {
        this.path = path;
    }

    public static string DefaultPath
    {
        get { return Path.Combine(Application.persistentDataPath, "runsave.json"); }
    }

    public static bool HasDefaultSave
    {
        get { return new RunSaveStore(DefaultPath).Exists; }
    }

    public bool Exists { get { return File.Exists(path); } }

    public void Save(string snapshotJson)
    {
        SaveFile file = new SaveFile { version = CurrentVersion, data = snapshotJson };
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(file));   // write aside, then swap,
        if (File.Exists(path)) File.Delete(path);             // so a crash can't leave half a save
        File.Move(temp, path);
    }

    public bool TryLoad(out string snapshotJson)
    {
        snapshotJson = null;
        if (!File.Exists(path)) return false;

        try
        {
            SaveFile file = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path));
            if (file == null || file.version != CurrentVersion || string.IsNullOrEmpty(file.data))
                return false;

            snapshotJson = file.data;
            return true;
        }
        catch (Exception)
        {
            return false;   // corrupt file: treat as no save
        }
    }

    public void Delete()
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
