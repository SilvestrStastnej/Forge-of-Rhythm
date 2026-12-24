using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Efekt po zasahu noty: cislo s body, jiskry, zvuk a male zatreseni kamery.
// Cim lepsi zasah, tim vic jisker. Vytvari se cely v kodu, v editoru neni co zapojovat.
// Jiskry se kresli primo do canvasu, protoze Particle System by byl schovany za nim.
[RequireComponent(typeof(CanvasRenderer))]
public class EfektZasahu : MaskableGraphic
{
    private const float DobaCisla = 0.45f;      // jak dlouho je videt cislo
    private const float VelikostCisla = 150f;   // obrazek ma okraj, cislo je mensi nez hit circle
    private const float DobaTreseni = 0.12f;
    private const float SilaTreseni = 0.012f;   // v metrech
    private const float Gravitace = 900f;       // jednotky canvasu / s^2
    private const float Odpor = 3.5f;           // jak rychle se jiskry brzdi

    private struct Jiskra
    {
        public Vector2 pozice;
        public Vector2 rychlost;
        public float zivot;
        public float sirka;
        public Color barva;
    }

    private static readonly Dictionary<int, Sprite> cisla = new Dictionary<int, Sprite>();
    private static readonly Dictionary<int, AudioClip> zvuky = new Dictionary<int, AudioClip>();
    private static AudioSource zdrojZvuku;

    private Jiskra[] jiskry = new Jiskra[0];
    private float cas = 0f;
    private Image cislo;
    private Transform kamera;
    private Vector3 posunKamery = Vector3.zero;

    public static void Ukaz(int body, Transform rodic, Vector3 pozice, Camera kamera)
    {
        var obj = new GameObject("EfektZasahu", typeof(RectTransform));
        obj.transform.SetParent(rodic, false);
        obj.transform.position = pozice;
        // za ostatni noty, aby jiskry nezakryly tu, na kterou se ma kliknout
        obj.transform.SetAsFirstSibling();

        var efekt = obj.AddComponent<EfektZasahu>();
        efekt.raycastTarget = false;
        efekt.Spust(body, kamera);
        PrehrajZvuk(body);
    }

    private void Spust(int body, Camera cam)
    {
        if (body == 100 && cam != null)
            kamera = cam.transform;

        VytvorCislo(body);

        switch (body)
        {
            case 100:
                VytvorJiskry(34, 450f, 1050f, 0.22f, 0.42f, 9f,
                    new Color(1f, 0.97f, 0.80f), new Color(1f, 0.76f, 0.20f));
                break;
            case 50:
                VytvorJiskry(16, 300f, 700f, 0.18f, 0.32f, 8f,
                    new Color(1f, 0.72f, 0.32f), new Color(0.94f, 0.47f, 0.10f));
                break;
            case 25:
                VytvorJiskry(6, 200f, 420f, 0.15f, 0.25f, 7f,
                    new Color(0.92f, 0.42f, 0.27f), new Color(0.70f, 0.20f, 0.12f));
                break;
        }
    }

    private void VytvorCislo(int body)
    {
        Sprite sprite = Nacti(cisla, "Zasah/Cislo", body);
        if (sprite == null)
            return;

        var obj = new GameObject("Cislo", typeof(RectTransform));
        obj.transform.SetParent(transform, false);
        cislo = obj.AddComponent<Image>();
        cislo.sprite = sprite;
        cislo.raycastTarget = false;
        cislo.rectTransform.sizeDelta = new Vector2(VelikostCisla, VelikostCisla);
        cislo.rectTransform.localScale = Vector3.one * 1.35f;
    }

    private void VytvorJiskry(int pocet, float rychlostMin, float rychlostMax,
        float zivotMin, float zivotMax, float sirka, Color svetla, Color tmava)
    {
        jiskry = new Jiskra[pocet];
        for (int i = 0; i < pocet; i++)
        {
            // rovnomerne dokola s malou odchylkou, aby nikde nezustala dira
            float uhel = (i + Random.Range(-0.4f, 0.4f)) / pocet * Mathf.PI * 2f;
            var smer = new Vector2(Mathf.Cos(uhel), Mathf.Sin(uhel));
            jiskry[i] = new Jiskra
            {
                pozice = smer * 35f,
                // trochu nahoru, jako kdyz odletuji od kovadliny
                rychlost = smer * Random.Range(rychlostMin, rychlostMax) + Vector2.up * 120f,
                zivot = Random.Range(zivotMin, zivotMax),
                sirka = sirka * Random.Range(0.6f, 1f),
                barva = Color.Lerp(svetla, tmava, Random.value)
            };
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        cas += dt;

        for (int i = 0; i < jiskry.Length; i++)
        {
            jiskry[i].rychlost *= Mathf.Exp(-Odpor * dt);
            jiskry[i].rychlost += Vector2.down * (Gravitace * dt);
            jiskry[i].pozice += jiskry[i].rychlost * dt;
        }
        SetVerticesDirty();

        if (cislo != null)
        {
            // rychle naskoci a ke konci zmizi
            cislo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, cas / 0.08f);
            cislo.color = new Color(1f, 1f, 1f, Mathf.Clamp01((DobaCisla - cas) / 0.15f));
        }

        PosunKameru(cas < DobaTreseni
            ? (Vector3)(Random.insideUnitCircle * (SilaTreseni * (1f - cas / DobaTreseni)))
            : Vector3.zero);

        if (cas >= DobaCisla)
            Destroy(gameObject);
    }

    // posun se vzdy vrati zpatky, takze se dve zatreseni po sobe nesectou natrvalo
    private void PosunKameru(Vector3 novy)
    {
        if (kamera == null)
            return;
        kamera.position += novy - posunKamery;
        posunKamery = novy;
    }

    protected override void OnDisable()
    {
        PosunKameru(Vector3.zero);
        base.OnDisable();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        foreach (Jiskra j in jiskry)
        {
            float zbyva = 1f - cas / j.zivot;
            if (zbyva <= 0f)
                continue;

            // protahly kosoctverec ve smeru letu, zmensi se az tesne pred zhasnutim
            float velikost = Mathf.Sqrt(zbyva);
            Vector2 smer = j.rychlost.normalized;
            Vector2 bok = new Vector2(-smer.y, smer.x) * (j.sirka * 0.5f * velikost);
            float delka = Mathf.Clamp(j.rychlost.magnitude * 0.05f, 6f, 42f) * velikost;
            Color barva = j.barva;
            barva.a = Mathf.Clamp01(zbyva * 2.5f);
            Ctyruhelnik(vh, j.pozice + smer * (j.sirka * velikost), j.pozice + bok,
                j.pozice - smer * delka, j.pozice - bok, barva);
        }
    }

    private static void Ctyruhelnik(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color barva)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, barva, Vector2.zero);
        vh.AddVert(b, barva, Vector2.zero);
        vh.AddVert(c, barva, Vector2.zero);
        vh.AddVert(d, barva, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }

    private static T Nacti<T>(Dictionary<int, T> pamet, string cesta, int kolikBodu) where T : Object
    {
        if (!pamet.TryGetValue(kolikBodu, out T vec) || vec == null)
        {
            vec = Resources.Load<T>(cesta + kolikBodu);
            pamet[kolikBodu] = vec;
        }
        return vec;
    }

    private static void PrehrajZvuk(int kolikBodu)
    {
        if (kolikBodu == 0)
            return;

        AudioClip zvuk = Nacti(zvuky, "Zasah/Zvuk", kolikBodu);
        if (zvuk == null)
            return;

        if (zdrojZvuku == null)
        {
            zdrojZvuku = new GameObject("ZvukyZasahu").AddComponent<AudioSource>();
            zdrojZvuku.playOnAwake = false;
            zdrojZvuku.spatialBlend = 0f;
        }
        zdrojZvuku.PlayOneShot(zvuk, 0.45f);
    }
}
