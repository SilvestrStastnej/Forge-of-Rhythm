using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class SmithingManager : MonoBehaviour
{
    public static event Action<VysledekKovani> SmithEnd;

    [SerializeField] private Texture2D CursorImag;
    public Camera cam1;
    public Camera cam2;
    public HitCircle HCprefab;
    public Slider SliderPrefab;
    public Song SongInUse;
    private VysledekKovani vysledek; // skore a presnost tohoto kovani, ne v assetu Song
    private Character Chara;
    public AudioSource AuSource;
    [SerializeField, Range(0f, 1f)] private float hlasitostHudby = 0.7f; // na plnou hlasitost byla hudba moc nahlas
    public RectTransform SpawnArea;
    private GameObject newFab;
    private SvitekVysledku svitek;

    private double StartDspTime;
    private double SongPosition;
    private bool SongInSession = false;

    private readonly List<Song.HitObjectData> queue = new List<Song.HitObjectData>();
    private int nextHitIndex = 0;

    private void Awake()
    {
        // uz pri startu, aby se obrazky nenacitaly az pri vysledku
        svitek = SvitekVysledku.Vytvor();
    }

    private void OnEnable()
    {
        Controlz.SmithStart += SmithSeqStart;
    }

    private void OnDisable()
    {
        Controlz.SmithStart -= SmithSeqStart;
    }

    private void Update()
    {
        if (!SongInSession)
            return;

        SongPosition = AudioSettings.dspTime - StartDspTime;

        while (nextHitIndex < queue.Count && SongPosition >= SpawnTime(queue[nextHitIndex]))
        {
            if (queue[nextHitIndex].type == Song.HitType.Slider)
                SpawnSlider(queue[nextHitIndex]);
            else
                SpawnHC(queue[nextHitIndex]);
            nextHitIndex++;
        }

        if (nextHitIndex >= queue.Count)
        {
            SongInSession = false;
            StartCoroutine(Cakaj());
        }
    }

    private static float SpawnTime(Song.HitObjectData h)
    {
        return h.timeInSong - h.ApproachRate;
    }

    // konec posledni noty v case songu (slider konci az po sve delce)
    private static float EndTime(Song.HitObjectData h)
    {
        return h.type == Song.HitType.Slider ? h.timeInSong + h.sliderDuration : h.timeInSong;
    }

    IEnumerator Cakaj()
    {
        float lastEnd = 0f;
        foreach (var h in queue)
            lastEnd = Mathf.Max(lastEnd, EndTime(h));

        // pockat, az se vyhodnoti i posledni nota, pak jeste vterinu
        double konecDsp = StartDspTime + lastEnd + 1.0;
        while (AudioSettings.dspTime < konecDsp)
            yield return null;
        AuSource.Stop();
        BestResult best = UlozVysledek();
        yield return svitek.Ukaz(SongInUse.songTitle, vysledek, best);
        queue.Clear();
        nextHitIndex = 0;
        cam1.gameObject.SetActive(true);
        cam2.gameObject.SetActive(false);
        SmithEnd?.Invoke(vysledek);
        Cursor.lockState = CursorLockMode.Locked;
        Destroy(newFab);
    }

    private void SmithSeqStart()
    {
        // pojistka: kovani uz bezi, nespoustet znovu
        if (SongInSession || newFab != null)
            return;

        Chara = FindAnyObjectByType<Character>();
        ItemData RanItem = Chara.RequestedItem;
        newFab = Instantiate(RanItem.model, new Vector3(2.02f, 1.88f, -4.73f), RanItem.model.transform.rotation);

        var random = UnityEngine.Random.Range(0, RanItem.songs.Count);
        SongInUse = RanItem.songs[random];
        vysledek = new VysledekKovani(SongInUse.songId, SongInUse.hitObjects.Count);

        queue.Clear();
        queue.AddRange(SongInUse.hitObjects);
        queue.Sort((a, b) => SpawnTime(a).CompareTo(SpawnTime(b)));
        nextHitIndex = 0;

        float leadIn = 0f;
        foreach (var h in queue)
            leadIn = Mathf.Max(leadIn, -SpawnTime(h));

        StartDspTime = AudioSettings.dspTime + 0.1 + leadIn;

        AuSource.clip = SongInUse.audioClip;
        AuSource.volume = hlasitostHudby;
        AuSource.PlayScheduled(StartDspTime);
        SongInSession = true;

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        cam1.gameObject.SetActive(false);
        cam2.gameObject.SetActive(true);
    }

    private void SpawnHC(Song.HitObjectData hit)
    {
        HitCircle newHC = Instantiate(HCprefab, SpawnArea);
        newHC.Init(hit.ApproachRate, StartDspTime + hit.timeInSong); // cas dobyti na DSP hodinach

        RectTransform rect = newHC.GetComponentInChildren<RectTransform>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);

        rect.pivot = new Vector2(0.5f, 0.5f);

        rect.anchoredPosition = hit.position;
    }

    private void SpawnSlider(Song.HitObjectData hit)
    {
        Slider newSlider = Instantiate(SliderPrefab, SpawnArea);

        RectTransform rect = newSlider.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = hit.position;

        // sipky otoceni pulzuji do rytmu, proto slider zna prvni dobu a delku doby
        newSlider.Init(hit.ApproachRate, StartDspTime + hit.timeInSong, hit.sliderDuration, hit.sliderPoints,
            hit.sliderRepeats, StartDspTime + SongInUse.offset, 60f / Mathf.Max(SongInUse.bpm, 1f));
    }

    public void ScoreAdd(int Score)
    {
        if (vysledek != null)
            vysledek.score += Score;
    }

    private BestResult UlozVysledek()
    {
        SaveSystem.Instance.SaveResult(vysledek.songId, vysledek.score, vysledek.Acuracy);
        return SaveSystem.Instance.GetBest(vysledek.songId);
    }
}
