using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Postavi ve scene dvorek kolem mista pro zakaznika (GDD 7.1): prkennou zastenu, plot,
// zem s travou a kvetinami, stromy, sudy, kolo, naradi, pochoden, cestu do vesnice, hrad na kopci
// konstrukci na ceduli a okoli: hustsi les, kopce s vesnickami a vlci nory. Zakaznikum posune misto, odkud prichazeji, za kere u cesty.
// Vznikne objekt "Dvorek", ktery se da normalne posouvat a upravovat.
// Nove spusteni ho postavi cely znovu, rucni upravy uvnitr se tim ztrati.
public static class StavbaDvorku
{
    private const string Jmeno = "Dvorek";
    private const string SlozkaMaterialu = "Assets/Scenes/Materials/Dvorek";
    private const string Pochoden = "Assets/Scenes/Prefabs/Torch1.prefab";
    private const string Zdivo = "Assets/Scenes/Materials/Wall/castle_wall_varriation_diff_1k.jpg";
    private const string SlozkaModelu = "Assets/Scenes/models/Dvorek";

    [MenuItem("Tools/Postavit dvorek")]
    private static void Postavit()
    {
        if (Application.isPlaying || Object.FindAnyObjectByType<CharManager>() == null)
        {
            Debug.LogError("StavbaDvorku: otevři SampleScene a vypni Play.");
            return;
        }

        Directory.CreateDirectory(SlozkaModelu);
        AssetDatabase.Refresh();

        Material drevo = VytvorMaterial("Prkna");
        Material hlina = VytvorMaterial("Hlina");
        Material trava = VytvorMaterial("Trava");
        Material kamen = VytvorMaterial("Kamen");
        Material kov = VytvorMaterial("Kov");
        Material rostliny = VytvorMaterial("Rostliny", true);
        Material stromy = VytvorMaterial("Stromy", true);
        Material zdi = VytvorMaterial("PrknaDomu", "Prkna", new Color32(200, 168, 136, 255));
        Material strechy = VytvorMaterial("PrknaStrechy", "Prkna", new Color32(138, 106, 80, 255));
        Material tramy = VytvorMaterial("PrknaTmava", "Prkna", new Color32(58, 42, 32, 255));
        Material zdivo = VytvorMaterial("Zdivo", Zdivo, new Color32(214, 212, 210, 255));
        Material kopec = VytvorMaterial("TravaKopce", "Trava", new Color32(120, 136, 120, 255));
        Material okna = VytvorMaterial("Okna", null, new Color32(255, 179, 71, 255));
        Material tma = VytvorMaterial("TmaNory", null, new Color32(5, 5, 6, 255));
        Material oci = VytvorMaterial("OciVlka", null, new Color32(232, 200, 74, 255));
        Material kosti = VytvorMaterial("Kosti", null, new Color32(92, 86, 70, 255));
        if (!tma || !oci || !kosti)
            return;
        if (!zdi || !strechy || !tramy || !zdivo || !kopec || !okna)
            return;
        if (!drevo || !hlina || !trava || !kamen || !kov || !rostliny || !stromy)
            return;

        GameObject stary = GameObject.Find(Jmeno);
        if (stary != null)
            Undo.DestroyObjectImmediate(stary);

        var dvorek = new GameObject(Jmeno);
        Undo.RegisterCreatedObjectUndo(dvorek, "Postavit dvorek");

        Pridej(dvorek, "Zastena", GeometrieDvorku.Zastena(), drevo);
        Pridej(dvorek, "Plot", GeometrieDvorku.Plot(), drevo);
        Pridej(dvorek, "Zem", GeometrieDvorku.Zem(false), hlina, false);
        Pridej(dvorek, "Trava", GeometrieDvorku.Zem(true), trava, false);
        Pridej(dvorek, "Kameny", GeometrieDvorku.Kameny(), kamen);
        Pridej(dvorek, "VeciDrevo", GeometrieDvorku.VeciDrevo(), drevo);
        Pridej(dvorek, "VeciKov", GeometrieDvorku.VeciKov(), kov);
        Pridej(dvorek, "Rostliny", GeometrieDvorku.Rostliny(), rostliny, false);
        Pridej(dvorek, "Stromy", GeometrieDvorku.Stromy(), stromy, false);
        PridejPochoden(dvorek);

        Pridej(dvorek, "Cesta", GeometrieDvorku.CestaDoVesnice(), hlina, false);
        Pridej(dvorek, "RamCedule", GeometrieDvorku.RamCedule(), zdi);
        GeometrieDvorku.Vesnice vesnice = GeometrieDvorku.PostavVesnici();
        PridejDomy("Vesnice", vesnice);
        Pridej(dvorek, "Kopec", vesnice.Kopec, kopec, false);
        foreach (Vector3 misto in vesnice.Svetla)
            PridejSvetlo(dvorek, misto);

        // okoli, zvlast od vesnice, at se neprepocitavaji svetla na jejich domech
        Pridej(dvorek, "LesVDali", GeometrieDvorku.LesVDali(), stromy, false);
        Pridej(dvorek, "KopceVDali", GeometrieDvorku.KopceVDali(), trava, false);
        PridejDomy("VesniceVDali", GeometrieDvorku.VesniceVDali());
        GeometrieDvorku.Nory nory = GeometrieDvorku.PostavNory();
        Pridej(dvorek, "NoryZem", nory.Zem, trava, false);
        Pridej(dvorek, "NoryKamen", nory.Kamen, kamen);
        Pridej(dvorek, "NoryTma", nory.Tma, tma, false);
        Pridej(dvorek, "NoryOci", nory.Oci, oci, false);
        Pridej(dvorek, "NoryKosti", nory.Kosti, kosti, false);
        PosunPrichod();

        void PridejDomy(string jmeno, GeometrieDvorku.Vesnice v)
        {
            Pridej(dvorek, jmeno + "Zdi", v.Zdi, zdi, false);
            Pridej(dvorek, jmeno + "Strechy", v.Strechy, strechy, false);
            Pridej(dvorek, jmeno + "Tramy", v.Tramy, tramy, false);
            Pridej(dvorek, jmeno + "Kamen", v.Kamen, zdivo, false);
            Pridej(dvorek, jmeno + "Okna", v.Okna, okna, false);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(dvorek.scene);
        Selection.activeGameObject = dvorek;
        Debug.Log("Dvorek je postavený. Ulož scénu (Ctrl+S).");
    }

    private static void Pridej(GameObject rodic, string jmeno, GeometrieDvorku tvar, Material material, bool stin = true)
    {
        string cesta = $"{SlozkaModelu}/{jmeno}.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(cesta);
        bool novy = mesh == null;
        if (novy)
            mesh = new Mesh();

        mesh.Clear();
        mesh.name = jmeno;
        mesh.SetVertices(tvar.Body);
        mesh.SetNormals(tvar.Normaly);
        mesh.SetUVs(0, tvar.Uv);
        mesh.SetTriangles(tvar.Trojuhelniky, 0);
        mesh.RecalculateBounds();

        if (novy)
            AssetDatabase.CreateAsset(mesh, cesta);
        else
            EditorUtility.SetDirty(mesh);

        // zadny collider: hrac chodi po bodech a paprsky z Controlz nesmi do nicho narazet
        var obj = new GameObject(jmeno);
        obj.transform.SetParent(rodic.transform, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = stin ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    // stejna pochoden jako v kovarne, na vnejsi strane zasteny, at je dvorek videt
    private static void PridejPochoden(GameObject rodic)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pochoden);
        if (prefab == null)
        {
            Debug.LogWarning($"StavbaDvorku: chybí {Pochoden}, dvorek je bez pochodně.");
            return;
        }

        var pochoden = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rodic.transform);
        pochoden.transform.localPosition = new Vector3(-10.5f, 4.96f, -12.6f);
        pochoden.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
    }

    // zare z oken pred domem ve vesnici
    private static void PridejSvetlo(GameObject rodic, Vector3 misto)
    {
        var svetlo = new GameObject("SvetloDomu").AddComponent<Light>();
        svetlo.transform.SetParent(rodic.transform, false);
        svetlo.transform.localPosition = misto;
        svetlo.type = LightType.Point;
        svetlo.color = new Color32(255, 162, 74, 255);
        svetlo.intensity = 8f;
        svetlo.range = 11f;
        svetlo.shadows = LightShadows.None;
    }

    // zakaznici vychazeji zpoza lisek v zatacce cesty (GeometrieDvorku.Stromy)
    private static void PosunPrichod()
    {
        var manazer = new SerializedObject(Object.FindAnyObjectByType<CharManager>());
        var prichod = manazer.FindProperty("CharacterSpawn").objectReferenceValue as Transform;
        if (prichod == null)
        {
            Debug.LogWarning("StavbaDvorku: CharManager nemá nastavený CharacterSpawn.");
            return;
        }

        Undo.RecordObject(prichod, "Postavit dvorek");
        prichod.position = new Vector3(4f, prichod.position.y, -33f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(prichod);
    }

    // Obarvena verze textury z Materials/Dvorek (nebo s celou cestou); bez textury = svitici barva.
    // Vytvori se jen poprve, pozdejsi rucni zmeny zustanou.
    private static Material VytvorMaterial(string jmeno, string obrazek, Color32 barva)
    {
        string cesta = $"{SlozkaMaterialu}/{jmeno}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(cesta);
        if (material != null)
            return material;

        Texture2D textura = null;
        if (obrazek != null)
            textura = AssetDatabase.LoadAssetAtPath<Texture2D>(obrazek.Contains("/") ? obrazek : $"{SlozkaMaterialu}/{obrazek}.png");
        Shader shader = Shader.Find(obrazek == null ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (shader == null || (obrazek != null && textura == null))
        {
            Debug.LogError($"StavbaDvorku: materiál {jmeno} nejde vytvořit, chybí textura {obrazek} nebo shader URP.");
            return null;
        }

        material = new Material(shader);
        material.SetColor("_BaseColor", barva);
        if (textura != null)
        {
            material.SetTexture("_BaseMap", textura);
            material.SetFloat("_Smoothness", 0f);
        }
        AssetDatabase.CreateAsset(material, cesta);
        return material;
    }

    // material se vytvori jen poprve, pozdejsi rucni zmeny barvy zustanou
    private static Material VytvorMaterial(string jmeno, bool vystrizeny = false)
    {
        string cesta = $"{SlozkaMaterialu}/{jmeno}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(cesta);
        if (material != null)
            return material;

        var textura = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SlozkaMaterialu}/{jmeno}.png");
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (textura == null || shader == null)
        {
            Debug.LogError($"StavbaDvorku: chybí textura {jmeno}.png nebo shader URP/Lit.");
            return null;
        }

        material = new Material(shader);
        material.SetTexture("_BaseMap", textura);
        material.SetFloat("_Smoothness", 0f);
        if (vystrizeny)
        {
            // pruhledna mista textury se nekresli a obrazek je videt z obou stran
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.4f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.doubleSidedGI = true;
        }
        AssetDatabase.CreateAsset(material, cesta);
        return material;
    }
}
