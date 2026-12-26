using System.Collections;
using UnityEngine;

// Rytir nemluvi: na nastence ma jen obrazek mece a v Text.json prazdne pozadavky.
public class Armor : Character
{
    private AudioSource zdrojZvuku;
    private AudioClip dupnuti;

    protected override void Awake()
    {
        base.Awake();
        dupnuti = Resources.Load<AudioClip>("Zakaznici/Dupnuti");
        zdrojZvuku = gameObject.AddComponent<AudioSource>();
        zdrojZvuku.playOnAwake = false;
        zdrojZvuku.spatialBlend = 0f;
    }

    // Mlci. Obrazek mece se na nastence vynori sam.
    protected override IEnumerator Mluv(bool pozdrav)
    {
        if (!pozdrav) yield break;

        for (float cas = 0f; cas < 1.2f; cas += Time.deltaTime)
        {
            charManager.Nastenka.OdkryjObrazek(cas / 1.2f);
            yield return null;
        }
    }

    // Tezke kroky: pomalu zvedne nohu, dopadne a chvili stoji.
    protected override ChuzeZakaznika VytvorChuzi() => new ChuzeZakaznika
    {
        Kroky = 4,
        PrvniKrok = 0.34f, // dopadne az pred liskami, at nestoji napul v kerich
        DelkaKroku = 0.95f,
        PodilPohybu = 0.6f,
        Vyska = 0.4f,
        Naklon = 2.5f,
        Stlaceni = 0.035f,
        Chodidla = 4.15f,
        Dopad = Dupni
    };

    // Cim bliz k pultu, tim silnejsi rana. Pri odchodu naopak slabne.
    private void Dupni(float cesta)
    {
        float blizkost = Odchazi ? 1f - cesta : cesta;
        OtresKamery.Zatres(Mathf.Lerp(0.04f, 0.15f, blizkost));
        if (dupnuti != null)
            zdrojZvuku.PlayOneShot(dupnuti, Mathf.Lerp(0.35f, 0.9f, blizkost));
    }
}
