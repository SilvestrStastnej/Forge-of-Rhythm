using UnityEngine;

// Pero, ktere vypadlo Drevovi. Pada pomalu, houpe se ze strany na stranu a preklapi se jako papir.
// Neni soucasti postavy, takze se s ni neotaci a dopadne, i kdyz uz zakaznik odesel (GDD 4.1).
public class Pero : MonoBehaviour
{
    private const float Zem = 0f;           // tady uz ho hrac pres pult nevidi
    private const float DobaObjeveni = 0.15f;
    private const float Odpor = 4f;         // jak rychle vzduch zastavi vyhozene pero
    private const float Rozjezd = 3f;       // jak rychle se ustali rychlost padu

    private SpriteRenderer kresba;
    private Vector3 start;
    private Vector2 vyhozeni;
    private float cas;

    private float padani;       // jednotky za sekundu
    private float rozhoupani;   // jak daleko do strany
    private float tempo;        // jak rychle se houpe
    private float posunHoupani;
    private float posunPreklopeni;
    private float natoceni;     // stupne
    private float otaceni;      // stupne za sekundu

    // vyhozeni = rychlost do strany a nahoru, kterou pero dostane pri utrzeni
    public static void Pust(Sprite obrazek, Material material, Vector3 misto, Vector2 vyhozeni, float delka, bool vpredu)
    {
        if (obrazek == null) return;

        var objekt = new GameObject("Pero");
        objekt.transform.position = misto;
        objekt.transform.localScale = new Vector3(delka, delka, delka);

        var pero = objekt.AddComponent<Pero>();
        pero.kresba = objekt.AddComponent<SpriteRenderer>();
        pero.kresba.sprite = obrazek;
        pero.kresba.sharedMaterial = material;
        pero.kresba.sortingOrder = vpredu ? 0 : -1; // -1 = vzdycky za zakaznikem, 0 = podle vzdalenosti
        pero.start = misto;
        pero.vyhozeni = vyhozeni;
        pero.padani = Random.Range(0.95f, 1.3f);
        pero.rozhoupani = Random.Range(0.4f, 0.8f);
        pero.tempo = Random.Range(2.1f, 2.9f);
        pero.posunHoupani = Random.Range(0f, 2f * Mathf.PI);
        pero.posunPreklopeni = Random.Range(0f, 2f * Mathf.PI);
        pero.natoceni = Random.Range(0f, 360f);
        pero.otaceni = Random.Range(-25f, 25f);
        pero.Postav();
    }

    private void Update()
    {
        cas += Time.deltaTime;
        Postav();
        if (transform.position.y < Zem) Destroy(gameObject);
    }

    private void Postav()
    {
        float houpani = tempo * cas + posunHoupani;
        float sila = Mathf.Clamp01(cas / 0.8f); // houpat se zacne postupne, aby na zacatku neposkocilo
        float let = (1f - Mathf.Exp(-Odpor * cas)) / Odpor;
        float pad = padani * (cas - (1f - Mathf.Exp(-Rozjezd * cas)) / Rozjezd);

        transform.position = start + new Vector3(
            vyhozeni.x * let + rozhoupani * sila * Mathf.Sin(houpani),
            vyhozeni.y * let - pad - 0.12f * sila * Mathf.Cos(2f * houpani),
            0f);

        // preklopeni kolem delky a do hloubky, pak natoceni v obrazku
        transform.rotation = Quaternion.Euler(
                55f * Mathf.Sin(houpani * 0.5f + posunPreklopeni),
                30f * Mathf.Sin(houpani * 0.7f), 0f)
            * Quaternion.Euler(0f, 0f, natoceni + otaceni * cas + 26f * sila * Mathf.Cos(houpani) + 45f * vyhozeni.x * let);

        kresba.color = new Color(1f, 1f, 1f, Mathf.Clamp01(cas / DobaObjeveni));
    }
}
