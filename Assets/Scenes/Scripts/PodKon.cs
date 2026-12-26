using System.Collections;
using UnityEngine;

// Pri reci mu jako loutce odpada celist se zlatou zubni protezou, na konci pozdravu zarehta.
// Pri rozlouceni si omylem sfoukne svicku a odejde potme.
public class PodKon : Character
{
    // mista na obrazku PodKon.png, v jednotkach od stredu obrazku
    private static readonly Vector3 Knot = new Vector3(-1.435f, 3.975f, 0f);
    private static readonly Vector3 Pusa = new Vector3(0.17f, 1.955f, 0f);

    private const float RychlostPlamene = 5f;
    private const float CelistMax = 0.24f;      // o kolik celist nejvic klesne
    private const float ZacatekRehtani = 1.47f; // v nahravce PodKonPozdrav
    private const float ZacatekFoukani = 1.25f; // v nahravce PodKonSbohem
    private const float DobaZhasnuti = 0.3f;

    private Transform plamen;
    private Transform celist;
    private float dech;     // -1 az 1: jak plamen odfoukava rec
    private float zhasnuti; // 0 hori, 1 zhasnuto

    protected override void Awake()
    {
        base.Awake();
        PridejHlas();
        // Plamen a celist nejsou soucasti PodKon.png, jsou to samostatne obrazky, aby se mohly hybat.
        plamen = PridejCast("Plamen", transform, Knot, 1);
        celist = PridejCast("Celist", transform, Pusa, 2);
    }

    // Drobne rychle kroky, pred pultem dvakrat poskoci, jako by pres nej nevidel.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 11,
        DelkaKroku = 0.1f,
        Vyska = 0.22f,
        Naklon = 5f,
        Stlaceni = 0.03f,
        PoskokyNaKonci = 2,
        VyskaPoskoku = 0.6f,
        Chodidla = 4.4f
    };

    protected override IEnumerator Mluv(bool pozdrav)
    {
        float delka = Hlas.Rekni(pozdrav ? "PodKonPozdrav" : "PodKonSbohem");

        for (float cas = 0f; cas < delka; cas += Time.deltaTime)
        {
            float otevreni = Hlas.Otevreni;
            bool rehta = pozdrav && cas > ZacatekRehtani;
            bool fouka = !pozdrav && cas > ZacatekFoukani;

            // pri rehtani zaklani hlavu a trese se, pri foukani se nakloni ke svicce
            float naklon = Mathf.Sin(cas * 9f) * 1.5f;
            if (rehta) naklon = (-4f + Mathf.Sin(cas * 55f) * 1.2f) * Mathf.Clamp01((delka - cas) * 3f);
            if (fouka) naklon = 4f * Mathf.Clamp01((cas - ZacatekFoukani) * 8f) * Mathf.Clamp01((delka - cas) * 6f);
            Nakloni(naklon);

            if (celist != null)
            {
                celist.localPosition = Pusa + Vector3.down * (otevreni * (fouka ? 0.35f : 1f) * CelistMax);
                celist.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cas * 23f) * 3f * otevreni);
            }

            dech = fouka ? 1f : otevreni * 0.45f;
            if (fouka) zhasnuti = Mathf.Clamp01((cas - ZacatekFoukani) / DobaZhasnuti);
            yield return null;
        }
    }

    protected override void DomluvVse()
    {
        dech = 0f;
        if (celist == null) return;
        celist.localPosition = Pusa;
        celist.localRotation = Quaternion.identity;
    }

    // Plamen se kyve a meni vysku, barva zustava stejna. Dech ho ohyba od pusy.
    private void Update()
    {
        if (plamen == null) return;

        float cas = Time.time * RychlostPlamene;
        float naklon = (Mathf.PerlinNoise(cas * 0.5f, 0f) - 0.5f) * 24f + dech * 50f;
        float vyska = 0.8f + Mathf.PerlinNoise(cas, 10f) * 0.45f;
        float sirka = 1.15f - (vyska - 0.8f) * 0.5f;
        float zbyva = 1f - zhasnuti;

        plamen.localRotation = Quaternion.Euler(0f, 0f, naklon);
        plamen.localScale = new Vector3(sirka * zbyva, vyska * zbyva, 1f);
    }
}
