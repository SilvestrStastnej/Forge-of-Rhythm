using System.Collections;
using UnityEngine;

// Pri reci otevira pusu a klesa mu brada, na konci pozdravu zarehta.
// Pri rozlouceni si omylem sfoukne svicku a odejde potme.
// Nastvany dupe a svicka mu vzplane, nadseny poskoci, uneseny se toci, rehta a svicka mu zustane svitit.
public class PodKon : Character
{
    // mista na obrazku PodKon.png, v jednotkach od stredu obrazku
    private static readonly Vector3 Knot = new Vector3(-1.435f, 3.975f, 0f);
    private static readonly Vector3 Pusa = new Vector3(0.17f, 1.795f, 0f);

    private const float RychlostPlamene = 5f;
    private const int SnimkuPusy = 6;           // Celist.png je pas obrazku od pootevrene po otevrenou pusu
    private const float RychlostPusy = 12f;     // za sekundu, aby pusa neskakala z jednoho snimku na druhy
    // podil delky nahravky, aby to sedelo i na jinak dlouhou
    private const float ZacatekRehtani = 0.5f;  // PodKonPozdrav
    private const float ZacatekFoukani = 0.71f; // PodKonSbohem
    private const float DobaObrazku = 0.5f;     // za jak dlouho pri rehtani vyskoci obrazek predmetu
    private const float DobaZhasnuti = 0.3f;

    private Transform plamen;
    private SpriteRenderer celist;  // zavrena pusa je primo v PodKon.png, pak je tahle cast skryta
    private readonly Sprite[] snimky = new Sprite[SnimkuPusy];
    private float dech;     // -1 az 1: jak plamen odfoukava rec
    private float zhasnuti; // 0 hori, 1 zhasnuto
    private float vzplanuti; // 0 obycejny plamen, 1 vysoky
    private AudioClip dupnuti;

    protected override void Awake()
    {
        base.Awake();
        PridejHlas();
        dupnuti = Resources.Load<AudioClip>("Zakaznici/Dupnuti");
        // Plamen a celist nejsou soucasti PodKon.png, jsou to samostatne obrazky, aby se mohly hybat.
        plamen = PridejCast("Plamen", transform, Knot, 1);
        VytvorPusu();
    }

    private void VytvorPusu()
    {
        Transform cast = PridejCast("Celist", transform, Pusa, 2);
        if (cast == null) return;

        celist = cast.GetComponent<SpriteRenderer>();
        Texture2D pas = celist.sprite.texture;
        float sirka = pas.width / (float)SnimkuPusy;
        for (int i = 0; i < SnimkuPusy; i++)
        {
            var vyrez = new Rect(i * sirka, 0f, sirka, pas.height);
            snimky[i] = Sprite.Create(pas, vyrez, new Vector2(0.5f, 0.5f), celist.sprite.pixelsPerUnit);
        }
        OtevriPusu(0f);
    }

    // 0 zavrena, 1 uplne otevrena
    private void OtevriPusu(float otevreni)
    {
        if (celist == null) return;

        int snimek = Mathf.Min(SnimkuPusy, Mathf.RoundToInt(otevreni * SnimkuPusy));
        celist.enabled = snimek > 0;
        if (snimek > 0) celist.sprite = snimky[snimek - 1];
    }

    // Drobne rychle kroky, pred pultem dvakrat poskoci, jako by pres nej nevidel.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 11,
        KrokyPrichodu = 18,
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
        switch (pozdrav ? Nalada.Zadna : Nalada)
        {
            case Nalada.Nastvany:
                vzplanuti = 1f;
                yield return Skakej(6, 0.3f, 0.15f, false, Dupni);
                yield return Rec(false, 0.8f);
                break;
            case Nalada.Nadseny:
                yield return Skakej(2, 0.7f, 0.26f);
                yield return Rec(false, 1.1f);
                break;
            case Nalada.Uneseny:
                vzplanuti = 1f;
                yield return Skakej(3, 0.9f, 0.42f, true);
                yield return Rec(true, 1.1f); // rehta a svicku nesfoukne
                break;
            default:
                yield return Rec(pozdrav, 1f);
                break;
        }
    }

    private void Dupni()
    {
        Hlas.Zvuk(dupnuti, 0.4f);
        OtresKamery.Zatres(0.03f);
    }

    // rehtani na konci = nahravka pozdravu, jinak rozlouceni, kde na konci fouka
    private IEnumerator Rec(bool pozdrav, float vyska)
    {
        float delka = Hlas.Rekni(pozdrav ? "PodKonPozdrav" : "PodKonSbohem", vyska);
        float zlom = delka * (pozdrav ? ZacatekRehtani : ZacatekFoukani); // konec slov
        float slova = Mathf.Max(0.01f, Hlas.Zaznelo(zlom));

        float pusa = 0f;

        for (float cas = 0f; cas < delka; cas += Time.deltaTime)
        {
            float otevreni = Hlas.Otevreni;
            bool rehta = pozdrav && cas > zlom;
            bool fouka = !pozdrav && cas > zlom;

            // pri rehtani zaklani hlavu a trese se, pri foukani se nakloni ke svicce
            float naklon = Mathf.Sin(cas * 9f) * 1.5f;
            if (rehta) naklon = (-4f + Mathf.Sin(cas * 55f) * 1.2f) * Mathf.Clamp01((delka - cas) * 3f);
            if (fouka) naklon = 4f * Mathf.Clamp01((cas - zlom) * 8f) * Mathf.Clamp01((delka - cas) * 6f);
            Nakloni(naklon);

            pusa = Mathf.MoveTowards(pusa, fouka ? otevreni * 0.35f : otevreni, RychlostPusy * Time.deltaTime);
            OtevriPusu(pusa);

            charManager.Nastenka.OdkryjText(Hlas.Zaznelo(cas) / slova);
            if (rehta) charManager.Nastenka.OdkryjObrazek((cas - zlom) / DobaObrazku);

            dech = fouka ? 1f : otevreni * 0.45f;
            if (fouka) zhasnuti = Mathf.Clamp01((cas - zlom) / DobaZhasnuti);
            yield return null;
        }
    }

    protected override void DomluvVse()
    {
        dech = 0f;
        vzplanuti = 0f;
        OtevriPusu(0f);
    }

    // Plamen se kyve a meni vysku, barva zustava stejna. Dech ho ohyba od pusy.
    private void Update()
    {
        if (plamen == null) return;

        float cas = Time.time * RychlostPlamene;
        float naklon = (Mathf.PerlinNoise(cas * 0.5f, 0f) - 0.5f) * 24f + dech * 50f;
        float vyska = 0.8f + Mathf.PerlinNoise(cas, 10f) * 0.45f;
        float sirka = 1.15f - (vyska - 0.8f) * 0.5f;
        vyska *= 1f + 0.8f * vzplanuti;
        float zbyva = 1f - zhasnuti;

        plamen.localRotation = Quaternion.Euler(0f, 0f, naklon);
        plamen.localScale = new Vector3(sirka * zbyva, vyska * zbyva, 1f);
    }
}
