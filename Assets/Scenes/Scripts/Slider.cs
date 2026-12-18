using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Slider jako v osu! (GDD 5.3): zacina hlavou jako hit circle, pak hrac drzi klik
// a sleduje kulicku po draze az do konce. Body jako hit circle (100 / 50 / 25 / 0).
// Hodnoti se podil casu, kdy hrac drzel kulicku (od doby do konce slideru).
// Pozdni stisk a predcasne pusteni ubiraji ten cas samy, brzky stisk se odecte.
// Podil 90 %+ = 100, 60 %+ = 50, nad 0 = 25, nic = 0.
public class Slider : MonoBehaviour
{
    // okna pro klik na hlavu, stejna jako u HitCircle (GDD 5.2)
    private const double MidOkno = 0.20;   // nejpozdejsi klik po dobe
    private const double BrzoOkno = 0.35;  // drivejsi klik se ignoruje
    private const float FollowNasobek = 2f; // pri drzeni staci byt do 2x polomeru kulicky

    [SerializeField] private GameObject ApproachCircle;
    [SerializeField] private RectTransform Cube;        // hlava, behem slideru je to kulicka
    [SerializeField] private RectTransform bodyParent;  // sem se skladaji segmenty drahy
    [SerializeField] private RectTransform segmentPrefab;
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

    private bool hlavaVyresena = false;
    private bool drzi = false; // hrac prave sleduje kulicku
    private double drzenoCas = 0;   // kolik sekund mezi dobou a koncem hrac drzel kulicku
    private double brzkyStisk = 0;  // o kolik drive nez doba hrac stiskl hlavu
    private double minulyCas;       // dspTime minuleho snimku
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
        canvasCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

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
            seg.sizeDelta = new Vector2(smer.magnitude + seg.sizeDelta.y, seg.sizeDelta.y); // presah = kulate spoje
            seg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(smer.y, smer.x) * Mathf.Rad2Deg);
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
        float polomer = Button.GetComponent<RectTransform>().rect.width * 0.5f;

        // hlava: klik jako u hit circle
        if (!hlavaVyresena)
        {
            double odchylka = -doDobyti; // zaporne = pred dobou
            if (stisk && vzdalenost <= polomer && odchylka >= -BrzoOkno)
            {
                hlavaVyresena = true;
                brzkyStisk = System.Math.Max(0.0, -odchylka);
                drzi = true;
                ApproachCircle.SetActive(false);
            }
            else if (odchylka > MidOkno)
            {
                hlavaVyresena = true; // hlava minuta, kulicku jde jeste chytit
                ApproachCircle.SetActive(false);
            }
        }

        // sledovani kulicky (az od doby slideru)
        if (ted >= hitDspTime)
        {
            if (!drzeno)
                drzi = false;
            else if (drzi)
                drzi = vzdalenost <= polomer * FollowNasobek;
            else
                drzi = vzdalenost <= polomer; // znovu chytit = byt primo na kulicce
        }

        // pricist cas drzeni, jen mezi dobou a koncem slideru
        if (drzi)
        {
            double od = System.Math.Max(minulyCas, hitDspTime);
            double doCasu = System.Math.Min(ted, endDspTime);
            if (doCasu > od)
                drzenoCas += doCasu - od;
        }
        minulyCas = ted;

        if (ted >= endDspTime)
            Vyhodnot();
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
