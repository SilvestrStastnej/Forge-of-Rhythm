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

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    // novy pocet zlataku po kazde zmene
    public static event Action<int> ZlatakyZmena;

    private string filePath;

    // Zatim jen do vypnuti hry, na disk se neukladaji. Ukladani hry prijde pozdeji (GDD 8).
    public int Zlataky { get; private set; }

    // id produktu koupenych v obchode (GDD 7.2), taky jen do vypnuti hry
    private readonly HashSet<string> koupeneProdukty = new HashSet<string>();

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
    }

    public void PridejZlataky(int kolik)
    {
        if (kolik <= 0) return;

        Zlataky += kolik;
        ZlatakyZmena?.Invoke(Zlataky);
    }

    public bool MaProdukt(string id)
    {
        return koupeneProdukty.Contains(id);
    }

    // kazdy produkt jde koupit jen jednou; false = uz ho ma nebo nema dost zlataku
    public bool KupProdukt(string id, int cena)
    {
        if (MaProdukt(id) || Zlataky < cena) return false;

        koupeneProdukty.Add(id);
        Zlataky -= cena;
        ZlatakyZmena?.Invoke(Zlataky);
        return true;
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