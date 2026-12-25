using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Obrazovka s vysledkem kovani: stary pergamenovy svitek (GDD 5.6).
// Otevira a zavira se trhane jako stop-motion papir, 12 snimku za vterinu.
// Vytvari se cely v kodu, v editoru neni co zapojovat. Obrazky jsou v Resources/Svitek.
public class SvitekVysledku : MonoBehaviour
{
    private const float SnimkuZaVterinu = 12f;
    private const int SnimkuOtevreni = 12;
    private const int SnimkuZavreni = 8;
    private const float BlikaniNapovedy = 0.5f; // po kolika sekundach se zmeni jas napovedy
    private const int SloupcuArchu = 4;      // snimky jsou v archu po ctyrech vedle sebe

    // rozmery obrazku Svitek.png, podle nich se umistuji texty
    private const float SirkaObrazku = 1760f;
    private const float VyskaObrazku = 2048f;
    private const float VyskaSvitku = 590f;  // v jednotkach canvasu, ten je vysoky 600

    private static readonly Color Inkoust = new Color32(52, 28, 14, 255);
    private static readonly Color Cervena = new Color32(120, 28, 16, 255);

    // cisla po cesku: 8 450 a 92,4
    private static readonly NumberFormatInfo CeskaCisla = new NumberFormatInfo
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ","
    };

    private RawImage obrazek;
    private RectTransform texty;
    private Texture2D svitek;
    private Texture2D archOtevreni;
    private Texture2D archZavreni;

    private TextMeshProUGUI nazev;
    private TextMeshProUGUI skore;
    private TextMeshProUGUI presnost;
    private TextMeshProUGUI nejlepsi;
    private TextMeshProUGUI napoveda;

    public static SvitekVysledku Vytvor()
    {
        // vlastni canvas nad ostatnimi, se stejnym meritkem jako canvas ve scene
        var obj = new GameObject("SvitekVysledku", typeof(RectTransform));
        var canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var meritko = obj.AddComponent<CanvasScaler>();
        meritko.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        meritko.referenceResolution = new Vector2(800f, 600f);
        meritko.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var vysledky = obj.AddComponent<SvitekVysledku>();
        vysledky.Postav();
        return vysledky;
    }

    // otevre svitek, pocka na kliknuti levym tlacitkem a zase ho zavre
    public IEnumerator Ukaz(string nazevSkladby, VysledekKovani vysledek, BestResult best)
    {
        nazev.text = nazevSkladby;
        skore.text = vysledek.score.ToString("N0", CeskaCisla);
        presnost.text = vysledek.Acuracy.ToString("F1", CeskaCisla) + " %";
        nejlepsi.text =
            "Nejlepší skóre: " + best.bestScore.ToString("N0", CeskaCisla) + "\n" +
            "Nejlepší přesnost: " + best.bestAccuracy.ToString("F1", CeskaCisla) + " %";

        yield return Prehraj(archOtevreni, SnimkuOtevreni);

        obrazek.texture = svitek;
        obrazek.uvRect = new Rect(0f, 0f, 1f, 1f);

        // texty naskoci stejne trhane jako papir
        var snimek = new WaitForSeconds(1f / SnimkuZaVterinu);
        texty.gameObject.SetActive(true);
        texty.localScale = Vector3.one * 1.12f;
        yield return snimek;
        texty.localScale = Vector3.one * 0.96f;
        yield return snimek;
        texty.localScale = Vector3.one;

        // kliknuti behem otevirani se nepocita, treba kdyz hrac jeste dohrava posledni notu
        yield return null;
        float cas = 0f;
        while (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
        {
            cas += Time.deltaTime;
            napoveda.alpha = Mathf.FloorToInt(cas / BlikaniNapovedy) % 2 == 0 ? 1f : 0.45f;
            yield return null;
        }

        texty.gameObject.SetActive(false);
        yield return Prehraj(archZavreni, SnimkuZavreni);
        obrazek.enabled = false;
    }

    private IEnumerator Prehraj(Texture2D arch, int pocet)
    {
        int radku = Mathf.CeilToInt((float)pocet / SloupcuArchu);
        var snimek = new WaitForSeconds(1f / SnimkuZaVterinu);

        obrazek.texture = arch;
        obrazek.enabled = true;
        for (int i = 0; i < pocet; i++)
        {
            // prvni snimek je vlevo nahore, uvRect se pocita odspodu
            obrazek.uvRect = new Rect(
                (float)(i % SloupcuArchu) / SloupcuArchu,
                1f - (i / SloupcuArchu + 1f) / radku,
                1f / SloupcuArchu,
                1f / radku);
            yield return snimek;
        }
    }

    private void Postav()
    {
        svitek = NactiObrazek("Svitek/Svitek");
        archOtevreni = NactiObrazek("Svitek/SvitekOtevreni");
        archZavreni = NactiObrazek("Svitek/SvitekZavreni");

        var obj = new GameObject("Svitek", typeof(RectTransform));
        obj.transform.SetParent(transform, false);
        obrazek = obj.AddComponent<RawImage>();
        obrazek.raycastTarget = false;
        obrazek.enabled = false;
        obrazek.rectTransform.sizeDelta =
            new Vector2(VyskaSvitku * SirkaObrazku / VyskaObrazku, VyskaSvitku);

        texty = new GameObject("Texty", typeof(RectTransform)).GetComponent<RectTransform>();
        texty.SetParent(obj.transform, false);
        texty.anchorMin = Vector2.zero;
        texty.anchorMax = Vector2.one;
        texty.offsetMin = Vector2.zero;
        texty.offsetMax = Vector2.zero;

        // mista na svitku v pixelech obrazku: x a y leveho horniho rohu, sirka, vyska
        nazev = Text("Nazev", new Rect(480f, 400f, 800f, 150f), PismoHry.Nadpis, 122f, Cervena, TextAlignmentOptions.Center);
        nazev.enableAutoSizing = true; // dlouhy nazev se zmensi, aby se vesel na radek
        nazev.fontSizeMax = nazev.fontSize;
        nazev.fontSizeMin = nazev.fontSize * 0.4f;

        Text("SkorePopis", new Rect(505f, 600f, 400f, 160f), PismoHry.Text, 84f, Inkoust, TextAlignmentOptions.Left).text = "Skóre";
        skore = Text("Skore", new Rect(755f, 600f, 500f, 160f), PismoHry.Nadpis, 104f, Inkoust, TextAlignmentOptions.Right);

        Text("PresnostPopis", new Rect(505f, 770f, 400f, 160f), PismoHry.Text, 84f, Inkoust, TextAlignmentOptions.Left).text = "Přesnost";
        presnost = Text("Presnost", new Rect(755f, 770f, 500f, 160f), PismoHry.Nadpis, 118f, Cervena, TextAlignmentOptions.Right);

        nejlepsi = Text("Nejlepsi", new Rect(480f, 1030f, 800f, 150f), PismoHry.Text, 54f, Inkoust, TextAlignmentOptions.Center);

        // napoveda je na spodni rolce, kde pod ni neni zadna kresba
        napoveda = Text("Napoveda", new Rect(330f, 1874f, 1100f, 96f), PismoHry.Text, 64f, Inkoust, TextAlignmentOptions.Center);
        napoveda.text = "Klikni levým tlačítkem myši";

        texty.gameObject.SetActive(false);
    }

    private TextMeshProUGUI Text(string jmeno, Rect misto, TMP_FontAsset pismo, float velikost,
        Color barva, TextAlignmentOptions zarovnani)
    {
        var obj = new GameObject(jmeno, typeof(RectTransform));
        obj.transform.SetParent(texty, false);

        var text = obj.AddComponent<TextMeshProUGUI>();
        if (pismo != null)
            text.font = pismo;
        text.fontSize = velikost * VyskaSvitku / VyskaObrazku;
        text.color = barva;
        text.alignment = zarovnani;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(misto.xMin / SirkaObrazku, 1f - misto.yMax / VyskaObrazku);
        rect.anchorMax = new Vector2(misto.xMax / SirkaObrazku, 1f - misto.yMin / VyskaObrazku);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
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
