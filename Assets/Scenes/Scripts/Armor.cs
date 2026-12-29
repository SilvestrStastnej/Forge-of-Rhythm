using System.Collections;
using UnityEngine;

// Rytir nemluvi: na nastence ma jen obrazek mece a v Text.json prazdne pozadavky.
// Na hotovy mec reaguje jen pohybem: nastvany prasti mecem do pultu, spokojeny kyvne,
// nadseny se ukloni a uneseny pred kovarem poklekne.
public class Armor : Character
{
    private const float DobaNaprahu = 0.55f;
    private const float DobaUderu = 0.13f;
    private const float DobaNarovnani = 0.7f;

    private const float NejmensiKryti = 0.75f;      // kam az brneni zprusvitni v animaci Fade
    private const float HlasitostPrizraku = 0.5f;
    private const float BlizkoPrizraku = 10f;       // vzdalenost od kamery, kde je slyset naplno
    private const float DalekoPrizraku = 26f;       // a kde uz vubec

    private SpriteRenderer brneni;

    private AudioSource zdrojZvuku;
    private AudioSource prizrak;
    private AudioClip dupnuti;
    private AudioClip ranaMece;

    protected override void Awake()
    {
        base.Awake();
        dupnuti = Resources.Load<AudioClip>("Zakaznici/Dupnuti");
        zdrojZvuku = gameObject.AddComponent<AudioSource>();
        zdrojZvuku.playOnAwake = false;
        zdrojZvuku.spatialBlend = 0f;
        ranaMece = Resources.Load<AudioClip>("Zakaznici/MecRana");

        Transform cast = transform.Find("ArmorTop");
        if (cast != null) brneni = cast.GetComponent<SpriteRenderer>();

        prizrak = gameObject.AddComponent<AudioSource>();
        prizrak.clip = Resources.Load<AudioClip>("Zakaznici/Prizrak");
        prizrak.playOnAwake = false;
        prizrak.loop = true;
        prizrak.spatialBlend = 0f;
        prizrak.volume = 0f;
        if (prizrak.clip != null) prizrak.Play();
    }

    // Prizracny zvuk sili, kdyz brneni prusvitni a je videt kostra, a slabne, kdyz se vraci.
    // Az po animaci, proto LateUpdate. Pri kovani je hlavni kamera vypnuta a zvuk mlci, at nerusi skladbu.
    private void LateUpdate()
    {
        Camera kamera = Camera.main;
        if (kamera == null || brneni == null)
        {
            prizrak.volume = 0f;
            return;
        }

        float pruhlednost = Mathf.InverseLerp(1f, NejmensiKryti, brneni.color.a);
        float blizkost = Mathf.InverseLerp(DalekoPrizraku, BlizkoPrizraku,
            Vector3.Distance(kamera.transform.position, transform.position));
        prizrak.volume = HlasitostPrizraku * blizkost * pruhlednost;
    }

    // Mlci. Naprahne se a prirazi mec na papir, az se nastenka i kamera otresou.
    protected override IEnumerator Mluv(bool pozdrav)
    {
        if (!pozdrav)
        {
            yield return Reaguj();
            yield break;
        }

        for (float cas = 0f; cas < DobaNaprahu; cas += Time.deltaTime)
        {
            Nakloni(-5f * Mathf.SmoothStep(0f, 1f, cas / DobaNaprahu));
            yield return null;
        }

        for (float cas = 0f; cas < DobaUderu; cas += Time.deltaTime)
        {
            Nakloni(Mathf.Lerp(-5f, 8f, cas / DobaUderu));
            charManager.Nastenka.PrirazObrazek(cas / DobaUderu);
            yield return null;
        }

        charManager.Nastenka.PrirazObrazek(1f);
        charManager.Nastenka.Klepni(3f);
        OtresKamery.Zatres(0.2f);
        if (ranaMece != null) zdrojZvuku.PlayOneShot(ranaMece, 0.9f);

        for (float cas = 0f; cas < DobaNarovnani; cas += Time.deltaTime)
        {
            // chvili zustane oprety, pak se pomalu narovna
            Nakloni(8f * (1f - Mathf.SmoothStep(0f, 1f, (cas / DobaNarovnani - 0.35f) / 0.65f)));
            yield return null;
        }
    }

    private IEnumerator Reaguj()
    {
        switch (Nalada)
        {
            case Nalada.Nastvany:
                yield return Prejdi(0f, -9f, 0f, 0f, 0.6f);
                yield return Prejdi(-9f, 11f, 0f, 0f, 0.12f);
                OtresKamery.Zatres(0.35f);
                if (ranaMece != null) zdrojZvuku.PlayOneShot(ranaMece, 1f);
                yield return new WaitForSeconds(0.5f);
                yield return Prejdi(11f, 0f, 0f, 0f, 0.6f);
                break;
            case Nalada.Spokojeny:
                yield return Prejdi(0f, 4f, 0f, -0.15f, 0.4f);
                yield return Prejdi(4f, 0f, -0.15f, 0f, 0.5f);
                break;
            case Nalada.Nadseny:
                yield return Prejdi(0f, 7f, 0f, -0.7f, 0.7f);
                yield return new WaitForSeconds(0.5f);
                yield return Prejdi(7f, 0f, -0.7f, 0f, 0.8f);
                break;
            case Nalada.Uneseny:
                yield return Prejdi(0f, 3f, 0f, -2.8f, 0.9f);
                OtresKamery.Zatres(0.12f);
                if (dupnuti != null) zdrojZvuku.PlayOneShot(dupnuti, 0.9f);
                yield return new WaitForSeconds(1.3f);
                yield return Prejdi(3f, 0f, -2.8f, 0f, 1.1f);
                break;
        }
    }

    // plynule zmeni naklon a vysku
    private IEnumerator Prejdi(float uhelOd, float uhelDo, float vyskaOd, float vyskaDo, float doba)
    {
        for (float cas = 0f; cas < doba; cas += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, cas / doba);
            Nakloni(Mathf.Lerp(uhelOd, uhelDo, t), Mathf.Lerp(vyskaOd, vyskaDo, t));
            yield return null;
        }
        Nakloni(uhelDo, vyskaDo);
    }

    // Tezke kroky: pomalu zvedne nohu, dopadne a chvili stoji.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 4,
        KrokyPrichodu = 6,
        PrvniKrok = 0.3f, // dopadne az pred liskami, at nestoji napul v kerich
        DelkaKroku = 0.95f,
        PodilPohybu = 0.6f,
        Vyska = 0.4f,
        Naklon = 2.5f,
        Stlaceni = 0.035f,
        Chodidla = 4.15f,
        Dopad = Dupni
    };

    // Cim bliz k pultu, tim silnejsi rana. Pri odchodu naopak slabne.
    private void Dupni(float cesta)
    {
        float blizkost = Odchazi ? 1f - cesta : cesta;
        OtresKamery.Zatres(Mathf.Lerp(0.04f, 0.15f, blizkost));
        if (dupnuti != null)
            zdrojZvuku.PlayOneShot(dupnuti, Mathf.Lerp(0.35f, 0.9f, blizkost));
    }
}
