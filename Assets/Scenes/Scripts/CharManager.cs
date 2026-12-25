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


    private void Awake()
    {
        Nastenka = NastenkaObjednavky.Vytvor();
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

    // vysledek se pouzije pro platbu (GDD 5.5), zatim jen konec objednavky
    private void OnSmithingComplete(VysledekKovani vysledek)
    {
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

        Vector3 startPosition = newFab.transform.position;
        Vector3 endPosition = CharacterPoint.position;

        float elapsed = 0f;

        while (elapsed < 0.7f)
        {
            float t = elapsed / 0.7f;

            elapsed += Time.deltaTime;

            newFab.transform.position = Vector3.Lerp(startPosition, endPosition, t);

            yield return null;
        }
        newFab.transform.position = endPosition;
        ReachedPosition = true;
        OnStart?.Invoke(true);
    }

    private void OnAccept()
    {
        if (!ReachedPosition) return;

        if (!IsInProgress)
            OrderStart?.Invoke();
        else if (OrderFinished)
            StartCoroutine(SmoothCharEnd());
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

        Vector3 startPosition = newFab.transform.position;
        Vector3 endPosition = CharacterPoint2.position;

        float elapsed = 0f;

        yield return new WaitForSeconds(2f);
        while (elapsed < 0.7f)
        {
            float t = elapsed / 0.7f;

            elapsed += Time.deltaTime;

            newFab.transform.position = Vector3.Lerp(startPosition, endPosition, t);

            yield return null;
        }
        newFab.transform.position = endPosition;
        Destroy(newFab);
        StartCoroutine(SmoothCharStart());
    }
}