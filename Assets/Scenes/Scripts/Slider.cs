using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Slider jako v osu! (GDD 5.3): zacina hlavou jako hit circle, pak hrac drzi klik
// a sleduje kulicku po draze az do konce. Body jako hit circle (100 / 50 / 25 / 0).
// Hodnoti se podil casu, kdy hrac drzel kulicku (od doby do konce slideru).
// Pozdni stisk a predcasne pusteni ubiraji ten cas samy, brzky stisk se odecte
// (stisk hlavy kdykoli behem priblizovani se pocita).
// Podil 90 %+ = 100, 60 %+ = 50, nad 0 = 25, nic = 0.
public class Slider : MonoBehaviour
{
    private const float FollowNasobek = 2.4f; // pri drzeni staci byt do 2.4x polomeru (jako follow circle v osu!)

    [SerializeField] private GameObject ApproachCircle;
    [SerializeField] private RectTransform Cube;        // hlava, behem slideru je to kulicka
    [SerializeField] private RectTransform bodyParent;  // sem se skladaji segmenty drahy
    [SerializeField] private RectTransform segmentPrefab;
    [SerializeField] private Sprite podbodSprite;          // textura podbodu (SliderPodbod), kresli se na kazdy bod drahy
    [SerializeField] private float velikostPodbodu = 1f;   // velikost podbodu jako nasobek sirky drahy (1 = zakryje spoje)
    [SerializeField] private GameObject Brzo;
    [SerializeField] private GameObject Mid;
    [SerializeField] private GameObject Primo;
    [SerializeField] private GameObject Pozde;
    [SerializeField] private GameObject Button;

    private SmithingManager smithingMan;
    private RectTransform rootRect;
    private Camera canvasCam;

    private float approachRate = 1f;
    private double hitDspTime;  // zacatek slideru na DSP hodinach
    private double endDspTime;  // konec slideru na DSP hodinach
    private float duration;

    // draha v lokalnich souradnicich slideru, prvni bod je hlava (0,0)
    private readonly List<Vector2> draha = new List<Vector2>();
    private readonly List<float> delkyDoBodu = new List<float>();
    private float celkovaDelka;

    private bool hlavaVyresena = false; // doba uz prisla, priblizovaci kruh je pryc
    private bool drziPredDobou = false;   // hrac stiskl hlavu pred dobou a porad drzi
    private bool drzi = false; // hrac prave sleduje kulicku
    private double drzenoCas = 0;   // kolik sekund mezi dobou a koncem hrac drzel kulicku
    private double brzkyStisk = 0;  // o kolik drive nez doba hrac stiskl hlavu
    private double minulyCas;       // dspTime minuleho snimku
    private double ztraceno = 0;    // jen pro ladeni: drzel tlacitko, ale byl mimo kulicku
    private bool judged = false;
    private Quaternion angle = Quaternion.identity;

    private void Awake()
    {
        smithingMan = FindAnyObjectByType<SmithingManager>();
        rootRect = GetComponent<RectTransform>();
    }

    public void Init(float rate, double hitDsp, float sliderDuration, List<Vector2> body)
    {
        approachRate = Mathf.Max(rate, 0.01f);
        hitDspTime = hitDsp;
        duration = Mathf.Max(sliderDuration, 0.1f);
        endDspTime = hitDspTime + duration;
        angle = Quaternion.Euler(0, 0, 90f);

        Canvas canvas = GetComponentInParent<Canvas>();
        canvasCam = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            canvasCam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;

        // draha: hlava + body ze songu (posun od hlavy)
        draha.Clear();
        draha.Add(Vector2.zero);
        if (body != null)
            draha.AddRange(body);

        delkyDoBodu.Clear();
        celkovaDelka = 0f;
        delkyDoBodu.Add(0f);
        for (int i = 1; i < draha.Count; i++)
        {
            celkovaDelka += Vector2.Distance(draha[i - 1], draha[i]);
            delkyDoBodu.Add(celkovaDelka);
        }

        minulyCas = AudioSettings.dspTime;

        StavDrahy();
        Cube.anchoredPosition = Vector2.zero;
        Cube.SetAsLastSibling(); // kulicka nad drahou
    }

    private void StavDrahy()
    {
        for (int i = 1; i < draha.Count; i++)
        {
            Vector2 a = draha[i - 1];
            Vector2 b = draha[i];
            Vector2 smer = b - a;
            if (smer.sqrMagnitude < 0.01f)
                continue;

            RectTransform seg = Instantiate(segmentPrefab, bodyParent);
            seg.anchorMin = new Vector2(0.5f, 0.5f);
            seg.anchorMax = new Vector2(0.5f, 0.5f);
            seg.pivot = new Vector2(0.5f, 0.5f);
            seg.anchoredPosition = (a + b) * 0.5f;
            // s podbody konci segment presne v bodech (spoje zakryje podbod), bez nich presah pres spoj
            float presah = podbodSprite != null ? 0f : seg.sizeDelta.y;
            seg.sizeDelta = new Vector2(smer.magnitude + presah, seg.sizeDelta.y);
            seg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(smer.y, smer.x) * Mathf.Rad2Deg);
        }

        // podbody: maly hit point na kazdem bodu drahy, nad segmenty (hlava je jeste nad nimi)
        if (podbodSprite == null || draha.Count < 2)
            return;

        float velikost = segmentPrefab.sizeDelta.y * velikostPodbodu;
        for (int i = 0; i < draha.Count; i++)
        {
            GameObject podbod = new GameObject("Podbod", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rt = podbod.GetComponent<RectTransform>();
            rt.SetParent(bodyParent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = draha[i];
            rt.sizeDelta = new Vector2(velikost, velikost);

            UnityEngine.UI.Image obr = podbod.GetComponent<UnityEngine.UI.Image>();
            obr.sprite = podbodSprite;
            obr.raycastTarget = false;
        }
    }

    private Vector2 PoziceNaDraze(float podil)
    {
        if (draha.Count < 2 || celkovaDelka <= 0f)
            return draha[0];

        float cil = Mathf.Clamp01(podil) * celkovaDelka;
        for (int i = 1; i < draha.Count; i++)
        {
            if (cil <= delkyDoBodu[i])
            {
                float usek = delkyDoBodu[i] - delkyDoBodu[i - 1];
                float t = usek > 0f ? (cil - delkyDoBodu[i - 1]) / usek : 0f;
                return Vector2.Lerp(draha[i - 1], draha[i], t);
            }
        }
        return draha[draha.Count - 1];
    }

    void Update()
    {
        if (judged) return;

        double ted = AudioSettings.dspTime;
        double doDobyti = hitDspTime - ted;

        // priblizovaci kruh jako u HitCircle, zavre se presne na dobu
        if (!hlavaVyresena)
        {
            float t = Mathf.Clamp01(1f - (float)(doDobyti / approachRate));
            ApproachCircle.transform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, t);
            ApproachCircle.transform.rotation = Quaternion.Slerp(Quaternion.identity, angle, t);
        }

        // kulicka jede po draze od doby do konce
        float podil = (float)((ted - hitDspTime) / duration);
        Cube.anchoredPosition = PoziceNaDraze(Mathf.Clamp01(podil));
        Button.transform.rotation = Quaternion.identity;

        Mouse mys = Mouse.current;
        bool stisk = mys != null && mys.leftButton.wasPressedThisFrame;
        bool drzeno = mys != null && mys.leftButton.isPressed;
        float vzdalenost = VzdalenostMysi(mys);
        float polomer = PolomerKulicky();

        if (ted < hitDspTime)
        {
            // pred dobou: stisk na hlave se pocita, ale jak brzo byl, se odecte
            if (stisk && vzdalenost <= polomer)
            {
                drziPredDobou = true;
                brzkyStisk = doDobyti;
            }
            else if (!drzeno)
            {
                drziPredDobou = false; // pustil pred dobou, brzky stisk se nepocita
                brzkyStisk = 0;
            }
        }
        else
        {
            if (!hlavaVyresena)
            {
                hlavaVyresena = true;
                ApproachCircle.SetActive(false);
                drzi = drziPredDobou && drzeno;
            }

            // sledovani jako v osu!: drzet tlacitko a byt na kulicce,
            // chytit = do 1x polomeru, udrzet = do 2x polomeru. Novy stisk netreba.
            if (!drzeno)
                drzi = false;
            else if (drzi)
                drzi = vzdalenost <= polomer * FollowNasobek;
            else
                drzi = vzdalenost <= polomer;
        }

        // pricist cas drzeni, jen mezi dobou a koncem slideru
        double od = System.Math.Max(minulyCas, hitDspTime);
        double doCasu = System.Math.Min(ted, endDspTime);
        if (doCasu > od)
        {
            if (drzi)
                drzenoCas += doCasu - od;
            else if (drzeno)
                ztraceno += doCasu - od; // drzi tlacitko, ale je mimo kulicku
        }
        minulyCas = ted;

        if (ted >= endDspTime)
            Vyhodnot();
    }

    // polomer pro chytani v souradnicich slideru: vetsi z tlacitka (Middle je zmenseny)
    // a pul sirky drahy, aby se dalo chytit vsude, kde je draha videt
    private float PolomerKulicky()
    {
        RectTransform b = Button.GetComponent<RectTransform>();
        float meritko = rootRect.lossyScale.x != 0f ? b.lossyScale.x / rootRect.lossyScale.x : 1f;
        float tlacitko = b.rect.width * 0.5f * meritko;
        float draha = segmentPrefab.sizeDelta.y * 0.5f * bodyParent.localScale.y;
        return Mathf.Max(tlacitko, draha);
    }

    private float VzdalenostMysi(Mouse mys)
    {
        if (mys == null)
            return float.MaxValue;

        Vector2 mysPos = mys.position.ReadValue();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, mysPos, canvasCam, out Vector2 lokal))
            return float.MaxValue;

        return Vector2.Distance(lokal, Cube.anchoredPosition);
    }

    private void Vyhodnot()
    {
        double podil = System.Math.Max(0.0, (drzenoCas - brzkyStisk) / duration);

        // ladici vypis: proc slider dostal svuj vysledek
        Debug.Log($"Slider: drzeno {drzenoCas:F2} s z {duration:F2} s, brzky stisk {brzkyStisk:F2} s, " +
                  $"podil {podil * 100.0:F0} %, polomer kulicky {PolomerKulicky():F0}, mimo kulicku pri drzenem tlacitku {ztraceno:F2} s");

        // zaokrouhleni na stupne jako u hit circle (GDD 5.3)
        if (podil >= 0.90)
        {
            Judge(Primo);
            smithingMan.ScoreAdd(100);
        }
        else if (podil >= 0.60)
        {
            Judge(Mid);
            smithingMan.ScoreAdd(50);
        }
        else if (podil > 0.0)
        {
            Judge(Brzo);
            smithingMan.ScoreAdd(25);
        }
        else
        {
            Judge(Pozde);
        }
    }

    private void Judge(GameObject result)
    {
        judged = true;

        result.GetComponent<RectTransform>().position = Cube.position;
        result.SetActive(true);

        ApproachCircle.SetActive(false);
        Cube.gameObject.SetActive(false);
        bodyParent.gameObject.SetActive(false);

        Destroy(gameObject, 0.4f);
    }
}
