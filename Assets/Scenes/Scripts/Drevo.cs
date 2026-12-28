using System.Collections;
using UnityEngine;

// Datel: mluvi ptaci reci a klepe zobakem do nastenky s objednavkou.
// Nastvany do ni busi, az se cela kyve, nadseny poskoci, uneseny se toci, zpiva a bubnuje.
public class Drevo : Character
{
    // klouby na obrazku Drevo.png, v jednotkach od stredu obrazku
    private static readonly Vector3 Krk = new Vector3(-0.0333f, 1.9567f, 0f);
    private static readonly Vector3 KloubZobaku = new Vector3(-0.4667f, -0.0733f, 0f); // od krku

    private const float ZobakMax = 15f;     // stupne
    private const float NaklonKNastence = 12f;
    private const float DobaNaklonu = 0.16f;
    private const float DobaKlepnuti = 0.075f;

    private Transform hlava;
    private Transform zobak;
    private AudioClip tuk;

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
    }

    // Obycejna klidna chuze.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 5,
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
                yield return Skakej(2, 0.6f, 0.32f);
                yield return Svitor("DrevoSbohem", true, 1.1f);
                yield return Klepej(4, 1f, 1f);
                break;
            case Nalada.Uneseny:
                yield return Skakej(3, 0.8f, 0.45f, true);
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
