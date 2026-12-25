using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Nastenka s objednavkou zakaznika (GDD 4.3): drevena deska s pergamenem a listecky s volbami.
// Stoji ve svete za pultem. Vytvari se cela v kodu, v editoru neni co zapojovat.
// Obrazky jsou v Resources/Nastenka, obrazek predmetu se jmenuje stejne jako ItemData.
public class NastenkaObjednavky : MonoBehaviour
{
    // rozmery obrazku desky, vsechna mista nize jsou v jeho pixelech od leveho horniho rohu
    private const float Sirka = 1120f;
    private const float Vyska = 1440f;

    // kde deska stoji: vpravo od zakaznika, ve stejne hloubce jako on
    private static readonly Vector3 Pozice = new Vector3(-10.05f, 6.47f, -15.71f);
    private const float SirkaVeSvete = 6.59f;

    private static readonly Color Inkoust = new Color32(30, 14, 8, 255);
    private static readonly Color Cervena = new Color32(128, 20, 14, 255);

    private static readonly Dictionary<string, string> Nazvy = new Dictionary<string, string>
    {
        { "Podkova", "Podkova" },
        { "Sekera", "Sekera" },
        { "KratkyMec", "Krátký meč" },
        { "DlouhyMec", "Dlouhý meč" }
    };

    private RawImage deska;
    private RawImage predmet;
    private TextMeshProUGUI nazev;
    private TextMeshProUGUI pozadavky;
    private TextMeshProUGUI rozlouceni;
    private TextMeshProUGUI volba1;
    private TextMeshProUGUI volba2;

    private Texture2D bezListecku;
    private Texture2D jedenListecek;
    private Texture2D dvaListecky;

    public static NastenkaObjednavky Vytvor()
    {
        var obj = new GameObject("NastenkaObjednavky", typeof(RectTransform));
        var canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rect = (RectTransform)obj.transform;
        rect.sizeDelta = new Vector2(Sirka, Vyska);
        rect.position = Pozice;
        rect.rotation = Quaternion.Euler(0f, 180f, 0f); // lícem k hraci, stejne jako text ve scene
        rect.localScale = Vector3.one * (SirkaVeSvete / Sirka);

        var nastenka = obj.AddComponent<NastenkaObjednavky>();
        nastenka.Postav();
        obj.SetActive(false);
        return nastenka;
    }

    // nova objednavka: nazev, obrazek, pozadavky a volby prijmout / odmitnout.
    // Zakaznik bez pozadavku (rytir) ma na papiru jen obrazek.
    public void UkazObjednavku(string jmenoPredmetu, IReadOnlyList<string> seznam)
    {
        bool maPozadavky = seznam.Count > 0;

        nazev.text = maPozadavky && Nazvy.TryGetValue(jmenoPredmetu, out string cesky) ? cesky : "";
        pozadavky.text = maPozadavky ? "•  " + string.Join("\n•  ", seznam) : "";
        rozlouceni.text = "";
        volba1.text = "1.  Přijmout";
        volba2.text = "2.  Odmítnout";
        deska.texture = dvaListecky;

        Texture2D obrazek = NactiObrazek("Nastenka/" + jmenoPredmetu);
        predmet.texture = obrazek;
        predmet.enabled = obrazek != null;
        if (obrazek != null)
        {
            predmet.rectTransform.sizeDelta = new Vector2(obrazek.width, obrazek.height);
            predmet.rectTransform.anchoredPosition = new Vector2(582f, maPozadavky ? -595f : -625f);
        }

        gameObject.SetActive(true);
    }

    // objednavka prijata: papir zustava, zbyde jen listecek s predanim
    public void UkazCekani()
    {
        volba1.text = "1.  Předat zboží";
        volba2.text = "";
        deska.texture = jedenListecek;
    }

    // na papiru zustane jen rozlouceni; bez textu (rytir) nastenka rovnou zmizi
    public void UkazRozlouceni(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            Skryj();
            return;
        }

        nazev.text = "";
        pozadavky.text = "";
        volba1.text = "";
        volba2.text = "";
        rozlouceni.text = text;
        predmet.enabled = false;
        deska.texture = bezListecku;
        gameObject.SetActive(true);
    }

    public void Skryj()
    {
        gameObject.SetActive(false);
    }

    private void Postav()
    {
        bezListecku = NactiObrazek("Nastenka/Nastenka");
        jedenListecek = NactiObrazek("Nastenka/Nastenka1");
        dvaListecky = NactiObrazek("Nastenka/Nastenka2");

        deska = Obrazek("Deska");
        deska.rectTransform.sizeDelta = new Vector2(Sirka, Vyska);
        deska.rectTransform.anchoredPosition = new Vector2(Sirka / 2f, -Vyska / 2f);

        predmet = Obrazek("Predmet");

        nazev = Text("Nazev", new Rect(180f, 235f, 805f, 165f), PismoHry.Nadpis, 138f, Cervena, TextAlignmentOptions.Center);
        pozadavky = Text("Pozadavky", new Rect(205f, 772f, 770f, 256f), PismoHry.Text, 96f, Inkoust, TextAlignmentOptions.TopLeft);
        pozadavky.lineSpacing = -16f;
        rozlouceni = Text("Rozlouceni", new Rect(215f, 300f, 735f, 620f), PismoHry.Text, 110f, Inkoust, TextAlignmentOptions.Center);
        volba1 = Text("Volba1", new Rect(212f, 1081f, 640f, 130f), PismoHry.Text, 100f, Inkoust, TextAlignmentOptions.Left);
        volba2 = Text("Volba2", new Rect(212f, 1240f, 640f, 130f), PismoHry.Text, 100f, Inkoust, TextAlignmentOptions.Left);
    }

    // kotva v levem hornim rohu desky, pozice je stred prvku
    private RectTransform Prvek(string jmeno)
    {
        var obj = new GameObject(jmeno, typeof(RectTransform));
        obj.transform.SetParent(transform, false);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        return rect;
    }

    private RawImage Obrazek(string jmeno)
    {
        var obrazek = Prvek(jmeno).gameObject.AddComponent<RawImage>();
        obrazek.raycastTarget = false;
        return obrazek;
    }

    private TextMeshProUGUI Text(string jmeno, Rect misto, TMP_FontAsset pismo, float velikost,
        Color barva, TextAlignmentOptions zarovnani)
    {
        var text = Prvek(jmeno).gameObject.AddComponent<TextMeshProUGUI>();
        if (pismo != null)
            text.font = pismo;
        text.color = barva;
        text.alignment = zarovnani;
        text.raycastTarget = false;
        // delsi text z Text.json se zmensi, aby se vesel na papir
        text.enableAutoSizing = true;
        text.fontSizeMax = velikost;
        text.fontSizeMin = velikost * 0.4f;

        RectTransform rect = text.rectTransform;
        rect.sizeDelta = new Vector2(misto.width, misto.height);
        rect.anchoredPosition = new Vector2(misto.center.x, -misto.center.y);
        return text;
    }

    private static Texture2D NactiObrazek(string cesta)
    {
        var textura = Resources.Load<Texture2D>(cesta);
        if (textura == null)
            Debug.LogWarning($"Obrazek {cesta} chybi v Resources.");
        return textura;
    }
}
