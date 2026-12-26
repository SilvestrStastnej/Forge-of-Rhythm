using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Nastenka s objednavkou zakaznika (GDD 4.3): drevena deska s pergamenem a listecky s volbami.
// Stoji ve svete za pultem, ale je videt jen kdyz hrac stoji u pultu a diva se na zakaznika.
// Vytvari se cela v kodu, v editoru neni co zapojovat.
// Obrazky jsou v Resources/Nastenka, obrazek predmetu se jmenuje stejne jako ItemData.
public class NastenkaObjednavky : MonoBehaviour
{
    // rozmery obrazku desky, vsechna mista nize jsou v jeho pixelech od leveho horniho rohu
    private const float Sirka = 1120f;
    private const float Vyska = 1440f;

    // kde deska visi: tesne za pultem vpravo od zakaznika, pred prkennou zastenou
    private static readonly Vector3 Pozice = new Vector3(-7.91f, 5.62f, -11.31f);
    private const float SirkaVeSvete = 3.95f;

    // retezy pokracuji nad obrazek desky az nad strechu, at neni videt jejich konec.
    // Spodek obrazku retezu se prolina do retezu, ktere uz na desce jsou.
    private const float SirkaRetezu = 80f;
    private const float VyskaRetezu = 1544f;
    private const float PresahRetezu = 64f;
    private static readonly float[] RetezyX = { 250f, 906f };

    private const float SchovanaVys = 2350f; // o tolik vys je deska cela schovana nad strechou
    private const float DobaPadu = 0.7f;
    private const float DobaOdskoku = 0.42f;
    private const float DobaDopadu = 0.6f; // od zacatku padu, pak uz do ni zakaznik muze klepat

    private static readonly Color Inkoust = new Color32(30, 14, 8, 255);
    private static readonly Color Cervena = new Color32(128, 20, 14, 255);

    private static readonly Dictionary<string, string> Nazvy = new Dictionary<string, string>
    {
        { "Podkova", "Podkova" },
        { "Sekera", "Sekera" },
        { "KratkyMec", "Krátký meč" },
        { "DlouhyMec", "Dlouhý meč" }
    };

    private Canvas canvas;
    private Controlz hrac;
    private RectTransform plocha; // sem patri vsechny obrazky a texty desky
    private bool maObsah;
    private bool dole;              // deska pada dolu nebo uz visi
    private float vys = SchovanaVys; // o kolik je deska prave vys, nez kde visi
    private float odkud;            // vyska na zacatku pohybu
    private float cas = DobaOdskoku; // na zacatku je schovana, zadny pohyb nebezi
    private float odKlepnuti = 10f; // jak dlouho uz se deska chveje po klepnuti
    private float silaKlepnuti;     // stupne

    // deska je dole pred hracem, ne schovana nad strechou
    public bool Visi => dole && cas >= DobaDopadu;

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
        canvas.enabled = false;

        var rect = (RectTransform)obj.transform;
        rect.sizeDelta = new Vector2(Sirka, Vyska);
        rect.position = Pozice;
        rect.rotation = Quaternion.Euler(0f, 180f, 0f); // licem k hraci
        rect.localScale = Vector3.one * (SirkaVeSvete / Sirka);

        var nastenka = obj.AddComponent<NastenkaObjednavky>();
        nastenka.canvas = canvas;
        nastenka.hrac = FindAnyObjectByType<Controlz>();
        nastenka.Postav();
        return nastenka;
    }

    // deska shora spadne a odrazi se, pri odchodu se trochu zhoupne a vyskoci zpatky nahoru
    private void LateUpdate()
    {
        bool chci = maObsah && hrac != null && hrac.DivaSeNaZakaznika;
        if (chci != dole)
        {
            // pohyb navaze tam, kde deska prave je, i kdyz se hrac otoci v pulce
            dole = chci;
            odkud = vys;
            cas = 0f;
        }

        cas += Time.deltaTime;
        if (dole)
            vys = odkud * (1f - Odraz(Mathf.Clamp01(cas / DobaPadu)));
        else
            vys = Mathf.LerpUnclamped(odkud, SchovanaVys, Rozmach(Mathf.Clamp01(cas / DobaOdskoku)));

        plocha.anchoredPosition = new Vector2(0f, vys);
        // Podle casu, ne podle vysky: ta kvuli zaokrouhleni skonci tesne pod SchovanaVys
        // a deska by zvenku zustala videt nad strechou.
        canvas.enabled = dole || cas < DobaOdskoku;

        odKlepnuti += Time.deltaTime;
        float chveni = Mathf.Exp(-odKlepnuti * 9f) * Mathf.Sin(odKlepnuti * 45f) * silaKlepnuti;
        plocha.localRotation = Quaternion.Euler(0f, 0f, chveni);
    }

    // Text se pise postupne, jak zakaznik mluvi: 0 = nic, 1 = vsechno. Nejdriv nazev, pak pozadavky.
    // Volby jsou videt hned, hrac nemusi cekat.
    public void OdkryjText(float podil)
    {
        int znaku = Mathf.CeilToInt(Mathf.Clamp01(podil) * (nazev.text.Length + pozadavky.text.Length));
        nazev.maxVisibleCharacters = znaku;
        pozadavky.maxVisibleCharacters = Mathf.Max(0, znaku - nazev.text.Length);
        rozlouceni.maxVisibleCharacters = Mathf.CeilToInt(Mathf.Clamp01(podil) * rozlouceni.text.Length);
    }

    // obrazek predmetu se vynori a trochu vyskoci z papiru
    public void OdkryjObrazek(float podil)
    {
        podil = Mathf.Clamp01(podil);
        predmet.color = new Color(1f, 1f, 1f, podil);
        predmet.rectTransform.localScale = Vector3.one * (0.8f + 0.2f * podil + 0.12f * Mathf.Sin(Mathf.PI * podil));
    }

    // obrazek prileti zepredu a narazi do papiru: 0 = velky a skoro neviditelny, 1 = lezi na papiru
    public void PrirazObrazek(float podil)
    {
        podil = Mathf.Clamp01(podil);
        predmet.color = new Color(1f, 1f, 1f, podil);
        predmet.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, podil * podil);
    }

    // neco narazilo do desky (zobak datla, mec rytire), chvili se chveje
    public void Klepni(float sila = 0.7f)
    {
        silaKlepnuti = sila;
        odKlepnuti = 0f;
    }

    // 0 az 1: zrychluje jako pad, dole dvakrat mensim odrazem poskoci
    private static float Odraz(float t)
    {
        const float sila = 7.5625f;
        const float dil = 2.75f;
        if (t < 1f / dil)
            return sila * t * t;
        if (t < 2f / dil)
        {
            t -= 1.5f / dil;
            return 1f - (1f - (sila * t * t + 0.75f)) * 0.25f;
        }
        if (t < 2.5f / dil)
        {
            t -= 2.25f / dil;
            return 1f - (1f - (sila * t * t + 0.9375f)) * 0.25f;
        }
        t -= 2.625f / dil;
        return 1f - (1f - (sila * t * t + 0.984375f)) * 0.25f;
    }

    // 0 az 1: nejdriv kousek zpatky (deska poklesne), pak rychle pryc
    private static float Rozmach(float t)
    {
        return t * t * (2.35f * t - 1.35f);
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

        maObsah = true;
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
        maObsah = true;
    }

    public void Skryj()
    {
        maObsah = false;
    }

    private void Postav()
    {
        bezListecku = NactiObrazek("Nastenka/Nastenka");
        jedenListecek = NactiObrazek("Nastenka/Nastenka1");
        dvaListecky = NactiObrazek("Nastenka/Nastenka2");

        plocha = new GameObject("Plocha", typeof(RectTransform)).GetComponent<RectTransform>();
        plocha.SetParent(transform, false);
        plocha.sizeDelta = new Vector2(Sirka, Vyska);
        plocha.anchoredPosition = new Vector2(0f, vys);

        deska = Obrazek("Deska");
        deska.rectTransform.sizeDelta = new Vector2(Sirka, Vyska);
        deska.rectTransform.anchoredPosition = new Vector2(Sirka / 2f, -Vyska / 2f);

        Texture2D retez = NactiObrazek("Nastenka/Retez");
        foreach (float x in RetezyX)
        {
            RawImage obrazek = Obrazek("Retez");
            obrazek.texture = retez;
            obrazek.enabled = retez != null;
            obrazek.rectTransform.sizeDelta = new Vector2(SirkaRetezu, VyskaRetezu);
            obrazek.rectTransform.anchoredPosition = new Vector2(x, VyskaRetezu / 2f - PresahRetezu);
        }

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
        obj.transform.SetParent(plocha, false);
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
