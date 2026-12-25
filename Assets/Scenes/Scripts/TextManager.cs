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

    public string GetRandomByeQuote(string characterId)
    {
        if (quoteDictionary != null && quoteDictionary.TryGetValue(characterId, out TextyZakaznika texty)
            && texty.rozlouceni.Count > 0)
        {
            return texty.rozlouceni[Random.Range(0, texty.rozlouceni.Count)];
        }
        return "";
    }
}
