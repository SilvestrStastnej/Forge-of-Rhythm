using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharManager : MonoBehaviour
{
    public static event Action<bool> OnStart;
    public static event Action<bool> OnEnd;

    public static event Action OrderStart;


    private bool ReachedPosition = false;
    public bool IsInProgress = false;
    public bool OrderFinished = false;

    [SerializeField] private Transform CharacterPoint;
    [SerializeField] private Transform CharacterPoint2;
    [SerializeField] private Transform CharacterSpawn;
    [SerializeField] private List<GameObject> CharPrefabs;
    public NastenkaObjednavky Nastenka { get; private set; }

    public GameObject newFab;

    private VysledekKovani vysledek; // posledni kovani, podle nej zakaznik zaplati


    private void Awake()
    {
        Nastenka = NastenkaObjednavky.Vytvor();
        HromadkaMinci.Vytvor();
    }

    private void OnEnable()
    {
        SmithingManager.SmithEnd -= OnSmithingComplete;
        SmithingManager.SmithEnd += OnSmithingComplete;

        Controlz.AcceptPressed += OnAccept;
        Controlz.DeclinePressed += OnDecline;
    }

    private void OnDisable()
    {
        SmithingManager.SmithEnd -= OnSmithingComplete;

        Controlz.AcceptPressed -= OnAccept;
        Controlz.DeclinePressed -= OnDecline;
    }

    private void OnSmithingComplete(VysledekKovani vysledek)
    {
        this.vysledek = vysledek;
        OrderFinished = true;
    }

    private void Start()
    {
        StartCoroutine(SmoothCharStart());
    }

    IEnumerator SmoothCharStart()
    {
        newFab = Instantiate(CharPrefabs[UnityEngine.Random.Range(0, CharPrefabs.Count)]);
        newFab.transform.position = CharacterSpawn.transform.position;

        yield return newFab.GetComponent<Character>().Prijdi(CharacterSpawn.position, CharacterPoint.position);
        ReachedPosition = true;
        OnStart?.Invoke(true);
    }

    private void OnAccept()
    {
        if (!ReachedPosition) return;

        if (!IsInProgress)
            OrderStart?.Invoke();
        else if (OrderFinished)
        {
            Zaplat();
            StartCoroutine(SmoothCharEnd());
        }
    }

    // zakaznik prevzal predmet, podle presnosti kovani ma naladu a zaplati (GDD 5.5)
    private void Zaplat()
    {
        var zakaznik = newFab.GetComponent<Character>();
        zakaznik.Nalada = vysledek.Nalada;

        ItemData predmet = zakaznik.RequestedItem;
        if (predmet.cena <= 0)
            Debug.LogWarning($"Predmet {predmet.name} nema nastavenou cenu, zakaznik nic nezaplati.");

        SaveSystem.Instance.PridejZlataky(vysledek.Platba(predmet.cena));
    }

    private void OnDecline()
    {
        if (!ReachedPosition) return;

        if (!IsInProgress)
            StartCoroutine(SmoothCharEnd());
    }

    IEnumerator SmoothCharEnd()
    {
        ReachedPosition = false;
        IsInProgress = false;
        OrderFinished = false;

        OnEnd?.Invoke(false);
        newFab.transform.position = CharacterPoint.transform.position;

        var zakaznik = newFab.GetComponent<Character>();
        yield return new WaitForSeconds(2f);
        while (zakaznik.Mluvi) yield return null;
        yield return zakaznik.Odejdi(CharacterPoint.position, CharacterPoint2.position);
        Destroy(newFab);
        StartCoroutine(SmoothCharStart());
    }
}