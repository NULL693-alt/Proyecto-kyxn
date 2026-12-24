using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Crea un material URP por cada parte del soldado y lo asigna al modelo.
// Conecta las texturas "<parte>_diffuse" y "<parte>_normal" de la carpeta Soldado.
// Se ejecuta una vez si faltan los materiales; tambien desde Tools > Soldado.
public static class SoldierMaterialSetup
{
    const string Root = "Assets/Materiales/Soldado";
    const string Fbx = Root + "/Soldado.fbx";
    static readonly string[] Models = { Fbx, Root + "/generic+soldier+guy.obj" };
    const string MatDir = Root + "/Materials";

    static readonly (string part, Color32 color, float metallic, float smoothness)[] Parts =
    {
        ("Body",    new Color32(198, 146, 116, 255), 0f, 0.35f),
        ("Hair",    new Color32( 45,  32,  24, 255), 0f, 0.30f),
        ("Top",     new Color32( 84,  92,  58, 255), 0f, 0.12f),
        ("Bottom",  new Color32( 98,  96,  68, 255), 0f, 0.12f),
        ("Glove",   new Color32( 38,  40,  36, 255), 0f, 0.25f),
        ("Shoes",   new Color32( 58,  43,  31, 255), 0f, 0.35f),
        ("Eyewear", new Color32( 16,  18,  20, 255), 0f, 0.85f),
    };

    static string MatPath(string part) => $"{MatDir}/Soldado_{part}.mat";

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                AssetImporter.GetAtPath(Fbx) is ModelImporter mi &&
                mi.GetExternalObjectMap().Count == 0) Apply();
        };
    }

    [MenuItem("Tools/Soldado/Aplicar materiales y texturas")]
    static void Apply()
    {
        var log = new StringBuilder();
        try
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
            foreach (var p in Parts) BuildMaterial(p.part, p.color, p.metallic, p.smoothness, log);
            AssetDatabase.SaveAssets();

            foreach (var model in Models) Assign(model, log);
            log.AppendLine("OK");
        }
        catch (Exception e) { log.AppendLine("ERROR " + e); Debug.LogException(e); }

        try { SavePreview("Temp/soldado_preview.png"); }
        catch (Exception e) { log.AppendLine("Sin vista previa: " + e.Message); }
        File.WriteAllText("Temp/soldado_report.txt", log.ToString());
        Debug.Log("[Soldado] " + log);
    }

    static void Assign(string model, StringBuilder log)
    {
        if (!(AssetImporter.GetAtPath(model) is ModelImporter importer)) return;
        // Nombres internos: puede ser "Body" o una variante como "BodyMat"
        var names = AssetDatabase.LoadAllAssetsAtPath(model).OfType<Material>().Select(m => m.name)
            .Concat(Parts.Select(p => p.part)).Distinct().ToArray();
        foreach (var name in names)
        {
            // Ojos y pestanas comparten textura con el cuerpo
            var part = name.StartsWith("Eyes") || name.StartsWith("Eyelashes") ? "Body"
                : Parts.Select(p => p.part).FirstOrDefault(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            if (part == null) continue;
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name),
                AssetDatabase.LoadAssetAtPath<Material>(MatPath(part)));
        }
        importer.SaveAndReimport();

        log.AppendLine(model);
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(model);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            log.AppendLine($"  {r.name} {r.bounds.size} -> " + string.Join(", ", r.sharedMaterials.Select(m =>
                m ? $"{m.name} [{m.GetTexture("_BaseMap")?.name}, {m.GetTexture("_BumpMap")?.name}]" : "NULL")));
    }

    static void BuildMaterial(string part, Color color, float metallic, float smoothness, StringBuilder log)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath(part));
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new Exception("No se encontro el shader URP/Lit");
            mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, MatPath(part));
            log.AppendLine("Creado " + MatPath(part));
        }

        var diffuse = FindTexture(part, "diffuse", false);
        if (diffuse != null && mat.GetTexture("_BaseMap") == null)
        {
            mat.SetTexture("_BaseMap", diffuse);
            mat.SetColor("_BaseColor", Color.white);
            log.AppendLine("Textura de color: " + part);
        }
        var normal = FindTexture(part, "normal", true);
        if (normal != null && mat.GetTexture("_BumpMap") == null)
        {
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (part == "Hair") { mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true; } // mechones de una cara
        EditorUtility.SetDirty(mat);
    }

    // Acepta espacios, "+" o "_" en el nombre: "generic soldier guy_Body_diffuse.png"
    static Texture2D FindTexture(string part, string map, bool isNormal)
    {
        var path = AssetDatabase.FindAssets("t:Texture2D", new[] { Root })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p)
                .EndsWith($"{part}_{map}", StringComparison.OrdinalIgnoreCase));
        if (path == null) return null;
        if (isNormal && AssetImporter.GetAtPath(path) is TextureImporter ti &&
            ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void SavePreview(string file)
    {
        var pru = new PreviewRenderUtility();
        try
        {
            var go = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
            pru.AddSingleGO(go);
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var size = b.extents.magnitude;
            pru.camera.fieldOfView = 30f;
            pru.camera.nearClipPlane = size * 0.01f;
            pru.camera.farClipPlane = size * 20f;
            pru.camera.transform.position = b.center + new Vector3(0.5f, 0.15f, 1f).normalized * size * 4f;
            pru.camera.transform.LookAt(b.center);
            pru.lights[0].intensity = 1.3f;
            pru.lights[0].transform.rotation = Quaternion.LookRotation(new Vector3(-0.6f, -0.6f, -1f));
            pru.ambientColor = new Color(0.4f, 0.4f, 0.4f);
            pru.BeginStaticPreview(new Rect(0, 0, 800, 800));
            pru.Render(true);
            File.WriteAllBytes(file, pru.EndStaticPreview().EncodeToPNG());
        }
        finally { pru.Cleanup(); }
    }
}
