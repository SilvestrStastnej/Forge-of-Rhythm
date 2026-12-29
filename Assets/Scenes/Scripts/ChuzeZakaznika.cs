using System;
using System.Collections;
using UnityEngine;

// Chuze zakaznika: obrazek se pri kazdem kroku zvedne, nakloni kolem chodidel a po dopadu se zmackne.
// Kazdy zakaznik ma vlastni hodnoty (GDD 4.1).
public class ChuzeZakaznika
{
    public int Kroky = 5;
    public int KrokyPrichodu = 0;      // prichazi delsi cestou nez odchazi; 0 = stejne jako Kroky
    public float DelkaKroku = 0.42f;   // v sekundach
    public float Vyska = 0.35f;        // zvednuti pri kroku
    public float Naklon = 3f;          // stupne, stridave na obe strany
    public float Stlaceni = 0.015f;    // zmacknuti po dopadu, podil vysky
    public float PodilPohybu = 1f;     // jaka cast kroku je pohyb, zbytek stoji; 1 = plynula chuze
    public float PrvniKrok = 0f;       // podil cesty, ktery ujde prvnim krokem; 0 = stejne jako ostatni
    public int PoskokyNaKonci = 0;     // poskoky na miste pred pultem
    public float VyskaPoskoku = 0f;
    public float Chodidla = 4f;        // vzdalenost chodidel od stredu obrazku, v jednotkach obrazku
    public Action<float> Dopad;        // pri kazdem dopadu, 0 az 1 = kolik cesty uz je za nim

    private const float DobaStlaceni = 0.18f;

    public IEnumerator Jdi(Transform postava, Vector3 start, Vector3 cil, bool prichod)
    {
        Vector3 meritko = postava.localScale;
        float cas = 0f;
        float odDopadu = 10f;
        int dopadu = 0;
        int kroku = prichod && KrokyPrichodu > 0 ? KrokyPrichodu : Kroky;
        float konec = kroku * DelkaKroku;

        while (cas < konec)
        {
            int krok = Mathf.Min((int)(cas / DelkaKroku), kroku - 1);
            float faze = Mathf.Clamp01((cas - krok * DelkaKroku) / (DelkaKroku * PodilPohybu));

            // tezky krok se rozjede a zastavi, lehka chuze jede rovnomerne
            float posun = PodilPohybu < 1f ? Mathf.SmoothStep(0f, 1f, faze) : faze;
            float prvni = PrvniKrok > 0f && prichod ? PrvniKrok : 1f / kroku;
            float cesta = krok == 0 ? posun * prvni : prvni + (1f - prvni) * (krok - 1 + posun) / (kroku - 1);

            // u tezkeho kroku noha pomalu stoupa a rychle dopadne
            float zdvih = Mathf.Sin(Mathf.PI * (PodilPohybu < 1f ? faze * faze : faze));
            float strana = krok % 2 == 0 ? 1f : -1f;

            int hotovo = faze >= 1f ? krok + 1 : krok;
            if (hotovo > dopadu)
            {
                dopadu = hotovo;
                odDopadu = 0f;
                Dopad?.Invoke((float)dopadu / kroku);
            }

            Postav(postava, meritko, prichod ? Prichod(start, cil, cesta) : Vector3.Lerp(start, cil, cesta), zdvih * Vyska, zdvih * strana * Naklon, odDopadu);

            yield return null;
            cas += Time.deltaTime;
            odDopadu += Time.deltaTime;
        }

        if (dopadu < kroku)
        {
            odDopadu = 0f;
            Dopad?.Invoke(1f);
        }

        if (prichod)
        {
            float delkaPoskoku = 0.22f;
            for (cas = 0f; cas < PoskokyNaKonci * delkaPoskoku; cas += Time.deltaTime)
            {
                float zdvih = Mathf.Sin(Mathf.PI * (cas % delkaPoskoku) / delkaPoskoku);
                Postav(postava, meritko, cil, zdvih * VyskaPoskoku, 0f, odDopadu);
                yield return null;
                odDopadu += Time.deltaTime;
            }

            // dozneni posledniho dopadu
            while (odDopadu < DobaStlaceni)
            {
                Postav(postava, meritko, cil, 0f, 0f, odDopadu);
                yield return null;
                odDopadu += Time.deltaTime;
            }
        }

        postava.localScale = meritko;
        postava.localRotation = Quaternion.identity;
        postava.position = cil;
    }

    // Prichazi obloukem po ceste z vesnice, posledni kus jde rovne k pultu.
    // Kdyz je start primo naproti pultu, jde po rovne care.
    private static Vector3 Prichod(Vector3 start, Vector3 cil, float cesta)
    {
        // Vybocuje na druhou stranu, nez odkud jde, aby obesel sloup konstrukce na ceduli (rytir je 7 jednotek siroky).
        var zatacka = new Vector3(cil.x - (start.x - cil.x) * 0.8f, cil.y, Mathf.Lerp(start.z, cil.z, 0.2f));
        return Vector3.Lerp(Vector3.Lerp(start, zatacka, cesta), Vector3.Lerp(zatacka, cil, cesta), cesta);
    }

    // Pohne postavou na miste, napr. pri mluveni: naklon kolem chodidel, vyska nad zemi (zaporna = klesne)
    // a otocka kolem svisle osy ve stupnich. Po dopadu (odDopadu = 0) se zmackne.
    public void Pohni(Transform postava, Vector3 meritko, Vector3 misto, float naklon,
        float vyska = 0f, float otocka = 0f, float odDopadu = DobaStlaceni)
    {
        Postav(postava, meritko, misto, vyska, naklon, odDopadu, otocka);
    }

    // odchod podle nalady: nastvany specha, nadseny poskakuje
    public ChuzeZakaznika PodleNalady(Nalada nalada)
    {
        if (nalada == Nalada.Nastvany) DelkaKroku *= 0.7f;
        if (nalada == Nalada.Nadseny) Vyska *= 1.4f;
        if (nalada == Nalada.Uneseny) Vyska *= 1.9f;
        return this;
    }

    // misto = kde by byl stred obrazku, kdyby jen stal
    private void Postav(Transform postava, Vector3 meritko, Vector3 misto, float vyska, float naklon,
        float odDopadu, float otocka = 0f)
    {
        float zmacknuti = Stlaceni * Mathf.Clamp01(1f - odDopadu / DobaStlaceni);
        float vyskaStredu = Chodidla * meritko.y;
        Quaternion otoceni = Quaternion.Euler(0f, otocka, naklon);

        postava.localScale = new Vector3(meritko.x * (1f + zmacknuti * 0.5f), meritko.y * (1f - zmacknuti), meritko.z);
        postava.localRotation = otoceni;
        postava.position = misto + Vector3.down * vyskaStredu + Vector3.up * vyska
            + otoceni * (Vector3.up * (vyskaStredu * (1f - zmacknuti)));
    }
}
