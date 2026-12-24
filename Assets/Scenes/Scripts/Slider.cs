using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Slider jako v osu! (GDD 5.3): zacina hlavou jako hit circle, pak hrac drzi klik
// a sleduje kulicku po draze az do konce. Body jako hit circle (100 / 50 / 25 / 0).
// Hodnoti se podil casu, kdy hrac drzel kulicku (od doby do konce slideru).
// Stisk hlavy do 0.10 s od doby (jako Primo u hit circle) neubira nic. Drivejsi stisk
// se odecte, pozdejsi stisk a predcasne pusteni ubiraji ten cas samy.
// Podil 90 %+ = 100, 60 %+ = 50, nad 0 = 25, nic = 0.
// Slider se muze otacet: na konci drahy je sipka a kulicka se vrati zpatky.
public class Slider : MonoBehaviour
{
    // stejna okna jako HitCircle (GDD 5.2)
    private const double PrimoOkno = 0.10; // stisk hlavy v tomto okne se bere jako presne na dobu
    private const double MidOkno = 0.20;   // do kdy po dobe jde hlava jeste stisknout

    // kratsi prulet nez tohle (s) se mysi neda sledovat, u takoveho slideru s otockami staci drzet hlavu
    private const float RychlyPrulet = 0.25f;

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
    [SerializeField] private float velikostHlavy = 100f;  // stejna jako hit circle (100 z vysky 600 = zhruba CS 3 v osu!), ridi i sipku a chytani

    [Header("Sipka otoceni")]
    [SerializeField] private Sprite spriteSipky;          // SliderSipka, miri doprava

    private const float PodilSipky = 0.8f; // ctverec pod sipkou = vnitrek hlavy (tlacitko 80 ze 100)
    private const float PulzSipky = 1.2f; // na dobu se sipka zvetsi a do dalsi doby se vrati na 1x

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

    private int otocky;          // kolikrat se kulicka otoci (0 = jen tam)
    private double prvniDobaDsp; // prvni doba skladby na DSP hodinach
    private double delkaDoby;    // v sekundach
    private RectTransform sipkaKonec;
    private RectTransform sipkaHlava;

    private bool hlavaVyresena = false; // doba uz prisla, priblizovaci kruh je pryc
    private bool drziPredDobou = false;   // hrac stiskl hlavu pred dobou a porad drzi
    private bool drzi = false; // hrac prave sleduje kulicku
    private double drzenoCas = 0;   // kolik sekund mezi dobou a koncem hrac drzel kulicku
    private double brzkyStisk = 0;  // o kolik drive nez doba hrac stiskl hlavu (v Primo okne 0)
    private double pozdniStisk = 0; // o kolik po dobe hrac stiskl hlavu, jen v Primo okne (vrati se mu)
    private bool hlavaStisknuta = false; // hlavu uz hrac trefil, podruhe se nepocita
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

        // hlava stejne velka jako hit circle: v prefabu je Middle zmenseny na 0.61
        float zaklad = ApproachCircle.GetComponent<RectTransform>().rect.width;
        if (zaklad > 0f)
            Cube.localScale = Vector3.one * (velikostHlavy / zaklad);

        // i napisy hodnoceni stejne velke jako u hit circle
        foreach (GameObject napis in new[] { Brzo, Mid, Primo, Pozde })
            napis.transform.localScale = Vector3.one;
    }

    public void Init(float rate, double hitDsp, float sliderDuration, List<Vector2> body,
        int pocetOtocek, double prvniDoba, float doba)
    {
        approachRate = Mathf.Max(rate, 0.01f);
        hitDspTime = hitDsp;
        duration = Mathf.Max(sliderDuration, 0.1f);
        endDspTime = hitDspTime + duration;
        otocky = Mathf.Max(0, pocetOtocek);
        prvniDobaDsp = prvniDoba;
        delkaDoby = doba;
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
        VytvorSipky();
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

    // sipky na koncich drahy, kde se kulicka otoci; miri zpatky po draze
    private void VytvorSipky()
    {
        if (otocky < 1 || celkovaDelka <= 0f)
            return;

        if (spriteSipky == null)
        {
            Debug.LogWarning("Slider: v prefabu chybí Sprite Sipky, otočka se nezobrazí.");
            return;
        }

        // body na stejnem miste preskocit, jinak by sipka nemela smer
        int posledni = draha.Count - 1;
        int pred = posledni;
        while (pred > 0 && delkyDoBodu[pred] >= celkovaDelka)
            pred--;
        int po = 0;
        while (po < posledni && delkyDoBodu[po] <= 0f)
            po++;

        sipkaKonec = VytvorSipku("SipkaKonec", draha[posledni], draha[pred] - draha[posledni]);
        if (otocky >= 2)
            sipkaHlava = VytvorSipku("SipkaHlava", draha[0], draha[po] - draha[0]);
    }

    private RectTransform VytvorSipku(string jmeno, Vector2 pozice, Vector2 smer)
    {
        // ctverec zustava rovne jako ostatni body, otaci se jen sipka na nem
        RectTransform podklad = VytvorObrazek(jmeno, bodyParent, spriteBodu);
        podklad.anchoredPosition = pozice;
        podklad.sizeDelta = Vector2.one * (velikostHlavy * PodilSipky);

        RectTransform sipka = VytvorObrazek("Sipka", podklad, spriteSipky);
        sipka.sizeDelta = podklad.sizeDelta;
        sipka.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(smer.y, smer.x) * Mathf.Rad2Deg);

        podklad.gameObject.SetActive(false); // zapina AktualizujSipky
        return podklad;
    }

    private static RectTransform VytvorObrazek(string jmeno, RectTransform rodic, Sprite sprite)
    {
        var go = new GameObject(jmeno, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(rodic, false);
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);

        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return r;
    }

    // sipka je videt, dokud na jejim konci zbyva otocka, a pulzuje na kazdou dobu
    private void AktualizujSipky(double ted, float podil)
    {
        if (sipkaKonec == null)
            return;

        // liche otocky jsou na konci drahy, sude u hlavy
        int hotovo = Mathf.Min((int)(podil * (otocky + 1)), otocky);
        int zbyvaKonec = (otocky + 1) / 2 - (hotovo + 1) / 2;
        int zbyvaHlava = otocky / 2 - hotovo / 2;

        double doby = (ted - prvniDobaDsp) / delkaDoby;
        float faze = (float)(doby - System.Math.Floor(doby));
        Vector3 meritko = Vector3.one * Mathf.Lerp(PulzSipky, 1f, faze);

        sipkaKonec.gameObject.SetActive(zbyvaKonec > 0);
        sipkaKonec.localScale = meritko;

        if (sipkaHlava != null)
        {
            // pred dobou je na hlave hit circle, sipka az kdyz kulicka odjede
            sipkaHlava.gameObject.SetActive(ted >= hitDspTime && zbyvaHlava > 0);
            sipkaHlava.localScale = meritko;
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

    // podil casu slideru (0 az 1) na podil drahy: pri kazde otocce se smer obrati
    private float PodilDrahy(float podil)
    {
        float useky = podil * (otocky + 1);
        int usek = Mathf.Min((int)useky, otocky);
        float t = useky - usek;
        return usek % 2 == 0 ? t : 1f - t;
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
        float podil = Mathf.Clamp01((float)((ted - hitDspTime) / duration));
        Cube.anchoredPosition = PoziceNaDraze(PodilDrahy(podil));
        AktualizujSipky(ted, podil);
        Button.transform.rotation = Quaternion.identity;

        Mouse mys = Mouse.current;
        bool stisk = mys != null && mys.leftButton.wasPressedThisFrame;
        bool drzeno = mys != null && mys.leftButton.isPressed;
        float vzdalenost = VzdalenostMysi(mys, Cube.anchoredPosition);
        float polomer = PolomerKulicky();

        if (ted < hitDspTime)
        {
            // pred dobou: stisk na hlave se pocita, ale jak brzo byl, se odecte
            if (stisk && vzdalenost <= polomer)
            {
                drziPredDobou = true;
                brzkyStisk = doDobyti > PrimoOkno ? doDobyti : 0;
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
                hlavaStisknuta = drzi;
            }

            // pozdni stisk hlavy: kulicka uz odjela, ale hrac trefil hlavu, tak ji hned
            // drzi, pokud je v kruhu drzeni kolem kulicky (jako v osu!)
            double pozde = ted - hitDspTime;
            if (stisk && !drzi && !hlavaStisknuta && pozde <= MidOkno
                && VzdalenostMysi(mys, draha[0]) <= polomer)
            {
                hlavaStisknuta = true;
                drzi = true;
                if (pozde <= PrimoOkno)
                    pozdniStisk = pozde;
            }

            // sledovani jako v osu!: drzet tlacitko a byt na kulicce,
            // chytit = do 1x polomeru, udrzet = do 2.4x polomeru. Novy stisk netreba.
            if (!drzeno)
                drzi = false;
            else if (RychleOtocky() && VzdalenostMysi(mys, draha[0]) <= polomer)
                drzi = true; // rychle otocky: mys stoji na hlave, kulicka se k ni vraci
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

    private bool RychleOtocky()
    {
        return otocky > 0 && duration / (otocky + 1) <= RychlyPrulet;
    }

    // polomer pro chytani v souradnicich slideru: cela hlava, jako v osu!
    // (pul strany ctverce, viz VzdalenostMysi)
    private float PolomerKulicky()
    {
        return velikostHlavy * 0.5f;
    }

    // vzdalenost ve ctverci, ne v kruhu: hlava i kruh chytani jsou ctvercove, takze
    // se pocita cela plocha, kterou hrac vidi, i s rohy
    private float VzdalenostMysi(Mouse mys, Vector2 odkud)
    {
        if (mys == null)
            return float.MaxValue;

        Vector2 mysPos = mys.position.ReadValue();
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rootRect, mysPos, canvasCam, out Vector2 lokal))
            return float.MaxValue;

        Vector2 d = lokal - odkud;
        return Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
    }

    private void Vyhodnot()
    {
        double podil = System.Math.Max(0.0, (drzenoCas + pozdniStisk - brzkyStisk) / duration);

        // ladici vypis: proc slider dostal svuj vysledek
        Debug.Log($"Slider: drzeno {drzenoCas:F2} s z {duration:F2} s, brzky stisk {brzkyStisk:F2} s, pozdni stisk vracen {pozdniStisk:F2} s, " +
                  $"podil {podil * 100.0:F0} %, polomer kulicky {PolomerKulicky():F0}, mimo kulicku pri drzenem tlacitku {ztraceno:F2} s");

        // zaokrouhleni na stupne jako u hit circle (GDD 5.3)
        if (podil >= 0.90)
        {
            Judge(100);
            smithingMan.ScoreAdd(100);
        }
        else if (podil >= 0.60)
        {
            Judge(50);
            smithingMan.ScoreAdd(50);
        }
        else if (podil > 0.0)
        {
            Judge(25);
            smithingMan.ScoreAdd(25);
        }
        else
        {
            Judge(0);
        }
    }

    private void Judge(int body)
    {
        judged = true;

        // cislo, jiskry a zvuk misto napisu Brzo / Mid / Primo / Pozde
        EfektZasahu.Ukaz(body, transform.parent, Cube.position, smithingMan.cam2);

        ApproachCircle.SetActive(false);
        Cube.gameObject.SetActive(false);
        bodyParent.gameObject.SetActive(false);
        if (kruhChytani != null)
            kruhChytani.gameObject.SetActive(false);

        Destroy(gameObject, 0.4f);
    }
}
