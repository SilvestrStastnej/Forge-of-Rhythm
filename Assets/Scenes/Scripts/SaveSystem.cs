using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

[System.Serializable]
public class BestResult
{
    public float bestScore;
    public float bestAccuracy;
}

// co si hra pamatuje krome vysledku skladeb
[System.Serializable]
public class StavHry
{
    public int zlataky;
}

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    // novy pocet zlataku po kazde zmene
    public static event Action<int> ZlatakyZmena;

    private string filePath;
    private string cestaStavu;
    private StavHry stav = new StavHry();

    public int Zlataky => stav.zlataky;

    private void Awake()
    {

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        filePath = Path.Combine(Application.persistentDataPath, "SongData.json");

        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, "{}");
        }

        cestaStavu = Path.Combine(Application.persistentDataPath, "StavHry.json");
        if (File.Exists(cestaStavu))
            stav = JsonConvert.DeserializeObject<StavHry>(File.ReadAllText(cestaStavu)) ?? new StavHry();
    }

    public void PridejZlataky(int kolik)
    {
        if (kolik <= 0) return;

        stav.zlataky += kolik;
        File.WriteAllText(cestaStavu, JsonConvert.SerializeObject(stav, Formatting.Indented));
        ZlatakyZmena?.Invoke(stav.zlataky);
    }

    [ContextMenu("Open Save Folder")]
    private void OpenSaveFolder()
    {
        string folder = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
        {
            Application.OpenURL(folder);
        }
    }

    private Dictionary<string, BestResult> LoadAll()
    {
        if (!File.Exists(filePath))
            return new Dictionary<string, BestResult>();

        string json = File.ReadAllText(filePath);
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, BestResult>();

        return JsonConvert.DeserializeObject<Dictionary<string, BestResult>>(json)
               ?? new Dictionary<string, BestResult>();
    }

    public void SaveResult(string songId, float score, float accuracy)
    {
        Dictionary<string, BestResult> data = LoadAll();

        if (!data.TryGetValue(songId, out BestResult entry) || entry == null)
        {
            entry = new BestResult();
            data[songId] = entry;
        }

        entry.bestScore = Mathf.Max(entry.bestScore, score);
        entry.bestAccuracy = Mathf.Max(entry.bestAccuracy, accuracy);

        File.WriteAllText(filePath, JsonConvert.SerializeObject(data, Formatting.Indented));
    }

    public BestResult GetBest(string songId)
    {
        Dictionary<string, BestResult> data = LoadAll();
        return data.TryGetValue(songId, out BestResult entry) && entry != null
            ? entry
            : new BestResult();
    }
}