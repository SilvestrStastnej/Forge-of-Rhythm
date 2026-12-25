using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Postavi ve scene dvorek kolem mista pro zakaznika (GDD 7.1): prkennou zastenu, plot,
// zem s travou a kvetinami, stromy, sudy, kolo, naradi a pochoden. Vznikne objekt "Dvorek", ktery se da normalne posouvat a upravovat.
// Nove spusteni ho postavi cely znovu, rucni upravy uvnitr se tim ztrati.
public static class StavbaDvorku
{
    private const string Jmeno = "Dvorek";
    private const string SlozkaMaterialu = "Assets/Scenes/Materials/Dvorek";
    private const string Pochoden = "Assets/Scenes/Prefabs/Torch1.prefab";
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
