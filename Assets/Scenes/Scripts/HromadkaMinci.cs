using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Hromadka minci na pultu (GDD 5.5): kazda mince je jeden zlatak, vedle stoji listecek s poctem.
// Kdyz zakaznik zaplati, nove mince spadnou na hromadku a cislo se docita. Pri nakupu zase ubyvaji.
// Druha stejna hromadka je v obchode (GDD 7.3), pri otevreni se nasype a pri zavreni si ji hrac sebere.
// Vytvari se cela v kodu, v editoru neni co zapojovat. Obrazky jsou v Resources/Mena.
public class HromadkaMinci : MonoBehaviour
{
    // vic minci uz se na pult nevejde, dal roste jen cislo
    public const int NejvicMinci = 300;

    // horni plocha pultu vlevo od zakaznika (z pohledu hrace)
    private static readonly Vector3 Stred = new Vector3(-2.3f, 3.13f, -10.56f);
    // listecek od stredu hromadky
    private static readonly Vector3 PosunListecku = new Vector3(-1.2f, 0f, 0.26f);

    private const float Polomer = 0.135f;
    private const float Tloustka = 0.024f;
    private const int Hran = 28;

    private const float SirkaListecku = 0.95f;
    private const float NaklonListecku = 14f; // stupne, opira se dozadu

    private const float VyskaPadu = 0.7f;
    private const float DobaPadu = 0.28f;
    private const float DobaSypani = 1.2f; // za jak dlouho zacnou padat vsechny nove mince
    private const float DobaUbirani = 0.6f;

    // sebrani: mince jedna po druhe preleti pres hranu pultu dolu k hraci (od stredu hromadky)
    private static readonly Vector3 KapsaHrace = new Vector3(-1.2f, -1.2f, 1.9f);
    private const float VyskaObloukuSebrani = 0.8f;
    private const float DobaLetu = 0.35f;
    private const float DobaSebrani = 0.5f; // za jak dlouho se zvedne posledni mince

    // sloupky: sloupec, rada (0 = vpredu) a kolik minci unesou, dohromady NejvicMinci.
    // V tomhle poradi se zacinaji stavet.
    private static readonly int[,] Sloupky =
    {
        { 1, 1, 36 }, { 2, 0, 18 }, { 2, 1, 34 }, { 1, 0, 18 },
        { 0, 1, 28 }, { 1, 2, 34 }, { 3, 1, 26 }, { 2, 2, 32 },
        { 0, 0, 12 }, { 3, 0, 12 }, { 0, 2, 26 }, { 3, 2, 24 }
    };

    private readonly List<GameObject> mince = new List<GameObject>();
    private Vector3[] mista;
    private float[] natoceni;
    private Mesh tvar;
    private Material material;
    private TextMeshProUGUI cislo;
    private int cil;        // kolik zlataku hrac ma
    private int ukazano;    // kolik jich zatim ukazuje hromadka a cislo
    private Coroutine sypani;
    private bool vObchode;
    private RectTransform listecek;
    private Vector3 mistoListecku;

    // na pultu u zakaznika
    public static HromadkaMinci Vytvor()
    {
        return Vytvor(Stred, 0f, PosunListecku, false);
    }

    // natoceni 0 = hrac se diva na jih (k zakaznikovi), 180 = na sever.
    // vObchode: hromadka je schovana, dokud se nezavola Nasyp
    public static HromadkaMinci Vytvor(Vector3 stred, float natoceni, Vector3 posunListecku, bool vObchode)
    {
        var hromadka = new GameObject("HromadkaMinci").AddComponent<HromadkaMinci>();
        hromadka.transform.position = stred;
        hromadka.transform.rotation = Quaternion.Euler(0f, natoceni, 0f);
        hromadka.Postav(posunListecku);
        hromadka.vObchode = vObchode;
        if (vObchode)
            hromadka.gameObject.SetActive(false);
        return hromadka;
    }

    // hrac otevrel obchod a vysype zlataky na pult
    public void Nasyp()
    {
        gameObject.SetActive(true);
        listecek.localPosition = mistoListecku;
        Ukaz(0);
        Zmena(SaveSystem.Instance != null ? SaveSystem.Instance.Zlataky : 0);
    }

    // hrac odchazi z obchodu a zlataky si bere s sebou
    public void Seber()
    {
        if (!gameObject.activeSelf) return;

        if (sypani != null) StopCoroutine(sypani);
        sypani = StartCoroutine(Sbirej());
    }

    private void OnEnable()
    {
        SaveSystem.ZlatakyZmena += Zmena;
    }

    private void OnDisable()
    {
        SaveSystem.ZlatakyZmena -= Zmena;
        sypani = null; // vypnutim objektu coroutine skoncila
    }

    // az ve Start, SaveSystem vznikne v Awake
    private void Start()
    {
        if (vObchode) return; // sype se az z Nasyp

        cil = SaveSystem.Instance != null ? SaveSystem.Instance.Zlataky : 0;
        Ukaz(cil);
    }

    private void Zmena(int zlataky)
    {
        cil = zlataky;
        if (sypani != null) StopCoroutine(sypani);
        sypani = null;

        if (cil < ukazano)
            sypani = StartCoroutine(Ubirej());
        else if (cil > ukazano)
            sypani = StartCoroutine(Sypej());
        else
            Ukaz(cil);
    }

    // nakup: mince mizi shora a cislo klesa
    private IEnumerator Ubirej()
    {
        int zacatek = ukazano;

        for (float cas = 0f; cas < DobaUbirani; cas += Time.deltaTime)
        {
            Ukaz(Mathf.RoundToInt(Mathf.Lerp(zacatek, cil, cas / DobaUbirani)));
            yield return null;
        }

        sypani = null;
        Ukaz(cil);
    }

    // mince leti shora hromadky, s posledni zmizi i listecek
    private IEnumerator Sbirej()
    {
        int videt = Mathf.Min(ukazano, NejvicMinci);
        Ukaz(ukazano); // co jeste padalo, uz lezi

        for (float cas = 0f; cas < DobaSebrani + DobaLetu; cas += Time.deltaTime)
        {
            for (int i = 0; i < videt; i++)
            {
                float let = (cas - DobaSebrani * (videt - 1 - i) / videt) / DobaLetu;
                if (let < 0f) continue;

                mince[i].SetActive(let < 1f);
                mince[i].transform.localPosition = LetDoKapsy(mista[i], let);
            }

            float letListecku = (cas - DobaSebrani) / DobaLetu;
            if (letListecku > 0f)
                listecek.localPosition = LetDoKapsy(mistoListecku, letListecku);
            yield return null;
        }

        sypani = null;
        gameObject.SetActive(false);
    }

    private static Vector3 LetDoKapsy(Vector3 odkud, float t)
    {
        t = Mathf.Clamp01(t);
        return Vector3.Lerp(odkud, KapsaHrace, t) + Vector3.up * (VyskaObloukuSebrani * 4f * t * (1f - t));
    }

    private IEnumerator Sypej()
    {
        int zacatek = ukazano;
        Ukaz(zacatek); // co jeste padalo z minula, uz lezi
        float cas = 0f;

        while (cas < DobaSypani + DobaPadu)
        {
            cas += Time.deltaTime;

            for (int i = zacatek; i < cil; i++)
            {
                float pad = (cas - Spusteni(i - zacatek, cil - zacatek)) / DobaPadu;
                if (pad < 0f) break;

                ukazano = Mathf.Max(ukazano, i + 1);
                if (i < NejvicMinci)
                {
                    pad = Mathf.Clamp01(pad);
                    PridejMinci(i).transform.localPosition = mista[i] + Vector3.up * (VyskaPadu * (1f - pad * pad));
                }
            }

            cislo.text = ukazano.ToString();
            yield return null;
        }

        sypani = null;
        Ukaz(cil);
    }

    // cas, kdy zacne padat k-ta z novych minci
    private static float Spusteni(int k, int novych)
    {
        return DobaSypani * k / novych;
    }

    // hned a bez pohybu
    private void Ukaz(int kolik)
    {
        ukazano = kolik;
        int videt = Mathf.Min(kolik, NejvicMinci);

        for (int i = 0; i < videt; i++)
            PridejMinci(i).transform.localPosition = mista[i];
        for (int i = videt; i < mince.Count; i++)
            mince[i].SetActive(false);

        cislo.text = kolik.ToString();
    }

    private GameObject PridejMinci(int i)
    {
        while (mince.Count <= i)
        {
            var obj = new GameObject("Mince");
            obj.transform.SetParent(transform, false);
            obj.transform.localRotation = Quaternion.Euler(0f, natoceni[mince.Count], 0f);
            obj.AddComponent<MeshFilter>().sharedMesh = tvar;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            mince.Add(obj);
        }

        mince[i].SetActive(true);
        return mince[i];
    }

    private void Postav(Vector3 posunListecku)
    {
        SpocitejMista(out mista, out natoceni);
        tvar = TvarMince();

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", NactiObrazek("Mena/PovrchMince"));
        material.SetFloat("_Smoothness", 0.45f);

        PostavListecek(posunListecku);
    }

    private void OnDestroy()
    {
        Destroy(tvar);
        Destroy(material);
    }

    // Kam patri kazda mince (od stredu hromadky) v poradi, jak pribyvaji. Vzdy stejne, hromadka po nacteni hry vypada jako predtim.
    public static void SpocitejMista(out Vector3[] mista, out float[] natoceni)
    {
        mista = new Vector3[NejvicMinci];
        natoceni = new float[NejvicMinci];
        var nahoda = new System.Random(7);
        var vysky = new int[Sloupky.GetLength(0)];

        for (int i = 0; i < NejvicMinci; i++)
        {
            // dalsi mince prijde na sloupek, ktery je nejmin zaplneny; pozdejsi sloupky zacinaji se zpozdenim
            int kam = -1;
            float nejmin = float.MaxValue;
            for (int s = 0; s < vysky.Length; s++)
            {
                float zaplneni = (vysky[s] + 1f) / Sloupky[s, 2] + s * 0.12f;
                if (vysky[s] < Sloupky[s, 2] && zaplneni < nejmin)
                {
                    nejmin = zaplneni;
                    kam = s;
                }
            }

            // sude rady jsou posunute, aby sloupky nestaly jako vojaci
            float posun = Sloupky[kam, 1] == 1 ? 0.07f : -0.07f;
            float x = (Sloupky[kam, 0] - 1.5f) * 0.3f + posun + Krive(nahoda, 0.014f);
            float z = (1 - Sloupky[kam, 1]) * 0.28f + Krive(nahoda, 0.014f);

            mista[i] = new Vector3(x, vysky[kam] * Tloustka, z);
            natoceni[i] = (float)nahoda.NextDouble() * 360f;
            vysky[kam]++;
        }
    }

    private static float Krive(System.Random nahoda, float nejvic)
    {
        return ((float)nahoda.NextDouble() * 2f - 1f) * nejvic;
    }

    // plochy valecek, pocatek je uprostred spodni strany; lic i rub maji obrazek mince, hrana jeho okraj
    private static Mesh TvarMince()
    {
        var body = new List<Vector3>();
        var normaly = new List<Vector3>();
        var uv = new List<Vector2>();
        var trojuhelniky = new List<int>();
        var stredUv = new Vector2(0.5f, 0.5f);

        for (int strana = 0; strana < 2; strana++)
        {
            bool lic = strana == 0;
            int stred = body.Count;
            float y = lic ? Tloustka : 0f;

            body.Add(new Vector3(0f, y, 0f));
            normaly.Add(lic ? Vector3.up : Vector3.down);
            uv.Add(stredUv);

            for (int i = 0; i <= Hran; i++)
            {
                Vector2 smer = Smer(i);
                body.Add(new Vector3(smer.x * Polomer, y, smer.y * Polomer));
                normaly.Add(lic ? Vector3.up : Vector3.down);
                uv.Add(stredUv + smer * 0.47f);

                if (i == Hran) continue;
                trojuhelniky.Add(stred);
                trojuhelniky.Add(stred + (lic ? i + 2 : i + 1));
                trojuhelniky.Add(stred + (lic ? i + 1 : i + 2));
            }
        }

        int hrana = body.Count;
        for (int i = 0; i <= Hran; i++)
        {
            Vector2 smer = Smer(i);
            for (int nahore = 0; nahore < 2; nahore++)
            {
                body.Add(new Vector3(smer.x * Polomer, nahore * Tloustka, smer.y * Polomer));
                normaly.Add(new Vector3(smer.x, 0f, smer.y));
                uv.Add(stredUv + smer * (nahore == 1 ? 0.47f : 0.49f));
            }

            if (i == Hran) continue;
            int a = hrana + i * 2;
            trojuhelniky.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 });
        }

        var tvar = new Mesh { name = "Mince" };
        tvar.SetVertices(body);
        tvar.SetNormals(normaly);
        tvar.SetUVs(0, uv);
        tvar.SetTriangles(trojuhelniky, 0);
        tvar.RecalculateBounds();
        return tvar;
    }

    private static Vector2 Smer(int i)
    {
        float uhel = i * 2f * Mathf.PI / Hran;
        return new Vector2(Mathf.Cos(uhel), Mathf.Sin(uhel));
    }

    private void PostavListecek(Vector3 posun)
    {
        Texture2D papir = NactiObrazek("Mena/Listecek");
        float sirka = papir != null ? papir.width : 680f;
        float vyska = papir != null ? papir.height : 170f;

        var obj = new GameObject("Listecek", typeof(RectTransform));
        obj.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)obj.transform;
        listecek = rect;
        mistoListecku = posun;
        rect.SetParent(transform, false);
        rect.pivot = new Vector2(0.5f, 0f); // stoji na spodni hrane
        rect.sizeDelta = new Vector2(sirka, vyska);
        rect.localPosition = posun;
        rect.localRotation = Quaternion.Euler(NaklonListecku, 180f, 0f); // licem k hraci
        rect.localScale = Vector3.one * (SirkaListecku / sirka);

        var obrazek = Prvek("Papir", rect).AddComponent<RawImage>();
        obrazek.texture = papir;
        obrazek.enabled = papir != null;
        obrazek.raycastTarget = false;

        cislo = Prvek("Cislo", rect).AddComponent<TextMeshProUGUI>();
        if (PismoHry.Nadpis != null)
            cislo.font = PismoHry.Nadpis;
        cislo.color = new Color32(128, 20, 14, 255);
        cislo.alignment = TextAlignmentOptions.Center;
        cislo.raycastTarget = false;
        cislo.enableAutoSizing = true;
        cislo.fontSizeMax = vyska * 0.8f;
        cislo.fontSizeMin = vyska * 0.3f;
    }

    // prvek pres cely listecek
    private static GameObject Prvek(string jmeno, RectTransform rodic)
    {
        var obj = new GameObject(jmeno, typeof(RectTransform));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(rodic, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return obj;
    }

    private static Texture2D NactiObrazek(string cesta)
    {
        var textura = Resources.Load<Texture2D>(cesta);
        if (textura == null)
            Debug.LogWarning($"Obrazek {cesta} chybi v Resources.");
        return textura;
    }
}
