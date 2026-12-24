using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Efekt po zasahu noty: cislo s body, jiskry, zvuk a male zatreseni kamery.
// Cim lepsi zasah, tim vic jisker. Vytvari se cely v kodu, v editoru neni co zapojovat.
// Jiskry jsou obycejne UI obrazky v canvasu, stejne jako cislo. Particle System by byl
// schovany za canvasem.
public class EfektZasahu : MonoBehaviour
{
    private const float DobaCisla = 0.55f;      // jak dlouho je videt cislo
    private const float VelikostCisla = 150f;   // obrazek ma okraj, cislo je mensi nez hit circle
    private const float DobaTreseni = 0.12f;
    private const float SilaTreseni = 0.012f;   // v metrech
    private const float Gravitace = 900f;       // jednotky canvasu / s^2
    private const float Odpor = 3.5f;           // jak rychle se jiskry brzdi

    private struct Jiskra
    {
        public Image obrazek;
        public Vector2 pozice;
        public Vector2 rychlost;
        public float zivot;
        public float sirka;
        public Color barva;
    }

    private static readonly Dictionary<int, Sprite> cisla = new Dictionary<int, Sprite>();
    private static readonly Dictionary<int, AudioClip> zvuky = new Dictionary<int, AudioClip>();
    private static Sprite spriteJiskry;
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
        efekt.Spust(body, kamera);
        PrehrajZvuk(body);

        // ladici vypis: podle nej je videt, ze efekt opravdu bezi
        Debug.Log($"EfektZasahu: {body} bodu, jisker {efekt.jiskry.Length}, cislo {(efekt.cislo != null ? "ano" : "CHYBI")}");
    }

    private void Spust(int body, Camera cam)
    {
        if (body == 100 && cam != null)
            kamera = cam.transform;

        switch (body)
        {
            case 100:
                VytvorJiskry(34, 450f, 1050f, 0.30f, 0.52f, 12f,
                    new Color(1f, 0.97f, 0.80f), new Color(1f, 0.76f, 0.20f));
                break;
            case 50:
                VytvorJiskry(16, 300f, 700f, 0.24f, 0.40f, 10f,
                    new Color(1f, 0.72f, 0.32f), new Color(0.94f, 0.47f, 0.10f));
                break;
            case 25:
                VytvorJiskry(6, 200f, 420f, 0.20f, 0.30f, 8f,
                    new Color(0.92f, 0.42f, 0.27f), new Color(0.70f, 0.20f, 0.12f));
                break;
        }

        VytvorCislo(body); // az po jiskrach, aby bylo nad nimi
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
        if (spriteJiskry == null)
            spriteJiskry = Resources.Load<Sprite>("Zasah/Jiskra"); // kdyz chybi, je jiskra obdelnik

        jiskry = new Jiskra[pocet];
        for (int i = 0; i < pocet; i++)
        {
            // rovnomerne dokola s malou odchylkou, aby nikde nezustala dira
            float uhel = (i + Random.Range(-0.4f, 0.4f)) / pocet * Mathf.PI * 2f;
            var smer = new Vector2(Mathf.Cos(uhel), Mathf.Sin(uhel));

            var obj = new GameObject("Jiskra", typeof(RectTransform));
            obj.transform.SetParent(transform, false);
            var obrazek = obj.AddComponent<Image>();
            obrazek.sprite = spriteJiskry;
            obrazek.raycastTarget = false;

            jiskry[i] = new Jiskra
            {
                obrazek = obrazek,
                pozice = smer * 35f,
                // trochu nahoru, jako kdyz odletuji od kovadliny
                rychlost = smer * Random.Range(rychlostMin, rychlostMax) + Vector2.up * 120f,
                zivot = Random.Range(zivotMin, zivotMax),
                sirka = sirka * Random.Range(0.6f, 1f),
                barva = Color.Lerp(svetla, tmava, Random.value)
            };
            NakresliJiskru(jiskry[i]);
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
            NakresliJiskru(jiskry[i]);
        }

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

    private void OnDisable()
    {
        PosunKameru(Vector3.zero);
    }

    private void NakresliJiskru(Jiskra j)
    {
        float zbyva = Mathf.Clamp01(1f - cas / j.zivot);

        // protahly obrazek ve smeru letu, zmensi se az tesne pred zhasnutim
        float velikost = Mathf.Sqrt(zbyva);
        float delka = Mathf.Clamp(j.rychlost.magnitude * 0.06f, 14f, 55f) * velikost;
        RectTransform rect = j.obrazek.rectTransform;
        rect.anchoredPosition = j.pozice;
        rect.sizeDelta = new Vector2(delka, j.sirka * velikost);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(j.rychlost.y, j.rychlost.x) * Mathf.Rad2Deg);

        Color barva = j.barva;
        barva.a = Mathf.Clamp01(zbyva * 2.5f);
        j.obrazek.color = barva;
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
