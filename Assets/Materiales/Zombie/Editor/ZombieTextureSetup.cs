using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Crea los materiales URP del zombie y los asigna a todos sus FBX.
// Se ejecuta una vez si faltan los materiales; tambien desde Tools > Zombie.
public static class ZombieTextureSetup
{
    const string Root = "Assets/Materiales/Zombie";
    const string Report = "Temp/zombie_setup_report.txt";
    static readonly string[] Slots = { "phong1", "phong2", "phong3", "lambert2" };

    static string MatPath(int set) => $"{Root}/Zombie_Set{set}.mat";

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                AssetDatabase.LoadAssetAtPath<Material>(MatPath(2)) == null) Apply(2);
        };
    }

    [MenuItem("Tools/Zombie/Usar texturas Set 2")] static void Use2() => Apply(2);
    [MenuItem("Tools/Zombie/Usar texturas Set 3")] static void Use3() => Apply(3);

    static void Apply(int active)
    {
        var log = new StringBuilder();
        try
        {
            BuildMaterial(2, log);
            BuildMaterial(3, log);
            AssetDatabase.SaveAssets();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath(active));

            var paths = AssetDatabase.FindAssets("t:Model", new[] { Root })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => p.ToLowerInvariant().EndsWith(".fbx"));
            foreach (var path in paths)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                foreach (var slot in Slots)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slot), mat);
                importer.SaveAndReimport();

                var used = AssetDatabase.LoadAssetAtPath<GameObject>(path)
                    .GetComponentsInChildren<Renderer>(true)
                    .SelectMany(r => r.sharedMaterials)
                    .Select(m => m == null ? "NULL" : m.name).Distinct();
                log.AppendLine($"{path} -> {string.Join(", ", used)}");
            }
            log.AppendLine("OK");
        }
        catch (System.Exception e) { log.AppendLine("ERROR " + e); Debug.LogException(e); }
        System.IO.File.WriteAllText(Report, log.ToString());
        Debug.Log("[Zombie] " + log);
    }

    static void BuildMaterial(int set, StringBuilder log)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath(set));
        if (mat != null) return; // respeta los ajustes hechos a mano

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.Exception("No se encontro el shader URP/Lit");
        mat = new Material(shader);

        mat.SetTexture("_BaseMap", Tex(set, "Albedo", true, false));
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BumpMap", Tex(set, "Normal", false, true));
        mat.EnableKeyword("_NORMALMAP");
        // El alfa de Metallic contiene el smoothness
        mat.SetTexture("_MetallicGlossMap", Tex(set, "Metallic", false, false));
        mat.SetFloat("_Smoothness", 1f);
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_OcclusionMap", Tex(set, "Occlusion", false, false));
        mat.EnableKeyword("_OCCLUSIONMAP");
        mat.SetTexture("_EmissionMap", Tex(set, "Emission", true, false));
        mat.SetColor("_EmissionColor", Color.white);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        mat.EnableKeyword("_EMISSION");

        AssetDatabase.CreateAsset(mat, MatPath(set));
        log.AppendLine("Creado " + MatPath(set));
    }

    static Texture2D Tex(int set, string name, bool srgb, bool normal)
    {
        var path = $"{Root}/Texture set {set}/1_{name}.tga";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new System.Exception("Falta la textura " + path);
        var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (ti.textureType != type || (!normal && ti.sRGBTexture != srgb))
        {
            ti.textureType = type;
            if (!normal) ti.sRGBTexture = srgb;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
