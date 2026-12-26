using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

public abstract class Character : MonoBehaviour
{
    [SerializeField] public CharacterData CharData;
    protected TextManager TextMan;
    protected CharManager charManager;
    public ItemData RequestedItem { get; private set; }

    protected virtual void Awake()
    {
        TextMan = FindAnyObjectByType<TextManager>();
        charManager = FindAnyObjectByType<CharManager>();
    }

    protected bool Odchazi { get; private set; }

    // jak zakaznik chodi, kazdy ma vlastni hodnoty
    protected abstract ChuzeZakaznika VytvorChuzi();

    protected HlasPostavy Hlas { get; private set; }

    private Coroutine rec;
    private bool cekaNaNastenku;
    private ChuzeZakaznika postoj;  // jen dokud mluvi, kvuli naklaneni kolem chodidel
    private Vector3 mistoReci;
    private Vector3 meritkoReci;

    // zakaznik odejde a nastenka zmizi az domluvi, rec tak muze byt libovolne dlouha
    public bool Mluvi => postoj != null;

    // co dela, kdyz mluvi: pozdrav s objednavkou, nebo rozlouceni. Pri tom odkryva text a obrazek na nastence,
    // co neodkryje, se ukaze, az domluvi.
    protected virtual IEnumerator Mluv(bool pozdrav)
    {
        yield break;
    }

    // vrati pohyblive casti obrazku do klidu
    protected virtual void DomluvVse() { }

    private void ZacniMluvit(bool pozdrav)
    {
        PrestanMluvit();
        postoj = VytvorChuzi();
        mistoReci = transform.position;
        meritkoReci = transform.localScale;
        charManager.Nastenka.OdkryjText(0f);
        charManager.Nastenka.OdkryjObrazek(0f);
        rec = StartCoroutine(MluvAPrestan(pozdrav));
    }

    private IEnumerator MluvAPrestan(bool pozdrav)
    {
        // S pozdravem pocka, az hrac prijde k pultu a nastenka dopadne, jinak by klepal do vzduchu.
        cekaNaNastenku = pozdrav;
        while (cekaNaNastenku && !charManager.Nastenka.Visi) yield return null;
        cekaNaNastenku = false;

        // vnorene casti reci (yield return dalsi IEnumerator) bezi tady, aby je StopCoroutine zastavil vsechny
        var casti = new Stack<IEnumerator>();
        casti.Push(Mluv(pozdrav));
        while (casti.Count > 0)
        {
            IEnumerator cast = casti.Peek();
            if (!cast.MoveNext())
                casti.Pop();
            else if (cast.Current is IEnumerator vnorena)
                casti.Push(vnorena);
            else
                yield return cast.Current;
        }

        rec = null;
        PrestanMluvit();
    }

    private void PrestanMluvit()
    {
        if (postoj == null) return;

        if (rec != null) StopCoroutine(rec);
        rec = null;
        cekaNaNastenku = false;
        Nakloni(0f);
        postoj = null;
        if (Hlas != null) Hlas.Ticho();
        DomluvVse();
        charManager.Nastenka.OdkryjText(1f);
        charManager.Nastenka.OdkryjObrazek(1f);
    }

    // stupne, kladne = doleva na obrazku
    protected void Nakloni(float uhel)
    {
        postoj.Nakloni(transform, meritkoReci, mistoReci, uhel);
    }

    protected void PridejHlas()
    {
        Hlas = new HlasPostavy(gameObject);
    }

    // Pohybliva cast kolaze. Obrazek ma stred otaceni nastaveny v kloubu (pivot), misto je v jednotkach od stredu tela.
    // SortingGroup drzi casti pohromade, aby se neprekryvaly s okolim; telo je vzadu.
    protected Transform PridejCast(string nazev, Transform rodic, Vector3 misto, int poradi)
    {
        var obrazek = Resources.Load<Sprite>("Zakaznici/" + nazev);
        if (obrazek == null)
        {
            Debug.LogWarning($"Obrazek Zakaznici/{nazev} chybi v Resources.");
            return null;
        }

        var telo = GetComponent<SpriteRenderer>();
        if (GetComponent<SortingGroup>() == null)
        {
            gameObject.AddComponent<SortingGroup>();
            telo.sortingOrder = -10;
        }

        var objekt = new GameObject(nazev);
        objekt.transform.SetParent(rodic, false);
        objekt.transform.localPosition = misto;

        var kresba = objekt.AddComponent<SpriteRenderer>();
        kresba.sprite = obrazek;
        kresba.sharedMaterial = telo.sharedMaterial;
        kresba.sortingOrder = telo.sortingOrder + poradi;
        return objekt.transform;
    }

    public IEnumerator Prijdi(Vector3 odkud, Vector3 kam)
    {
        Odchazi = false;
        return VytvorChuzi().Jdi(transform, odkud, kam, true);
    }

    public IEnumerator Odejdi(Vector3 odkud, Vector3 kam)
    {
        Odchazi = true;
        PrestanMluvit();
        return VytvorChuzi().Jdi(transform, odkud, kam, false);
    }

    private void Start()
    {
        RollItem();
    }

    private void RollItem()
    {
        RequestedItem = CharData.items[UnityEngine.Random.Range(0, CharData.items.Count)];
    }

    private IEnumerator SpeakAndLeap()
    {
        charManager.Nastenka.UkazRozlouceni(TextMan.GetRandomByeQuote(CharData.characterTypeName));
        yield return new WaitForSeconds(2f);
        while (Mluvi) yield return null;
        charManager.Nastenka.Skryj();
    }

    private void MeziCas()
    {
        if (cekaNaNastenku) PrestanMluvit(); // objednavka uz je prijata, pozdrav je zbytecny
        charManager.Nastenka.UkazCekani();
    }

    private void OnEnable()
    {
        CharManager.OnStart += Speak;
        CharManager.OnEnd += Speak;
        OrderManager.OnOrderStart += MeziCas;
    }

    private void OnDisable()
    {
        CharManager.OnStart -= Speak;
        CharManager.OnEnd -= Speak;
        OrderManager.OnOrderStart -= MeziCas;
    }

    private void Speak(bool Start)
    {
        if (Start)
            charManager.Nastenka.UkazObjednavku(RequestedItem.name, TextMan.GetDemands(CharData.characterTypeName));
        else
            StartCoroutine(SpeakAndLeap());

        ZacniMluvit(Start);
    }
}

// Hlas zakaznika. Podle hlasitosti nahravky pocita, jak moc ma byt otevrena pusa nebo zobak,
// takze pohyb sedi na zvuk, i kdyz se nahravka v Resources/Zakaznici vymeni za jinou.
public class HlasPostavy
{
    private const int DilkuZaSekundu = 60;
    private const float Hlasitost = 0.6f;

    private static readonly Dictionary<string, float[]> prubehy = new Dictionary<string, float[]>();

    private readonly AudioSource zdroj;
    private float[] prubeh;
    private float[] soucty; // kolik z reci uz zaznelo na konci kazdeho dilku, 0 az 1

    public HlasPostavy(GameObject postava)
    {
        zdroj = postava.AddComponent<AudioSource>();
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
