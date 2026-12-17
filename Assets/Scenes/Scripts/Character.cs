using System;
using System.Collections;
using System.Net.NetworkInformation;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.U2D;

public abstract class Character : MonoBehaviour
{
    [SerializeField] public CharacterData CharData;
    public TextMeshProUGUI text;
    public TextMeshProUGUI text1;
    protected TextManager TextMan;
    protected CharManager charManager;
    public ItemData RequestedItem { get; private set; }

    void Awake()
    {
        TextMan = FindAnyObjectByType<TextManager>();
        charManager = FindAnyObjectByType<CharManager>();
    }

    private void Start()
    {
        RollItem();
    }

    private void RollItem()
    {
        RequestedItem = CharData.items[UnityEngine.Random.Range(0, CharData.items.Count)];
    }

    protected IEnumerator SpeakAndLeap()
    {
        charManager.Obsah.text = TextMan.GetRandomByeQuote(CharData.characterTypeName);
        yield return new WaitForSeconds(2f);
        charManager.Obsah.text = "";
        charManager.Moznosti.text = "";
    }

    private void MeziCas()
    {
        charManager.Obsah.text = "Čekám na dokončení mé objednávky.\n1.\tPředat předmět a dokončit objednávku.";
        charManager.Moznosti.text = "";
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

    protected virtual void Speak(bool Start)
    {
        if (Start)
        {
            charManager.Obsah.text = TextMan.GetRandomHelloQuote(CharData.characterTypeName);
            charManager.Moznosti.text += "\n1.\tprijmout\n2.\todmitnout";
        }
        else
            StartCoroutine(SpeakAndLeap());
    }
}
