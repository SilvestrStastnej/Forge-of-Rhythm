using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

// Stredoveke pismo pro vsechny texty ve hre. Po nacteni sceny vymeni vychozi pismo TMP,
// v editoru neni co zapojovat (v editoru mimo Play je proto videt porad puvodni pismo).
// Bezne texty maji Fondamento (dobre se cte), tucne nadpisy NewRocker, stejne jako
// cisla po zasahu (obrazky Zasah/Cislo). Obe pisma maji ceske znaky, licence OFL.
public static class PismoHry
{
    private const float ZvetseniTextu = 1.1f;    // Fondamento ma mensi mala pismena nez puvodni pismo
    private const float RadkovaniTextu = -20f;   // a vetsi mezery mezi radky (setiny velikosti pisma)

    private const string Znaky =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
        "ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽáčďéěíňóřšťúůýž .,:;!?%*+-/()";

    private static TMP_FontAsset pismoTextu;
    private static TMP_FontAsset pismoNadpisu;

    // pro texty vytvorene v kodu az po nacteni sceny (ty se nevymeni samy)
    public static TMP_FontAsset Text => pismoTextu;
    public static TMP_FontAsset Nadpis => pismoNadpisu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Priprav()
    {
        // projekt ma vypnuty domain reload, static hodnoty zustavaji z minuleho spusteni
        pismoTextu = VytvorPismo("Pismo/Fondamento");
        pismoNadpisu = VytvorPismo("Pismo/NewRocker");

        SceneManager.sceneLoaded -= PoNacteniSceny;
        SceneManager.sceneLoaded += PoNacteniSceny;
    }

    // prvni scena: pri vypnutem scene reload nemusi sceneLoaded prijit
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void PrvniScena()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
            VymenPismo(SceneManager.GetSceneAt(i));
    }

    private static void PoNacteniSceny(Scene scena, LoadSceneMode mod)
    {
        VymenPismo(scena);
    }

    private static void VymenPismo(Scene scena)
    {
        if (!scena.isLoaded)
            return;

        foreach (GameObject koren in scena.GetRootGameObjects())
            foreach (TMP_Text text in koren.GetComponentsInChildren<TMP_Text>(true))
                VymenPismo(text);
    }

    private static void VymenPismo(TMP_Text text)
    {
        // jen texty s vychozim pismem: co uz je vymenene nebo ma vlastni pismo, zustane
        if (text.font != TMP_Settings.defaultFontAsset)
            return;

        bool nadpis = (text.fontStyle & FontStyles.Bold) != 0;
        TMP_FontAsset pismo = nadpis ? pismoNadpisu : pismoTextu;
        if (pismo == null)
            return;

        text.font = pismo;
        if (nadpis)
        {
            text.fontStyle &= ~FontStyles.Bold; // NewRocker je tucny sam o sobe
        }
        else
        {
            text.fontSize *= ZvetseniTextu;
            text.lineSpacing += RadkovaniTextu;
        }
    }

    private static TMP_FontAsset VytvorPismo(string cesta)
    {
        Font zdroj = Resources.Load<Font>(cesta);
        if (zdroj == null)
        {
            Debug.LogWarning($"Pismo {cesta} chybi v Resources, zustava puvodni.");
            return null;
        }

        TMP_FontAsset pismo = TMP_FontAsset.CreateFontAsset(
            zdroj, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048);
        if (pismo == null)
            return null;

        pismo.name = zdroj.name;
        // znak, ktery pismo nema, se vezme z puvodniho
        pismo.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
        // znaky dopredu, aby se nekreslily az behem hry
        pismo.TryAddCharacters(Znaky);
        return pismo;
    }
}
