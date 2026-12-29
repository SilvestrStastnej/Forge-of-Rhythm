using System.Collections;
using UnityEngine;

// Datel: mluvi ptaci reci a klepe zobakem do nastenky s objednavkou.
// Nastvany do ni busi, az se cela kyve, nadseny poskoci, uneseny se toci, zpiva a bubnuje.
// Porad trochu pelicha a pri kazdem prudkem pohybu z nej peri lita.
public class Drevo : Character
{
    // klouby na obrazku Drevo.png, v jednotkach od stredu obrazku
    private static readonly Vector3 Krk = new Vector3(-0.0333f, 1.9567f, 0f);
    private static readonly Vector3 KloubZobaku = new Vector3(-0.4667f, -0.0733f, 0f); // od krku

    private const float ZobakMax = 15f;     // stupne
    private const float NaklonKNastence = 12f;
    private const float DobaNaklonu = 0.16f;
    private const float DobaKlepnuti = 0.075f;

    // peri: podil cernych per, zbytek jsou cervena
    private const float CernychObvykle = 0.4f;
    private const float CernychNastvany = 0.8f;
    private const float CernychRadost = 0.1f;
    private const float PodilVpredu = 0.2f; // kolik per pada pred nim, ostatni za nim

    private Transform hlava;
    private Transform zobak;
    private AudioClip tuk;
    private Sprite cervenePero;
    private Sprite cernePero;
    private float doPera;

    private float uhelHlavy;
    private float cilHlavy;
    private float doZmeny;

    protected override void Awake()
    {
        base.Awake();
        PridejHlas();
        tuk = Resources.Load<AudioClip>("Zakaznici/Tuk");
        hlava = PridejCast("DrevoHlava", transform, Krk, 2);
        if (hlava != null)
            zobak = PridejCast("DrevoZobak", hlava, KloubZobaku, 1);

        cervenePero = Resources.Load<Sprite>("Zakaznici/PeroCervene");
        cernePero = Resources.Load<Sprite>("Zakaznici/PeroCerne");
        doPera = Random.Range(0.3f, 1f);
    }

    // pelicha, porad mu po jednom vypadavaji pera
    private void Update()
    {
        doPera -= Time.deltaTime;
        if (doPera > 0f) return;

        doPera = Random.Range(1.4f, 2.4f);
        PustPera(1, CernychObvykle, 4f, 0f);
    }

    // Utrhne pera z hlavy a ramen. Vetsina pada za nim, par pred nim; ta vpredu zacinaji na hrudi,
    // aby mu nezakryla hlavu. Vsechna leti od nej ven, aby byla videt.
    // Do strany a nahoru = nejvetsi rychlost, kterou je pohyb vyhodi.
    private void PustPera(int kolik, float podilCernych, float doStrany, float nahoru)
    {
        var material = GetComponent<SpriteRenderer>().sharedMaterial;
        for (int i = 0; i < kolik; i++)
        {
            float strana = Random.value < 0.5f ? -1f : 1f;
            bool vpredu = Random.value < PodilVpredu;
            Vector3 odkud;
            if (vpredu)
                odkud = new Vector3(strana * Random.Range(0.3f, 0.8f), Random.Range(0.8f, 1.3f), 0f);  // hrud
            else if (Random.value < 0.4f)
                odkud = new Vector3(strana * Random.Range(0.1f, 0.3f), Random.Range(2.2f, 2.8f), 0f);  // hlava
            else
                odkud = new Vector3(strana * Random.Range(0.6f, 0.95f), Random.Range(0.9f, 1.7f), 0f); // ramena

            Vector3 misto = transform.TransformPoint(odkud);
            misto.x = transform.position.x + strana * Mathf.Abs(misto.x - transform.position.x); // pri otocce se strany prohodi
            misto.z = transform.position.z + (vpredu ? Random.Range(1.2f, 1.8f) : Random.Range(-1.15f, -0.25f));

            var vyhozeni = new Vector2(strana * Random.Range(0.4f, 1f) * doStrany, nahoru * Random.Range(0.4f, 1.4f));
            if (vpredu) vyhozeni *= 0.25f; // jen se snese pres kosili, jinak by hned uletelo stranou
            Sprite pero = Random.value < podilCernych ? cernePero : cervenePero;
            Pero.Pust(pero, material, misto, vyhozeni, Random.Range(0.75f, 1.25f), vpredu);
        }
    }

    // pri odrazu a pri kazdem dopadu z nej vyleti cervene peri
    private IEnumerator SkakejAzPeriLita(int kolikrat, float vyska, float doba, bool otocky = false)
    {
        VyhodPeri();
        yield return Skakej(kolikrat, vyska, doba, otocky, VyhodPeri);
    }

    private void VyhodPeri() => PustPera(4, CernychRadost, 9f, 5f);

    // Obycejna klidna chuze.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 5,
        KrokyPrichodu = 8,
        DelkaKroku = 0.42f,
        Vyska = 0.35f,
        Naklon = 3f,
        Stlaceni = 0.012f,
        Chodidla = 3.69f
    };

    protected override IEnumerator Mluv(bool pozdrav)
    {
        if (pozdrav)
        {
            // text vycvrlika, obrazek predmetu vyklepe zobakem
            yield return Svitor("DrevoPozdrav", true);
            yield return Klepej(9, 0f, 0.75f);
            yield return new WaitForSeconds(0.12f);
            yield return Klepej(3, 0.75f, 1f);
            yield return Svitor("DrevoKuk", false);
        }
        else
        {
            yield return Rozluc();
        }
    }

    private IEnumerator Rozluc()
    {
        switch (Nalada)
        {
            case Nalada.Nastvany:
                yield return Svitor("DrevoSbohem", true, 0.72f);
                yield return Klepej(16, 1f, 1f, 2.2f);
                break;
            case Nalada.Nadseny:
                yield return SkakejAzPeriLita(2, 0.6f, 0.32f);
                yield return Svitor("DrevoSbohem", true, 1.1f);
                yield return Klepej(4, 1f, 1f);
                break;
            case Nalada.Uneseny:
                yield return SkakejAzPeriLita(3, 0.8f, 0.45f, true);
                yield return Svitor("DrevoPozdrav", true, 1.1f);
                yield return Klepej(9, 1f, 1f);
                yield return Svitor("DrevoKuk", false, 1.1f);
                break;
            default:
                yield return Svitor("DrevoSbohem", true);
                yield return Klepej(4, 1f, 1f);
                break;
        }
    }

    protected override void DomluvVse()
    {
        uhelHlavy = 0f;
        cilHlavy = 0f;
        Nastav(0f, 0f);
    }

    // Ptak hlavou nehybe plynule: skubne s ni, chvili ji drzi a skubne jinam.
    private IEnumerator Svitor(string nahravka, bool piseText, float vyska = 1f)
    {
        float delka = Hlas.Rekni(nahravka, vyska);
        doZmeny = 0f;

        for (float cas = 0f; cas < delka; cas += Time.deltaTime)
        {
            doZmeny -= Time.deltaTime;
            if (doZmeny <= 0f)
            {
                cilHlavy = cilHlavy > 0f ? Random.Range(-10f, -3f) : Random.Range(3f, 10f);
                doZmeny = Random.Range(0.12f, 0.3f);
            }

            uhelHlavy = Mathf.Lerp(uhelHlavy, cilHlavy, 1f - Mathf.Exp(-30f * Time.deltaTime));
            Nastav(uhelHlavy, Hlas.Otevreni);
            if (piseText) charManager.Nastenka.OdkryjText(Hlas.Zaznelo(cas));
            yield return null;
        }
        if (piseText) charManager.Nastenka.OdkryjText(1f);
    }

    // Nakloni se k nastence, rychle do ni klepe a zase se narovna.
    // Kazdym klepnutim se odkryje kus obrazku, od podilu odkryto do odkryje.
    // Kdyz nastenka nevisi (hrac se otocil nebo odesel), neklepe, nebo hned prestane.
    private IEnumerator Klepej(int kolikrat, float odkryto, float odkryje, float sila = 0.7f)
    {
        if (!charManager.Nastenka.Visi)
        {
            charManager.Nastenka.OdkryjObrazek(odkryje);
            yield break;
        }

        float odkudHlava = uhelHlavy;
        for (float cas = 0f; cas < DobaNaklonu; cas += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, cas / DobaNaklonu);
            Nakloni(NaklonKNastence * t);
            Nastav(Mathf.Lerp(odkudHlava, -10f, t), 0f);
            yield return null;
        }

        int klepnuto = 0;
        for (float cas = 0f; cas < kolikrat * DobaKlepnuti && charManager.Nastenka.Visi; cas += Time.deltaTime)
        {
            // rozmach zpatky a naraz na konci kazdeho klepnuti
            float faze = cas / DobaKlepnuti % 1f;
            float rozmach = Mathf.Sin(Mathf.PI * faze);
            Nakloni(NaklonKNastence * (1f - 0.22f * rozmach));
            Nastav(-5f - 6f * rozmach, 0f);

            int hotovo = (int)(cas / DobaKlepnuti) + 1;
            if (hotovo > klepnuto)
            {
                klepnuto = hotovo;
                Klepni(sila);
                if (Nalada == Nalada.Nastvany)
                    PustPera(1, CernychNastvany, 7f, 4f);
                else if (klepnuto % 4 == 0)
                    PustPera(1, CernychObvykle, 3f, 2f);
                charManager.Nastenka.OdkryjObrazek(Mathf.Lerp(odkryto, odkryje, (float)klepnuto / kolikrat));
            }
            yield return null;
        }
        charManager.Nastenka.OdkryjObrazek(odkryje);

        for (float cas = 0f; cas < DobaNaklonu; cas += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, cas / DobaNaklonu);
            Nakloni(NaklonKNastence * (1f - t));
            Nastav(Mathf.Lerp(-5f, 0f, t), 0f);
            yield return null;
        }
        Nakloni(0f);
        uhelHlavy = 0f;
    }

    private void Klepni(float sila)
    {
        Hlas.Zvuk(tuk, Random.Range(0.75f, 1f));
        charManager.Nastenka.Klepni(sila);
    }

    private void Nastav(float uhel, float otevreni)
    {
        if (hlava != null) hlava.localRotation = Quaternion.Euler(0f, 0f, uhel);
        if (zobak != null) zobak.localRotation = Quaternion.Euler(0f, 0f, otevreni * ZobakMax);
    }
}
