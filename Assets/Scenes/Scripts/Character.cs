using System;
using System.Collections;
using System.Net.NetworkInformation;
using Unity.VisualScripting;
using UnityEngine;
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

    public IEnumerator Prijdi(Vector3 odkud, Vector3 kam)
    {
        Odchazi = false;
        return VytvorChuzi().Jdi(transform, odkud, kam, true);
    }

    public IEnumerator Odejdi(Vector3 odkud, Vector3 kam)
    {
        Odchazi = true;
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
    }
}
