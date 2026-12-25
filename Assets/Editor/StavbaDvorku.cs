using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Postavi ve scene dvorek kolem mista pro zakaznika (GDD 7.1): prkennou zastenu, plot,
// hlinu a kameny. Vznikne objekt "Dvorek", ktery se da normalne posouvat a upravovat.
// Nove spusteni ho postavi cely znovu, rucni upravy uvnitr se tim ztrati.
public static class StavbaDvorku
{
    private const string Jmeno = "Dvorek";
    private const string SlozkaMaterialu = "Assets/Scenes/Materials/Dvorek";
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
        Material kamen = VytvorMaterial("Kamen");
        if (drevo == null || hlina == null || kamen == null)
            return;

        GameObject stary = GameObject.Find(Jmeno);
        if (stary != null)
            Undo.DestroyObjectImmediate(stary);

        var dvorek = new GameObject(Jmeno);
        Undo.RegisterCreatedObjectUndo(dvorek, "Postavit dvorek");

        Pridej(dvorek, "Zastena", GeometrieDvorku.Zastena(), drevo);
        Pridej(dvorek, "Plot", GeometrieDvorku.Plot(), drevo);
        Pridej(dvorek, "Zem", GeometrieDvorku.Zem(), hlina);
        Pridej(dvorek, "Kameny", GeometrieDvorku.Kameny(), kamen);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(dvorek.scene);
        Selection.activeGameObject = dvorek;
        Debug.Log("Dvorek je postavený. Ulož scénu (Ctrl+S).");
    }

    private static void Pridej(GameObject rodic, string jmeno, GeometrieDvorku tvar, Material material)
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
        renderer.shadowCastingMode = jmeno == "Zem" ? ShadowCastingMode.Off : ShadowCastingMode.On;
    }

    // material se vytvori jen poprve, pozdejsi rucni zmeny barvy zustanou
    private static Material VytvorMaterial(string jmeno)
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
        AssetDatabase.CreateAsset(material, cesta);
        return material;
    }
}
