using System.Collections.Generic;
using UnityEngine;

// Hlas zakaznika. Podle hlasitosti nahravky pocita, jak moc ma byt otevrena pusa nebo zobak,
// takze pohyb sedi na zvuk, i kdyz se nahravka v Resources/Zakaznici vymeni za jinou.
public class HlasZakaznika : MonoBehaviour
{
    private const int DilkuZaSekundu = 60;
    private const float Hlasitost = 0.6f;

    private static readonly Dictionary<string, float[]> prubehy = new Dictionary<string, float[]>();

    private AudioSource zdroj;
    private float[] prubeh;
    private float[] soucty; // kolik z reci uz zaznelo na konci kazdeho dilku, 0 az 1

    private void Awake()
    {
        zdroj = gameObject.AddComponent<AudioSource>();
        zdroj.playOnAwake = false;
        zdroj.spatialBlend = 0f;
        zdroj.volume = Hlasitost;
    }

    // 0 = zavrena, 1 = uplne otevrena
    public float Otevreni
    {
        get
        {
            if (prubeh == null || !zdroj.isPlaying) return 0f;
            int dilek = (int)(zdroj.time * DilkuZaSekundu);
            return dilek < prubeh.Length ? prubeh[dilek] : 0f;
        }
    }

    // Jaka cast reci zaznela do daneho casu, 0 az 1. V pauzach stoji, takze se podle ni da psat text.
    public float Zaznelo(float cas)
    {
        if (soucty == null) return 1f;
        int dilek = Mathf.Min((int)(cas * DilkuZaSekundu), soucty.Length - 1);
        return soucty[dilek];
    }

    // prehraje nahravku a vrati jeji delku v sekundach
    public float Rekni(string nahravka)
    {
        var zvuk = Resources.Load<AudioClip>("Zakaznici/" + nahravka);
        if (zvuk == null || zvuk.samples == 0)
        {
            // prazdny zvuk = Unity soubor nenacetlo, nejspis se nestahl z Git LFS
            Debug.LogWarning($"Zvuk Zakaznici/{nahravka} chybi nebo je prazdny (git lfs pull?).");
            prubeh = null;
            soucty = null;
            return 0f;
        }

        if (!prubehy.TryGetValue(nahravka, out prubeh))
        {
            prubeh = SpocitejPrubeh(zvuk);
            prubehy[nahravka] = prubeh;
        }

        soucty = new float[prubeh.Length];
        float celkem = 0f;
        for (int d = 0; d < prubeh.Length; d++)
        {
            celkem += prubeh[d];
            soucty[d] = celkem;
        }
        for (int d = 0; d < soucty.Length; d++)
            soucty[d] = celkem > 0f ? soucty[d] / celkem : 1f;

        zdroj.clip = zvuk;
        zdroj.Play();
        return zvuk.length;
    }

    // kratky zvuk navic, nezavisly na reci
    public void Zvuk(AudioClip zvuk, float hlasitost)
    {
        if (zvuk != null)
            zdroj.PlayOneShot(zvuk, hlasitost);
    }

    public void Ticho()
    {
        zdroj.Stop();
        prubeh = null;
        soucty = null;
    }

    private static float[] SpocitejPrubeh(AudioClip zvuk)
    {
        var vzorky = new float[zvuk.samples * zvuk.channels];
        zvuk.GetData(vzorky, 0);

        int naDilek = zvuk.frequency * zvuk.channels / DilkuZaSekundu;
        var vysledek = new float[vzorky.Length / naDilek + 1];
        float nejvic = 0.0001f;

        for (int d = 0; d < vysledek.Length; d++)
        {
            float soucet = 0f;
            int konec = Mathf.Min((d + 1) * naDilek, vzorky.Length);
            for (int i = d * naDilek; i < konec; i++)
                soucet += vzorky[i] * vzorky[i];

            vysledek[d] = Mathf.Sqrt(soucet / naDilek);
            nejvic = Mathf.Max(nejvic, vysledek[d]);
        }

        // tiche sumy pusu neotevrou
        for (int d = 0; d < vysledek.Length; d++)
            vysledek[d] = Mathf.Clamp01((vysledek[d] / nejvic - 0.12f) / 0.7f);

        return vysledek;
    }
}
