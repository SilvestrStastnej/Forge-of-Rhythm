using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEngine;

public class TextManager : MonoBehaviour
{
    // texty jednoho zakaznika v Resources/Text.json
    private class TextyZakaznika
    {
        public List<string> pozadavky = new List<string>();
        public List<string> rozlouceni = new List<string>();
        public Dictionary<Nalada, List<string>> reakce = new Dictionary<Nalada, List<string>>();
    }

    private Dictionary<string, TextyZakaznika> quoteDictionary;

    void Awake()
    {
        LoadQuotesFromJson();
    }

    private void LoadQuotesFromJson()
    {
        TextAsset jsonFile = Resources.Load<TextAsset>("Text");

        if (jsonFile != null)
        {
            quoteDictionary = JsonConvert.DeserializeObject<Dictionary<string, TextyZakaznika>>(jsonFile.text);
        }
        else
        {
            Debug.LogError("Nada");
        }
    }

    public IReadOnlyList<string> GetDemands(string characterId)
    {
        if (quoteDictionary != null && quoteDictionary.TryGetValue(characterId, out TextyZakaznika texty))
            return texty.pozadavky;

        return new List<string>();
    }

    // rozlouceni podle nalady; kdyz pro ni v Text.json nic neni, plati obycejne rozlouceni
    public string GetRandomByeQuote(string characterId, Nalada nalada)
    {
        if (quoteDictionary == null || !quoteDictionary.TryGetValue(characterId, out TextyZakaznika texty))
            return "";

        if (!texty.reakce.TryGetValue(nalada, out List<string> vety) || vety.Count == 0)
            vety = texty.rozlouceni;

        return vety.Count > 0 ? vety[Random.Range(0, vety.Count)] : "";
    }
}
