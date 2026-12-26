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

    protected HlasZakaznika Hlas { get; private set; }

    private const float DobaPaduDesky = 0.6f; // zacne mluvit, az nastenka dopadne

    private Coroutine rec;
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
        if (pozdrav) yield return new WaitForSeconds(DobaPaduDesky);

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
        Hlas = gameObject.AddComponent<HlasZakaznika>();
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
