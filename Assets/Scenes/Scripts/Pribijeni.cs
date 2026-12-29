using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Koupeny produkt si hrac sam pribije na dvorek (GDD 7.3). Po nakupu se obraz prenese na misto,
// kazde E zatluce jeden hrebik, pak kamera poodstoupi a vrati se do obchodu. Vec uz tam zustane.
// Vytvari se cele v kodu, v editoru neni co zapojovat. Kladivo je kopie toho, co lezi na kovadline.
public class Pribijeni : MonoBehaviour
{
    // Kam veci patri. x, y hrebiku jsou od stredu veci pri pohledu zepredu (x doprava), pred zvetsenim.
    // z je vyska hlavicky nad stenou: papir je zvlneny a hlavicka musi zustat pred nim, jinak neni videt.
    private class Misto
    {
        public Vector3 stred;
        public Vector3 normala;        // kam se vec diva
        public float velikost = 1f;
        public float velikostKladiva = 1f;
        public bool cedule;            // tezka: vic se zhoupne, dole neodstava a je oboustranna
        public Vector3[] hrebiky;
        public Vector3 kameraBlizko, cilBlizko;
        public Vector3 kameraDaleko, cilDaleko;
    }

    private static readonly Dictionary<string, Misto> mista = new Dictionary<string, Misto>
    {
        ["Plakat"] = new Misto // prkenna zastena, z cesty na zapade
        {
            stred = new Vector3(-10.66f, 5.75f, -16.75f), normala = Vector3.left,
            hrebiky = new[] { new Vector3(-0.62f, 0.8f, 0.045f), new Vector3(0.62f, 0.8f, 0.14f), new Vector3(-0.62f, -0.8f, 0.09f), new Vector3(0.62f, -0.8f, 0.058f) },
            kameraBlizko = new Vector3(-13.5f, 5.65f, -16.2f), cilBlizko = new Vector3(-10.6f, 5.55f, -16.75f),
            kameraDaleko = new Vector3(-19.5f, 4.6f, -10.5f), cilDaleko = new Vector3(-10.6f, 5.2f, -15f)
        },
        ["VetsiCedule"] = new Misto // konstrukce u cesty, stejne misto jako v GeometrieVesnice.cs
        {
            stred = new Vector3(1.45f, 7.35f, -21.23f), normala = new Vector3(-0.17f, 0f, 0.985f),
            velikost = 1.9f, velikostKladiva = 1.7f, cedule = true,
            hrebiky = new[] { new Vector3(-1.18f, 0.96f, 0.08f), new Vector3(1.18f, 0.96f, 0.08f), new Vector3(-0.62f, 0.96f, 0.08f), new Vector3(0.62f, 0.96f, 0.08f) },
            kameraBlizko = new Vector3(0.35f, 6.9f, -15.4f), cilBlizko = new Vector3(1.45f, 7.35f, -21.3f),
            kameraDaleko = new Vector3(-4.71f, 4.35f, -4.71f), cilDaleko = new Vector3(-4f, 4.55f, -15f)
        },
        ["Inzerat"] = new Misto // rohovy sloup kovarny vedle pultu
        {
            stred = new Vector3(-10f, 5.7f, -9.9f), normala = Vector3.forward,
            velikost = 0.56f, velikostKladiva = 0.6f,
            hrebiky = new[] { new Vector3(-0.62f, 0.92f, 0.022f), new Vector3(0.62f, 0.92f, 0.06f) },
            kameraBlizko = new Vector3(-9.45f, 5.75f, -8.05f), cilBlizko = new Vector3(-9.95f, 5.62f, -9.96f),
            kameraDaleko = new Vector3(-6.2f, 4.7f, -4.6f), cilDaleko = new Vector3(-8.2f, 4.9f, -11f)
        }
    };

    private const float DobaRazitka = 0.9f;  // nez se obraz prenese, hrac v obchode vidi razitko Koupeno
    private const float DobaZatmeni = 0.3f;
    private const float PrvniUder = 0.75f;   // driv vec jeste neni na miste
    private const float DobaSvihu = 0.22f;
    private const float DobaNaprahu = 0.07f; // cast svihu, kdy se kladivo jeste zveda
    private const float MeziUdery = 0.44f;   // kladivo se zvedne a presune k dalsimu hrebiku
    private const float Povesena = 0.55f;    // po prvnim hrebiku vec klesne a visi nakrivo
    private const float DobaSrovnani = 0.35f; // pak ji hrac zvedne rovne a teprve prilozi druhy hrebik
    private const float OdstupOd = 0.5f;     // po poslednim uderu
    private const float DobaOdstupu = 1.3f;
    private const float DobaPohledu = 0.8f;

    private const float DelkaKladiva = 1.071f; // od konce rukojeti do stredu hlavy
    private const float PulHlavy = 0.297f;     // od osy rukojeti k plosce, kterou se tluce
    private const float VyskaHlavicky = 0.02f;
    private const float CouhaHrebik = 0.21f;
    private const float VyskaListecku = -430f;

    private static readonly Color BarvaHrebiku = new Color32(62, 56, 51, 255);
    private static readonly Color BarvaHrebikuCedule = new Color32(158, 151, 142, 255); // na tmave tyci by tmave nebyly videt
    private static readonly Color BarvaPrachu = new Color32(200, 168, 120, 255);
    private static readonly Color Inkoust = new Color32(18, 10, 6, 255);

    // hrac prave neco pribiji (nebo se k tomu chysta), ostatni ovladani je vypnute
    public bool Bezi { get; private set; }

    private Camera kameraHrace;
    private Camera kamera;
    private Light lampa;
    private Light svetlo;
    private Transform kladivo;
    private RectTransform listek;
    private RawImage cerna;
    private GameObject platno;
    private Mesh tvarHrebiku;
    private Mesh tvarPrachu;
    private Material materialHrebiku;
    private Material materialHrebikuCedule;
    private Material materialPrachu;
    private readonly List<Material> materialy = new List<Material>();
    private readonly List<Transform> prach = new List<Transform>();

    private Misto misto;
    private Transform koren;  // stred mista, z = ven ze steny; zepredu je mistni x otocene doleva
    private Transform vec;
    private readonly List<Transform> hrebiky = new List<Transform>();
    private readonly List<float> udery = new List<float>(); // kdy ktery hrebik dostal ranu
    private float cas;
    private float svih;       // kdy zacal prave probihajici svih, zaporne = zadny
    private bool stisk;       // E zmacknute trochu driv, provede se, jakmile to jde

    public static Pribijeni Vytvor(Camera kameraHrace)
    {
        var pribijeni = new GameObject("Pribijeni").AddComponent<Pribijeni>();
        pribijeni.kameraHrace = kameraHrace;
        pribijeni.Postav();
        return pribijeni;
    }

    private void OnEnable()
    {
        Obchod.ProduktKoupen += Zacni;
        Controlz.HrebikZatlouct += Zatluc;
    }

    private void OnDisable()
    {
        Obchod.ProduktKoupen -= Zacni;
        Controlz.HrebikZatlouct -= Zatluc;
    }

    private void OnDestroy()
    {
        foreach (Material material in materialy)
            Destroy(material);
        Destroy(tvarHrebiku);
        Destroy(tvarPrachu);
    }

    private void Zacni(string produkt)
    {
        if (Bezi) return;

        if (!mista.TryGetValue(produkt, out Misto kam))
        {
            Debug.LogWarning($"Pribijeni: produkt {produkt} nema misto na dvorku.");
            return;
        }

        Bezi = true;
        StartCoroutine(Pribij(produkt, kam));
    }

    private void Zatluc()
    {
        stisk = true;
    }

    private IEnumerator Pribij(string produkt, Misto kam)
    {
        yield return new WaitForSeconds(DobaRazitka);
        platno.SetActive(true);
        listek.gameObject.SetActive(false);
        yield return Zatmi(0f, 1f);

        PripravVec(produkt, kam);
        PrepniKameru(true);
        listek.gameObject.SetActive(true);
        cas = 0f;
        svih = -1f;
        stisk = false;

        float konec = float.MaxValue;
        while (cas < konec)
        {
            Tluc();
            Umisti();
            if (konec == float.MaxValue && udery.Count == misto.hrebiky.Length)
                konec = cas + OdstupOd + DobaOdstupu + DobaPohledu;

            float zatmeni = Mathf.Max(1f - cas / DobaZatmeni, 1f - (konec - cas) / DobaZatmeni);
            cerna.color = new Color(0f, 0f, 0f, Mathf.Clamp01(zatmeni));
            yield return null;
            cas += Time.deltaTime;
        }

        Uklid();
        PrepniKameru(false);
        listek.gameObject.SetActive(false);
        yield return Zatmi(1f, 0f);
        platno.SetActive(false);
        Bezi = false;
    }

    private IEnumerator Zatmi(float od, float po)
    {
        for (float t = 0f; t < DobaZatmeni; t += Time.deltaTime)
        {
            cerna.color = new Color(0f, 0f, 0f, Mathf.Lerp(od, po, t / DobaZatmeni));
            yield return null;
        }
        cerna.color = new Color(0f, 0f, 0f, po);
    }

    private void PrepniKameru(bool sem)
    {
        // jen kamera, ne cely objekt: je na nem i AudioListener
        kameraHrace.enabled = !sem;
        kamera.gameObject.SetActive(sem);
    }

    private float PosledniUder => udery.Count > 0 ? udery[udery.Count - 1] : -10f;

    // o co je pauza po prvnim hrebiku delsi, nez se vec zhoupne a srovna
    private float Cekani => udery.Count == 1 ? Povesena + DobaSrovnani - 0.3f : 0f;

    private void Tluc()
    {
        bool zbyva = udery.Count < misto.hrebiky.Length;
        float pripraveno = udery.Count == 0 ? PrvniUder : PosledniUder + Cekani + MeziUdery;
        if (stisk && zbyva && svih < 0f && cas >= pripraveno)
        {
            stisk = false;
            svih = cas;
        }

        if (svih >= 0f && cas >= svih + DobaSvihu)
        {
            svih = -1f;
            udery.Add(cas);
        }
    }

    private void Umisti()
    {
        UmistiVec();
        UmistiHrebiky();
        UmistiKladivo();
        UmistiPrach();
        UmistiKameru();

        // listek vyjede zespodu a po poslednim uderu zase zmizi
        float videt = Plynule((cas - 0.45f) / 0.25f);
        if (udery.Count == misto.hrebiky.Length)
            videt *= 1f - Plynule((cas - PosledniUder - 0.05f) / 0.25f);
        listek.anchoredPosition = new Vector2(0f, VyskaListecku - 260f * (1f - videt));
    }

    // Prijede zespodu. Nakrivo je jen chvili po prvnim hrebiku: klesne, zhoupne se na nem a hrac ji zase srovna.
    // Dalsi hrebiky uz jdou do rovne a prilozene veci, at kazdy opravdu projde papirem nebo ceduli.
    private void UmistiVec()
    {
        float prijezd = 1f - Plynule((cas - 0.1f) / 0.55f);
        int hotovo = udery.Count;

        float naklon = 0f;
        if (hotovo == 1)
        {
            float t = cas - udery[0];
            float klesnuti = 1f - Mathf.Exp(-t * 7f) * Mathf.Cos(t * 13f);
            naklon = (misto.cedule ? -0.2f : -0.28f) * klesnuti * (1f - Plynule((t - Povesena) / DobaSrovnani));
        }

        // papir dole trochu odstava, spodni rohy se pred pribitim pritisknou
        float odstava = 0f;
        if (!misto.cedule)
        {
            odstava = 0.05f + 0.02f * Mathf.Sin(cas * 3f);
            if (misto.hrebiky.Length > 2 && hotovo >= 2)
                odstava *= 1f - Plynule((cas - udery[1]) / 0.25f);
        }

        PolozVec(naklon + prijezd * 0.25f, odstava, prijezd);
    }

    // otaci se kolem prvniho hrebiku; uhly jsou v radianech
    private void PolozVec(float naklon, float odstava, float prijezd)
    {
        Vector3 zaves = Bod(misto.hrebiky[0], 0f);
        Quaternion otoceni = Quaternion.Euler(0f, 0f, -naklon * Mathf.Rad2Deg) * Quaternion.Euler(-odstava * Mathf.Rad2Deg, 0f, 0f);
        vec.localRotation = otoceni;
        vec.localPosition = zaves + new Vector3(0f, 0f, prijezd * 0.9f) + otoceni * (new Vector3(0f, -prijezd * 2.4f, 0f) - zaves);
    }

    // misto na veci (zepredu x doprava) do souradnic korene
    private Vector3 Bod(Vector2 naVeci, float pred)
    {
        return new Vector3(-naVeci.x * misto.velikost, naVeci.y * misto.velikost, pred);
    }

    private void UmistiHrebiky()
    {
        for (int i = 0; i < hrebiky.Count; i++)
        {
            bool zatluceny = i < udery.Count;
            float drzeny = i == 0 ? 0.65f : PosledniUder + Cekani + 0.3f; // dalsi hrebik hrac prilozi, az je vec rovne a kladivo u nej
            hrebiky[i].gameObject.SetActive(zatluceny || (i == udery.Count && cas >= drzeny));

            float hloubka = zatluceny ? Mathf.Clamp01((cas - udery[i]) / 0.04f) : 0f;
            PolozHrebik(i, hloubka);
        }
    }

    private void PolozHrebik(int i, float zatluceni)
    {
        hrebiky[i].localPosition = Bod(misto.hrebiky[i], misto.hrebiky[i].z + CouhaHrebik * misto.velikostKladiva * (1f - zatluceni));
    }

    // rukojet miri zprava zdola, hlava kolmo do steny
    private void UmistiKladivo()
    {
        int posledni = misto.hrebiky.Length - 1;
        int i = Mathf.Min(udery.Count, posledni);
        bool dotluceno = udery.Count > posledni;
        float odUderu = cas - PosledniUder;

        Vector3 naVeci = misto.hrebiky[i];
        if (i > 0 && !dotluceno)
            naVeci = Vector3.Lerp(misto.hrebiky[i - 1], naVeci, Plynule((odUderu - Cekani - 0.12f) / 0.3f));

        // 0 = hlava na hrebiku, 1 = naprazeno
        float zdvih = 0.75f * Plynule((odUderu - 0.03f) / 0.22f);
        if (svih >= 0f)
        {
            float t = cas - svih;
            float w = Mathf.Clamp01((t - DobaNaprahu) / (DobaSvihu - DobaNaprahu));
            zdvih = t < DobaNaprahu ? Mathf.Lerp(0.75f, 1f, t / DobaNaprahu) : 1f - w * w * w;
        }

        float pryc = dotluceno ? Plynule((odUderu - 0.15f) / 0.35f) : 1f - Plynule((cas - 0.35f) / 0.4f);
        kladivo.gameObject.SetActive(pryc < 0.99f);

        float s = misto.velikostKladiva;
        Vector3 rukojet = new Vector3(0.55f, 0.835f, 0f).normalized;
        float uhel = zdvih * 0.8f;
        kladivo.localScale = Vector3.one * s;
        kladivo.localRotation = Quaternion.LookRotation(
            Vector3.forward * Mathf.Cos(uhel) - rukojet * Mathf.Sin(uhel),
            rukojet * Mathf.Cos(uhel) + Vector3.forward * Mathf.Sin(uhel));
        kladivo.localPosition = Bod(naVeci, naVeci.z + VyskaHlavicky * s + PulHlavy * s) - rukojet * (DelkaKladiva * s)
            + new Vector3(-0.5f, -2.6f, 0.9f) * pryc;
    }

    private void UmistiPrach()
    {
        float t = cas - PosledniUder;
        bool leti = udery.Count > 0 && t < 0.4f;
        for (int i = 0; i < prach.Count; i++)
        {
            prach[i].gameObject.SetActive(leti);
            if (!leti) continue;

            float uhel = i * 2.4f, rychlost = (0.4f + i * 37 % 10 / 14f) * 1.6f;
            prach[i].localPosition = Bod(misto.hrebiky[udery.Count - 1], misto.hrebiky[udery.Count - 1].z + 0.1f + t * 0.6f)
                + new Vector3(Mathf.Cos(uhel) * rychlost * t, Mathf.Sin(uhel) * rychlost * t - t * t * 2f, 0f);
            prach[i].localScale = Vector3.one * (1f - t / 0.4f);
        }
    }

    private void UmistiKameru()
    {
        float odstup = udery.Count == misto.hrebiky.Length ? Plynule((cas - PosledniUder - OdstupOd) / DobaOdstupu) : 0f;
        float otres = 0f;
        foreach (float uder in udery)
            otres += Mathf.Exp(-(cas - uder) * 16f) * Mathf.Sin((cas - uder) * 70f) * 0.022f;

        Vector3 odkud = Vector3.Lerp(misto.kameraBlizko, misto.kameraDaleko, odstup) + Vector3.up * otres;
        Vector3 kam = Vector3.Lerp(misto.cilBlizko, misto.cilDaleko, odstup);
        kamera.transform.SetPositionAndRotation(odkud,
            Quaternion.LookRotation(kam - odkud, Vector3.up) * Quaternion.Euler(0f, 0f, otres * 0.15f * Mathf.Rad2Deg));
    }

    private static float Plynule(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // --- stavba ---

    private void PripravVec(string produkt, Misto kam)
    {
        misto = kam;
        udery.Clear();
        hrebiky.Clear();

        koren = new GameObject("Pribito" + produkt).transform;
        koren.SetParent(transform, false);
        koren.SetPositionAndRotation(misto.stred, Quaternion.LookRotation(misto.normala, Vector3.up));

        vec = new GameObject("Vec").transform;
        vec.SetParent(koren, false);
        bool papir = produkt == "Plakat"; // ma potrhane okraje
        Obchod.Tvar(produkt, vec, papir, materialy, out _).localScale = Vector3.one * misto.velikost;
        if (misto.cedule)
        {
            // druha strana pro ty, kdo prichazeji z vesnice
            Transform zezadu = Obchod.Tvar(produkt, vec, papir, materialy, out _);
            zezadu.localScale = Vector3.one * misto.velikost;
            zezadu.localPosition = new Vector3(0f, 0f, -0.2f);
            zezadu.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        for (int i = 0; i < misto.hrebiky.Length; i++)
        {
            Transform hrebik = Dilek("Hrebik", koren, tvarHrebiku, misto.cedule ? materialHrebikuCedule : materialHrebiku);
            hrebik.localScale = Vector3.one * misto.velikostKladiva;
            hrebiky.Add(hrebik);
        }

        kladivo.SetParent(koren, false);
        foreach (Transform zrnko in prach)
            zrnko.SetParent(koren, false);

        // u veci je tma, hrac si sviti
        lampa.transform.position = Vector3.Lerp(misto.kameraBlizko, misto.stred, 0.35f) + Vector3.up * 0.8f;
        svetlo.transform.position = misto.kameraBlizko;
        lampa.gameObject.SetActive(true);
        svetlo.gameObject.SetActive(true);
    }

    // vec s hrebiky zustane, zbytek se schova na priste
    private void Uklid()
    {
        PolozVec(0f, !misto.cedule && misto.hrebiky.Length == 2 ? 0.05f : 0f, 0f);
        for (int i = 0; i < hrebiky.Count; i++)
            PolozHrebik(i, 1f);

        kladivo.SetParent(transform, false);
        kladivo.gameObject.SetActive(false);
        foreach (Transform zrnko in prach)
        {
            zrnko.SetParent(transform, false);
            zrnko.gameObject.SetActive(false);
        }
        lampa.gameObject.SetActive(false);
        svetlo.gameObject.SetActive(false);
    }

    private void Postav()
    {
        kamera = new GameObject("KameraPribijeni").AddComponent<Camera>();
        kamera.transform.SetParent(transform, false);
        kamera.CopyFrom(kameraHrace);
        kamera.GetUniversalAdditionalCameraData().renderPostProcessing =
            kameraHrace.GetUniversalAdditionalCameraData().renderPostProcessing;
        kamera.gameObject.SetActive(false);

        lampa = Svetlo("Lampa", new Color32(255, 217, 160, 255), 2.2f, 7f);
        svetlo = Svetlo("Svetlo", new Color32(255, 192, 128, 255), 8f, 16f);

        materialHrebiku = BarevnyMaterial(BarvaHrebiku);
        materialHrebikuCedule = BarevnyMaterial(BarvaHrebikuCedule);
        materialPrachu = BarevnyMaterial(BarvaPrachu);
        tvarHrebiku = Vysoustruz("Hrebik", new Vector2(0f, -0.3f), new Vector2(0.01f, -0.28f), new Vector2(0.016f, -0.01f),
            new Vector2(0.05f, 0f), new Vector2(0.042f, 0.014f), new Vector2(0f, 0.02f));
        tvarPrachu = Vysoustruz("Prach", new Vector2(0.03f, 0f), new Vector2(0f, 0.004f));
        for (int i = 0; i < 14; i++)
        {
            Transform zrnko = Dilek("Prach", transform, tvarPrachu, materialPrachu);
            zrnko.gameObject.SetActive(false);
            prach.Add(zrnko);
        }

        kladivo = PostavKladivo();
        PostavPlatno();
    }

    // Kopie kladiva z kovadliny. Pocatek ma na konci rukojeti, rukojet jde nahoru (y), hlava dopredu (z).
    private Transform PostavKladivo()
    {
        var nove = new GameObject("Kladivo").transform;
        nove.SetParent(transform, false);
        nove.gameObject.SetActive(false);

        GameObject vzor = GameObject.Find("Hamma");
        if (vzor == null)
        {
            Debug.LogWarning("Pribijeni: ve scene neni kladivo Hamma, hrebiky se zatlucou bez nej.");
            return nove;
        }

        var model = new GameObject("Model").transform;
        model.SetParent(nove, false);
        var rukojet = new Bounds();
        var hlava = new Bounds();
        foreach (MeshFilter cast in vzor.GetComponentsInChildren<MeshFilter>())
        {
            Matrix4x4 vKladivu = vzor.transform.worldToLocalMatrix * cast.transform.localToWorldMatrix;
            Transform kopie = Dilek(cast.name, model, cast.sharedMesh, cast.GetComponent<MeshRenderer>().sharedMaterial);
            kopie.localPosition = vKladivu.GetPosition();
            kopie.localRotation = vKladivu.rotation;
            kopie.localScale = vKladivu.lossyScale;

            if (cast.name == "Hlaven")
                hlava = Obal(cast.sharedMesh.bounds, vKladivu);
            else
                rukojet = Obal(cast.sharedMesh.bounds, vKladivu);
        }

        float delka = hlava.center.y - rukojet.min.y;
        if (delka <= 0f)
        {
            Debug.LogWarning("Pribijeni: model kladiva ma jine casti, nez se cekalo.");
            return nove;
        }

        float meritko = DelkaKladiva / delka;
        model.localScale = Vector3.one * meritko;
        model.localPosition = new Vector3(-hlava.center.x, -rukojet.min.y, -hlava.center.z) * meritko;
        return nove;
    }

    private static Bounds Obal(Bounds puvodni, Matrix4x4 matice)
    {
        var obal = new Bounds(matice.MultiplyPoint3x4(puvodni.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            var roh = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
            obal.Encapsulate(matice.MultiplyPoint3x4(puvodni.center + Vector3.Scale(puvodni.extents, roh)));
        }
        return obal;
    }

    private Light Svetlo(string jmeno, Color barva, float sila, float dosah)
    {
        var nove = new GameObject(jmeno).AddComponent<Light>();
        nove.transform.SetParent(transform, false);
        nove.type = LightType.Point;
        nove.color = barva;
        nove.intensity = sila;
        nove.range = dosah;
        nove.shadows = LightShadows.None;
        nove.gameObject.SetActive(false);
        return nove;
    }

    private Material BarevnyMaterial(Color barva)
    {
        var material = new Material(Resources.Load<Material>("Obchod/MaterialVeci"));
        material.SetColor("_BaseColor", barva);
        materialy.Add(material);
        return material;
    }

    private static Transform Dilek(string jmeno, Transform rodic, Mesh tvar, Material material)
    {
        var obj = new GameObject(jmeno);
        obj.transform.SetParent(rodic, false);
        obj.AddComponent<MeshFilter>().sharedMesh = tvar;
        var kresleni = obj.AddComponent<MeshRenderer>();
        kresleni.sharedMaterial = material;
        kresleni.shadowCastingMode = ShadowCastingMode.Off;
        return obj.transform;
    }

    // kulaty tvar kolem osy z z bodu (polomer, z) od spicky k hlavicce
    private static Mesh Vysoustruz(string jmeno, params Vector2[] obrys)
    {
        const int hran = 10;
        var body = new List<Vector3>();
        var trojuhelniky = new List<int>();
        foreach (Vector2 o in obrys)
            for (int i = 0; i < hran; i++)
            {
                float uhel = i * 2f * Mathf.PI / hran;
                body.Add(new Vector3(Mathf.Cos(uhel) * o.x, Mathf.Sin(uhel) * o.x, o.y));
            }

        for (int k = 0; k < obrys.Length - 1; k++)
            for (int i = 0; i < hran; i++)
            {
                int a = k * hran + i, b = k * hran + (i + 1) % hran;
                trojuhelniky.AddRange(new[] { a, b, b + hran, a, b + hran, a + hran });
            }

        var mesh = new Mesh { name = jmeno };
        mesh.SetVertices(body);
        mesh.SetTriangles(trojuhelniky, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // zatmeni a listek "E. Zatlouct" pres obraz
    private void PostavPlatno()
    {
        platno = new GameObject("Platno", typeof(RectTransform));
        platno.transform.SetParent(transform, false);
        var canvas = platno.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var meritko = platno.AddComponent<CanvasScaler>();
        meritko.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        meritko.referenceResolution = new Vector2(1920f, 1080f);
        meritko.matchWidthOrHeight = 1f;

        var rodic = (RectTransform)platno.transform;
        listek = Obchod.Obrazek("Listek", rodic, "Obchod/Listek").rectTransform;
        Obchod.Text("Text", listek, new Vector2(0f, 4f), new Vector2(500f, 100f), PismoHry.Text, 66f, Inkoust).text = "E. Zatlouct";

        cerna = new GameObject("Cerna", typeof(RectTransform)).AddComponent<RawImage>();
        cerna.rectTransform.SetParent(rodic, false);
        cerna.rectTransform.anchorMin = Vector2.zero;
        cerna.rectTransform.anchorMax = Vector2.one;
        cerna.rectTransform.sizeDelta = Vector2.zero;
        cerna.raycastTarget = false;
        platno.SetActive(false);
    }
}
