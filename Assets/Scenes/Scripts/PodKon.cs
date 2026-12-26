using UnityEngine;

public class PodKon : Character
{
    // knot svicky na obrazku PodKon.png, v jednotkach od stredu obrazku
    private static readonly Vector3 Knot = new Vector3(-1.435f, 3.975f, 0f);
    private const float RychlostPlamene = 5f;

    private Transform plamen;

    protected override void Awake()
    {
        base.Awake();
        VytvorPlamen();
    }

    // Plamen neni soucasti PodKon.png, je to samostatny obrazek, aby se mohl hybat.
    private void VytvorPlamen()
    {
        var obrazek = Resources.Load<Sprite>("Zakaznici/Plamen");
        if (obrazek == null)
        {
            Debug.LogWarning("Obrazek Zakaznici/Plamen chybi v Resources.");
            return;
        }

        var telo = GetComponent<SpriteRenderer>();
        var objekt = new GameObject("Plamen");
        plamen = objekt.transform;
        plamen.SetParent(transform, false);
        plamen.localPosition = Knot;

        var kresba = objekt.AddComponent<SpriteRenderer>();
        kresba.sprite = obrazek;
        kresba.sharedMaterial = telo.sharedMaterial;
        kresba.sortingLayerID = telo.sortingLayerID;
        kresba.sortingOrder = telo.sortingOrder;
    }

    // Plamen se kyve a meni vysku, barva zustava stejna.
    private void Update()
    {
        if (plamen == null) return;

        float cas = Time.time * RychlostPlamene;
        float naklon = (Mathf.PerlinNoise(cas * 0.5f, 0f) - 0.5f) * 24f;
        float vyska = 0.8f + Mathf.PerlinNoise(cas, 10f) * 0.45f;
        float sirka = 1.15f - (vyska - 0.8f) * 0.5f;

        plamen.localRotation = Quaternion.Euler(0f, 0f, naklon);
        plamen.localScale = new Vector3(sirka, vyska, 1f);
    }
}
