using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Obchod ve stanku na sever od kovarny (GDD 7.3). Produkty se vznaseji nad pultem po jednom,
// na provazku maji visacku s cenou, pod nimi je pergamen s popisem a listek s nakupem.
// E otevre a zavre, A/D listuje, 1 koupi (klavesy cte Controlz).
// Vytvari se cely v kodu, v editoru neni co zapojovat. Obrazky, tvary a Produkty.json jsou
// v Resources/Obchod. Svetlo je v obrazcich zapecene, proto material Unlit.
public class Obchod : MonoBehaviour
{
    public static event Action<string> ProduktKoupen; // id produktu

    // jeden zaznam v Resources/Obchod/Produkty.json; podle id se jmenuje i obrazek a tvar
    public class Produkt
    {
        public string id;
        public string nazev;
        public int cena;
        public List<string> popis = new List<string>();
    }

    private class Vec
    {
        public Produkt produkt;
        public Transform objekt;
        public RawImage razitko;
        public Vector3 hacek; // kde je na veci uvazany provazek s cenou
    }

    // vsechno je ve svetovych souradnicich, hrac stoji na (-4.71, 18.84) a diva se na sever
    private static readonly Vector3 MistoVeci = new Vector3(-4.71f, 4.3f, 23.9f);
    private static readonly Vector3 MistoSipky = new Vector3(2.28f, 4.2f, 23.6f); // x je od stredu na obe strany
    private static readonly Vector3 MistoNapisu = new Vector3(-4.71f, 5.62f, 22.65f);
    private static readonly Vector3 MistoPapiru = new Vector3(-4.71f, 2.86f, 22.62f);
    private static readonly Vector3 MistoMinci = new Vector3(-7.45f, 2.575f, 23.75f);
    private static readonly Vector3 PosunListeckuMinci = new Vector3(-0.4f, 0f, 0.63f);

    private const float VelikostVeci = 0.93f;
    private const float DobaOtevreni = 0.45f;
    private const float DobaPosunu = 0.55f;
    private const float DobaStisku = 0.22f;
    private const float DobaRazitka = 0.18f;
    private const float DobaZatreseni = 0.4f;
    private const float DelkaPosunu = 3f;
    private const float DelkaProvazku = 0.34f;
    private const float MeritkoPapiru = 0.002667f; // metru na pixel obrazku

    private const float MistoListku = -146f;       // od stredu papiru, v pixelech
    private static readonly Vector2 StredVisacky = new Vector2(35f, -35f); // mezi dirkou a pravym okrajem

    private static readonly Color Inkoust = new Color32(18, 10, 6, 255);
    private static readonly Color Cervena = new Color32(142, 20, 16, 255);
    private static readonly Color CervenaCena = new Color32(192, 28, 16, 255);

    private Controlz hrac;
    private readonly List<Vec> veci = new List<Vec>();
    private readonly List<Material> materialy = new List<Material>();

    private GameObject vnitrek; // vse, co je videt jen v otevrenem obchode
    private Transform sipkaVlevo;
    private Transform sipkaVpravo;
    private Material materialVlevo;
    private Material materialVpravo;
    private HromadkaMinci hromadka;

    private RectTransform pergamen;
    private TextMeshProUGUI nazev;
    private TextMeshProUGUI popis;
    private RectTransform listek;
    private TextMeshProUGUI textListku;
    private RectTransform visacka;
    private TextMeshProUGUI cena;
    private RawImage minceCeny;
    private LineRenderer provazek;
    private GameObject napoveda; // listek "E. Otevrit" pred zavrenym obchodem

    private bool otevreno;
    private float otevreni;          // 0 = zavreno, 1 = otevreno
    private int vybrany;             // ktery produkt je (nebo prave prijizdi) uprostred
    private int predchozi;
    private int smer;
    private int cekajici;            // stisk behem posunu, provede se hned po nem
    private float casPosunu = DobaPosunu;
    private int napsany = -1;        // pro ktery produkt jsou texty na papirech
    private float odNakupu = 10f;
    private float odOdmitnuti = 10f;

    public static Obchod Vytvor(Controlz hrac)
    {
        var obchod = new GameObject("ObchodVyber").AddComponent<Obchod>();
        obchod.hrac = hrac;
        obchod.Postav();
        return obchod;
    }

    private void OnEnable()
    {
        Controlz.ObchodOtevren += Otevri;
        Controlz.ObchodPosun += Posun;
        Controlz.ObchodKoupit += Kup;
    }

    private void OnDisable()
    {
        Controlz.ObchodOtevren -= Otevri;
        Controlz.ObchodPosun -= Posun;
        Controlz.ObchodKoupit -= Kup;
    }

    private void OnDestroy()
    {
        foreach (Material material in materialy)
            Destroy(material);
    }

    private void Otevri(bool otevrit)
    {
        otevreno = otevrit;
        cekajici = 0;
        if (otevrit)
        {
            hromadka.Nasyp();
            napsany = -1; // od minula mohly pribyt zlataky
        }
        else
            hromadka.Seber();
    }

    private void Posun(int kam)
    {
        if (veci.Count < 2) return;

        if (casPosunu < DobaPosunu)
        {
            cekajici = kam;
            return;
        }

        smer = kam;
        predchozi = vybrany;
        vybrany = (vybrany + kam + veci.Count) % veci.Count;
        casPosunu = 0f;
    }

    private void Kup()
    {
        // behem posunu neni jasne, co by hrac kupoval
        if (veci.Count == 0 || casPosunu < DobaPosunu) return;

        Produkt produkt = veci[vybrany].produkt;
        if (SaveSystem.Instance.MaProdukt(produkt.id)) return;

        if (SaveSystem.Instance.KupProdukt(produkt.id, produkt.cena))
        {
            odNakupu = 0f;
            napsany = -1;
            ProduktKoupen?.Invoke(produkt.id); // hrac ho pujde pribit (Pribijeni)
        }
        else
            odOdmitnuti = 0f;
    }

    private void LateUpdate()
    {
        float krok = Time.deltaTime;
        otevreni = Mathf.MoveTowards(otevreni, otevreno ? 1f : 0f, krok / DobaOtevreni);
        casPosunu += krok;
        odNakupu += krok;
        odOdmitnuti += krok;

        if (casPosunu >= DobaPosunu && cekajici != 0)
        {
            int kam = cekajici;
            cekajici = 0;
            Posun(kam);
        }

        napoveda.SetActive(!otevreno && otevreni <= 0f && hrac.DivaSeNaObchod);
        vnitrek.SetActive(otevreni > 0f && veci.Count > 0);
        if (!vnitrek.activeSelf) return;

        float podil = Mathf.Clamp01(casPosunu / DobaPosunu);
        bool posunuje = podil < 1f;
        podil = podil * podil * (3f - 2f * podil);

        UmistiVeci(podil, posunuje);
        UmistiSipky();
        UmistiPapiry(podil, posunuje);
    }

    private void UmistiVeci(float podil, bool posunuje)
    {
        float cas = Time.time;
        float houpani = Mathf.Sin(cas * 2.1f) * 0.055f;

        for (int i = 0; i < veci.Count; i++)
        {
            Vec vec = veci[i];
            bool odjizdi = posunuje && i == predchozi;
            vec.objekt.gameObject.SetActive(i == vybrany || odjizdi);
            if (i != vybrany && !odjizdi) continue;

            // 0 = uprostred, 1 = pryc; dalsi produkt prijizdi z te strany, kam ukazuje sipka
            float kde = odjizdi ? -smer * podil : posunuje ? smer * (1f - podil) : 0f;
            float pryc = Mathf.Abs(kde);

            vec.objekt.position = MistoVeci + new Vector3(kde * DelkaPosunu, houpani - pryc * pryc * 0.25f, pryc * 0.9f);
            // tvar je celem k +z, proto pul otacky k hraci
            float natoceni = Mathf.Sin(cas * 1.15f) * 15f + kde * 60f;
            vec.objekt.rotation = Quaternion.Euler(0f, 180f - natoceni, Mathf.Sin(cas * 0.9f) * 1.1f);
            float velikost = VelikostVeci * Mathf.Max(0.001f, 1f - Mathf.Pow(pryc, 1.6f)) * Vyskok(otevreni);
            vec.objekt.localScale = Vector3.one * velikost;

            bool koupene = SaveSystem.Instance.MaProdukt(vec.produkt.id);
            vec.razitko.gameObject.SetActive(koupene);
            if (koupene)
            {
                // cerstve razitko dopadne zepredu
                float dopad = i == vybrany ? Mathf.Clamp01(odNakupu / DobaRazitka) : 1f;
                vec.razitko.rectTransform.localScale = Vector3.one * (1f + (1f - dopad) * 1.6f);
                vec.razitko.color = new Color(1f, 1f, 1f, 0.92f * dopad);
            }
        }
    }

    private void UmistiSipky()
    {
        float vyska = Mathf.Sin(Time.time * 2.1f + 1f) * 0.02f;
        UmistiSipku(sipkaVlevo, materialVlevo, -1, vyska);
        UmistiSipku(sipkaVpravo, materialVpravo, 1, vyska);
    }

    // sipka, kterou hrac zmackl, uskoci do strany a zasviti
    private void UmistiSipku(Transform sipka, Material material, int strana, float vyska)
    {
        bool stisk = smer == strana && casPosunu < DobaStisku;
        float x = MistoVeci.x + strana * (MistoSipky.x + (stisk ? 0.1f : 0f));
        sipka.position = new Vector3(x, MistoSipky.y + vyska, MistoSipky.z);
        sipka.localScale = Vector3.one * ((stisk ? 0.9f : 1f) * Vyskok(otevreni));
        material.SetColor("_BaseColor", stisk ? new Color(1.35f, 1.3f, 1.2f, 1f) : Color.white);
    }

    private void UmistiPapiry(float podil, bool posunuje)
    {
        // v pulce posunu je papir preklopeny na hranu a vymeni se text
        int naPapire = posunuje && podil < 0.5f ? predchozi : vybrany;
        if (naPapire != napsany)
            Napis(naPapire);

        float preklop = posunuje ? Mathf.Max(0.02f, Mathf.Pow(Mathf.Cos(podil * Mathf.PI), 2f)) : 1f;
        var velikost = new Vector3(1f, preklop * Mathf.Max(0.001f, otevreni), 1f);
        pergamen.localScale = velikost;
        listek.localScale = velikost;

        // na malo zlataku listek zavrti hlavou
        float tres = odOdmitnuti < DobaZatreseni
            ? Mathf.Sin(odOdmitnuti * 45f) * (1f - odOdmitnuti / DobaZatreseni) * 16f
            : 0f;
        listek.anchoredPosition = new Vector2(tres, MistoListku);

        UmistiVisacku(podil, posunuje, naPapire);
    }

    private void UmistiVisacku(float podil, bool posunuje, int index)
    {
        Vec vec = veci[index];
        bool ukazat = !SaveSystem.Instance.MaProdukt(vec.produkt.id);
        visacka.gameObject.SetActive(ukazat);
        provazek.enabled = ukazat;
        if (!ukazat) return;

        // visi na provazku z veci a pri posunu za ni vlaje
        Vector3 hacek = vec.objekt.TransformPoint(vec.hacek);
        float kyv = Mathf.Sin(Time.time * 1.6f) * 0.07f;
        if (posunuje)
            kyv += smer * Mathf.Sin(podil * Mathf.PI) * 0.5f;

        float velikost = vec.objekt.localScale.x / VelikostVeci;
        Vector3 konec = hacek + new Vector3(Mathf.Sin(kyv) + 0.06f, -Mathf.Cos(kyv), -0.35f) * (DelkaProvazku * velikost);
        visacka.position = konec;
        visacka.rotation = Quaternion.Euler(0f, 0f, (kyv - 0.1f) * Mathf.Rad2Deg);
        visacka.localScale = Vector3.one * (1.25f / 560f * velikost);

        // provazek je trochu prohnuty
        for (int i = 0; i < provazek.positionCount; i++)
        {
            float t = i / (provazek.positionCount - 1f);
            Vector3 bod = Vector3.Lerp(hacek, konec, t);
            bod.y -= Mathf.Sin(t * Mathf.PI) * 0.04f * velikost;
            provazek.SetPosition(i, bod);
        }
    }

    private void Napis(int index)
    {
        napsany = index;
        Produkt produkt = veci[index].produkt;
        int zlataky = SaveSystem.Instance.Zlataky;
        bool staci = zlataky >= produkt.cena;

        nazev.text = produkt.nazev;
        popis.text = string.Join("\n", produkt.popis);

        listek.gameObject.SetActive(!SaveSystem.Instance.MaProdukt(produkt.id));
        textListku.text = staci ? "1. Koupit" : Chybi(produkt.cena - zlataky);
        textListku.color = staci ? Inkoust : Cervena;

        cena.text = produkt.cena.ToString();
        cena.color = staci ? Inkoust : CervenaCena;
        // mince a cislo jsou spolu uprostred visacky
        float sirkaMince = minceCeny.rectTransform.sizeDelta.x;
        float sirkaCisla = cena.GetPreferredValues(cena.text).x;
        float celkem = sirkaMince + 14f + sirkaCisla;
        minceCeny.rectTransform.anchoredPosition = StredVisacky + new Vector2((sirkaMince - celkem) / 2f, 0f);
        cena.rectTransform.anchoredPosition = StredVisacky + new Vector2((celkem - sirkaCisla) / 2f, 0f);
    }

    private static string Chybi(int kolik)
    {
        if (kolik == 1) return "Chybí 1 zlatý";
        return kolik < 5 ? $"Chybí {kolik} zlaté" : $"Chybí {kolik} zlatých";
    }

    // 0 az 1, ke konci kousek preleti a vrati se
    private static float Vyskok(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return Mathf.Max(0.001f, t * t * (2.7f * t + 1.7f) + 1f);
    }

    // --- stavba ---

    private void Postav()
    {
        // napis je na stanku porad
        Tvar("Obchod", transform, false, materialy, out _).SetPositionAndRotation(MistoNapisu, Quaternion.Euler(0f, 180f, 0f));

        vnitrek = new GameObject("Vnitrek");
        vnitrek.transform.SetParent(transform, false);

        var hacky = new Dictionary<string, Vector3>
        {
            { "Plakat", new Vector3(-0.62f, -0.55f, 0.12f) },
            { "VetsiCedule", new Vector3(-1.05f, -0.66f, 0.12f) },
            { "Inzerat", new Vector3(-0.66f, -0.6f, 0.12f) }
        };

        foreach (Produkt produkt in NactiProdukty())
        {
            var vec = new Vec { produkt = produkt };
            // plakat ma potrhane okraje, potrebuje vyrezavany material
            vec.objekt = Tvar(produkt.id, vnitrek.transform, produkt.id == "Plakat", materialy, out _);
            vec.razitko = PostavRazitko(vec.objekt);
            vec.hacek = hacky.TryGetValue(produkt.id, out Vector3 hacek) ? hacek : new Vector3(-0.6f, -0.6f, 0.12f);
            veci.Add(vec);
        }

        sipkaVlevo = Tvar("SipkaVlevo", vnitrek.transform, false, materialy, out materialVlevo);
        sipkaVpravo = Tvar("SipkaVpravo", vnitrek.transform, false, materialy, out materialVpravo);
        sipkaVlevo.rotation = sipkaVpravo.rotation = Quaternion.Euler(0f, 180f, 0f);

        PostavPapiry();
        PostavVisacku();

        hromadka = HromadkaMinci.Vytvor(MistoMinci, 180f, PosunListeckuMinci, true);
        hromadka.transform.SetParent(transform, true);

        vnitrek.SetActive(false);
    }

    private static List<Produkt> NactiProdukty()
    {
        var json = Resources.Load<TextAsset>("Obchod/Produkty");
        if (json == null)
        {
            Debug.LogError("Obchod/Produkty.json chybi v Resources, obchod je prazdny.");
            return new List<Produkt>();
        }

        return JsonConvert.DeserializeObject<List<Produkt>>(json.text) ?? new List<Produkt>();
    }

    // Model Obchod/{jmeno}Tvar.obj s obrazkem Obchod/{jmeno}.png. Material je kopie, volajici ho na konci smaze.
    public static Transform Tvar(string jmeno, Transform rodic, bool papir, List<Material> materialy, out Material material)
    {
        material = new Material(Resources.Load<Material>(papir ? "Obchod/MaterialPapir" : "Obchod/MaterialVeci"));
        material.SetTexture("_BaseMap", NactiObrazek("Obchod/" + jmeno));
        materialy.Add(material);

        var obj = new GameObject(jmeno);
        obj.transform.SetParent(rodic, false);

        var model = Resources.Load<GameObject>("Obchod/" + jmeno + "Tvar");
        var zdroj = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
        if (zdroj == null)
        {
            Debug.LogWarning($"Model Obchod/{jmeno}Tvar chybi v Resources.");
            return obj.transform;
        }

        obj.AddComponent<MeshFilter>().sharedMesh = zdroj.sharedMesh;
        var kresleni = obj.AddComponent<MeshRenderer>();
        kresleni.sharedMaterial = material;
        kresleni.shadowCastingMode = ShadowCastingMode.Off;
        kresleni.receiveShadows = false;
        return obj.transform;
    }

    // cervene razitko tesne pred veci, hybe se s ni
    private RawImage PostavRazitko(Transform vec)
    {
        RectTransform platno = Platno("Razitko", vec, new Vector2(900f, 300f));
        platno.localPosition = new Vector3(0f, -0.08f, 0.32f);
        platno.localRotation = Quaternion.Euler(0f, 180f, 11f);
        platno.localScale = Vector3.one * (2.1f / 900f);

        RawImage razitko = Obrazek("Obrazek", platno, "Obchod/Razitko");
        razitko.gameObject.SetActive(false);
        return razitko;
    }

    // pergamen s popisem a pod nim listek s nakupem
    private void PostavPapiry()
    {
        RectTransform platno = Platno("Papiry", vnitrek.transform, new Vector2(1100f, 560f));
        platno.position = MistoPapiru;
        platno.rotation = Quaternion.Euler(3.5f, 0f, 0f);
        platno.localScale = Vector3.one * MeritkoPapiru;

        pergamen = Obrazek("Pergamen", platno, "Obchod/Pergamen").rectTransform;
        pergamen.anchoredPosition = new Vector2(0f, 75f);
        nazev = Text("Nazev", pergamen, new Vector2(0f, 77f), new Vector2(880f, 110f), PismoHry.Nadpis, 98f, Cervena);
        popis = Text("Popis", pergamen, new Vector2(0f, -56f), new Vector2(880f, 170f), PismoHry.Text, 62f, Inkoust);

        listek = Obrazek("Listek", platno, "Obchod/Listek").rectTransform;
        textListku = Text("Koupit", listek, new Vector2(0f, 4f), new Vector2(500f, 100f), PismoHry.Text, 66f, Inkoust);

        // stejny listek ukazuje pred zavrenym obchodem, jak ho otevrit
        RectTransform platnoNapovedy = Platno("Napoveda", transform, new Vector2(620f, 180f));
        platnoNapovedy.position = MistoPapiru + new Vector3(0f, MistoListku * MeritkoPapiru, 0f);
        platnoNapovedy.localScale = Vector3.one * MeritkoPapiru;
        RectTransform papir = Obrazek("Listek", platnoNapovedy, "Obchod/Listek").rectTransform;
        Text("Text", papir, new Vector2(0f, 4f), new Vector2(500f, 100f), PismoHry.Text, 66f, Inkoust).text = "E. Otevřít";
        napoveda = platnoNapovedy.gameObject;
        napoveda.SetActive(false);
    }

    private void PostavVisacku()
    {
        visacka = Platno("Visacka", vnitrek.transform, new Vector2(560f, 360f));
        visacka.pivot = new Vector2(100f / 560f, 145f / 360f); // dirka na provazek
        Obrazek("Papir", visacka, "Obchod/Visacka");

        minceCeny = Obrazek("Mince", visacka, "Mena/StaryZlaty");
        minceCeny.rectTransform.sizeDelta = new Vector2(103f, 103f);
        cena = Text("Cislo", visacka, Vector2.zero, new Vector2(230f, 130f), PismoHry.Nadpis, 112f, Inkoust);
        cena.enableAutoSizing = false;
        cena.fontSize = 112f;

        provazek = new GameObject("Provazek").AddComponent<LineRenderer>();
        provazek.transform.SetParent(vnitrek.transform, false);
        var material = new Material(Resources.Load<Material>("Obchod/MaterialVeci"));
        material.SetColor("_BaseColor", new Color32(150, 116, 68, 255));
        materialy.Add(material);
        provazek.sharedMaterial = material;
        provazek.useWorldSpace = true;
        provazek.positionCount = 8;
        provazek.startWidth = provazek.endWidth = 0.022f;
        provazek.shadowCastingMode = ShadowCastingMode.Off;
        provazek.receiveShadows = false;
    }

    private static RectTransform Platno(string jmeno, Transform rodic, Vector2 velikost)
    {
        var obj = new GameObject(jmeno, typeof(RectTransform));
        obj.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)obj.transform;
        rect.SetParent(rodic, false);
        rect.sizeDelta = velikost;
        return rect;
    }

    // obrazek ve sve velikosti uprostred rodice
    public static RawImage Obrazek(string jmeno, RectTransform rodic, string cesta)
    {
        var obrazek = new GameObject(jmeno, typeof(RectTransform)).AddComponent<RawImage>();
        obrazek.rectTransform.SetParent(rodic, false);
        obrazek.raycastTarget = false;
        obrazek.texture = NactiObrazek(cesta);
        obrazek.enabled = obrazek.texture != null;
        if (obrazek.enabled)
            obrazek.rectTransform.sizeDelta = new Vector2(obrazek.texture.width, obrazek.texture.height);
        return obrazek;
    }

    public static TextMeshProUGUI Text(string jmeno, RectTransform rodic, Vector2 misto, Vector2 velikost,
        TMP_FontAsset pismo, float velikostPisma, Color barva)
    {
        var text = new GameObject(jmeno, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(rodic, false);
        text.rectTransform.anchoredPosition = misto;
        text.rectTransform.sizeDelta = velikost;
        if (pismo != null)
            text.font = pismo;
        text.color = barva;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.lineSpacing = -16f;
        // delsi text z Produkty.json se zmensi, aby se vesel na papir
        text.enableAutoSizing = true;
        text.fontSizeMax = velikostPisma;
        text.fontSizeMin = velikostPisma * 0.4f;
        return text;
    }

    private static Texture2D NactiObrazek(string cesta)
    {
        var textura = Resources.Load<Texture2D>(cesta);
        if (textura == null)
            Debug.LogWarning($"Obrazek {cesta} chybi v Resources.");
        return textura;
    }
}
