using System;
using System.IO;
using UnityEngine;

namespace SkylineEscape
{
    /// <summary>
    /// Local JSON save with atomic writes (temp file + replace) and a rolling backup,
    /// so a crash mid-write never destroys progress. Persistence is behind ISaveBackend
    /// so a cloud backend can be added later.
    /// </summary>
    public interface ISaveBackend
    {
        SaveData Load();
        void Save(SaveData data);
    }

    public class LocalFileBackend : ISaveBackend
    {
        readonly string path;
        string Tmp => path + ".tmp";
        string Bak => path + ".bak";

        public LocalFileBackend(string fileName = "save.json") =>
            path = Path.Combine(Application.persistentDataPath, fileName);

        public SaveData Load()
        {
            foreach (var p in new[] { path, Bak })
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(p));
                    if (data != null) return data;
                }
                catch (Exception e) { Debug.LogWarning($"Save read failed ({p}): {e.Message}"); }
            }
            return null;
        }

        public void Save(SaveData data)
        {
            try
            {
                File.WriteAllText(Tmp, JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Copy(path, Bak, true);
                File.Copy(Tmp, path, true);
                File.Delete(Tmp);
            }
            catch (Exception e) { Debug.LogError($"Save write failed: {e.Message}"); }
        }
    }

    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }
        public SaveData Data { get; private set; }
        ISaveBackend backend;
        bool dirty;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            backend = new LocalFileBackend();
            Data = backend.Load() ?? new SaveData();
            Data.Validate();
        }

        public void MarkDirty() => dirty = true;

        public void Flush()
        {
            if (!dirty) return;
            Data.Validate();
            backend.Save(Data);
            dirty = false;
        }

        public void RecordLevel(int level, int stars, int score)
        {
            var r = Data.GetResult(level);
            if (r == null) { r = new LevelResult { level = level }; Data.levelResults.Add(r); }
            r.stars = Math.Max(r.stars, stars);
            r.bestScore = Math.Max(r.bestScore, score);
            Data.highestUnlockedLevel = Math.Max(Data.highestUnlockedLevel, level + 1);
            MarkDirty();
            Flush();
        }

        public void AddCurrency(int coins, int gems = 0)
        {
            Data.coins += coins;
            Data.gems += gems;
            MarkDirty();
        }

        // Mobile can kill the app without OnDestroy; flush on pause/quit.
        void OnApplicationPause(bool paused) { if (paused) Flush(); }
        void OnApplicationQuit() => Flush();
    }
}
