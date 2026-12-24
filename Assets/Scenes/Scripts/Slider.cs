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
    [SerializeField] private GameObject Brzo;
    [SerializeField] private GameObject Mid;
    [SerializeField] private GameObject Primo;
    [SerializeField] private GameObject Pozde;
    [SerializeField] private GameObject Button;

    [Header("Vzhled drahy")]
    [SerializeField] private float sirkaDrahy = 20f;      // ctvrtina puvodnich 80
    [SerializeField] private float velikostBodu = 30f;    // ctverecky na bodech drahy
    [SerializeField] private Sprite spriteBodu;           // prazdne = bily ctverec, textura pozdeji
    [SerializeField] private float polomerChytani = 40f;  // chytit kulicku, nezavisle na sirce drahy

    private RectTransform kruhChytani; // viditelny polomer chytani kolem kulicky (textura ApproachCircle)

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

        // priblizovaci kruh nesmi chytat kliky: je az 3x vetsi a prekryval by okolni
        // noty (u HitCircle je Raycast Target v prefabu taky vypnuty)
        var kruhImg = ApproachCircle.GetComponent<UnityEngine.UI.Image>();
        if (kruhImg != null)
            kruhImg.raycastTarget = false;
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
        VytvorKruhChytani();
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
            seg.sizeDelta = new Vector2(smer.magnitude + sirkaDrahy, sirkaDrahy); // presah = spoje bez der
            seg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(smer.y, smer.x) * Mathf.Rad2Deg);
        }

        // ctverecky na kazdem bodu drahy (bez hlavy, ta ma vlastni kruh)
        for (int i = 1; i < draha.Count; i++)
        {
            var bod = new GameObject($"Bod {i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform r = bod.GetComponent<RectTransform>();
            r.SetParent(bodyParent, false);
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = draha[i];
            r.sizeDelta = new Vector2(velikostBodu, velikostBodu);

            var img = bod.GetComponent<UnityEngine.UI.Image>();
            img.sprite = spriteBodu;   // null = bily ctverec
            img.color = Color.white;
            img.raycastTarget = false;
        }
    }

    // kruh kolem kulicky: ukazuje, kde se kulicka chyti (1x) a kde se udrzi (2.4x pri drzeni)
    private void VytvorKruhChytani()
    {
        var go = new GameObject("KruhChytani", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        kruhChytani = go.GetComponent<RectTransform>();
        kruhChytani.SetParent(rootRect, false);
        kruhChytani.anchorMin = new Vector2(0.5f, 0.5f);
        kruhChytani.anchorMax = new Vector2(0.5f, 0.5f);
        kruhChytani.pivot = new Vector2(0.5f, 0.5f);
        kruhChytani.SetAsLastSibling();

        var img = go.GetComponent<UnityEngine.UI.Image>();
        var zdroj = ApproachCircle.GetComponent<UnityEngine.UI.Image>();
        if (zdroj != null)
        {
            img.sprite = zdroj.sprite;
            img.color = zdroj.color;
        }
        img.raycastTarget = false;

        float d = PolomerKulicky() * 2f;
        kruhChytani.sizeDelta = new Vector2(d, d);
        go.SetActive(false); // ukaze se az od doby slideru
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

        // viditelny polomer chytani jede s kulickou, pri drzeni se zvetsi
        if (kruhChytani != null && ted >= hitDspTime)
        {
            if (!kruhChytani.gameObject.activeSelf)
                kruhChytani.gameObject.SetActive(true);
            kruhChytani.anchoredPosition = Cube.anchoredPosition;
            float cil = polomer * 2f * (drzi ? FollowNasobek : 1f);
            float d = Mathf.Lerp(kruhChytani.sizeDelta.x, cil, 1f - Mathf.Exp(-20f * Time.deltaTime));
            kruhChytani.sizeDelta = new Vector2(d, d);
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
    // a polomerChytani (draha je tenka, chytani zustava stejne)
    private float PolomerKulicky()
    {
        RectTransform b = Button.GetComponent<RectTransform>();
        float meritko = rootRect.lossyScale.x != 0f ? b.lossyScale.x / rootRect.lossyScale.x : 1f;
        float tlacitko = b.rect.width * 0.5f * meritko;
        return Mathf.Max(tlacitko, polomerChytani);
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
        if (kruhChytani != null)
            kruhChytani.gameObject.SetActive(false);

        Destroy(gameObject, 0.4f);
    }
}
