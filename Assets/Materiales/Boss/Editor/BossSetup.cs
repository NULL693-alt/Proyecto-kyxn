using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Convierte a URP los materiales del boss, los asigna a su FBX y pone el
// Animator Controller a las copias del FBX que haya en la escena abierta.
// Se ejecuta una vez si los materiales no son URP; tambien desde Tools > Boss.
public static class BossSetup
{
    const string Root = "Assets/Materiales/Boss/Zombie monster";
    const string Fbx = Root + "/Base mesh/Zombie monsterBase mesh.fbx";
    const string Prefab = Root + "/Prefabs/Zombie monster Base mesh.prefab";
    const string Controller = Root + "/New Animator Controller.controller";
    const string Report = "Temp/boss_setup_report.txt";
    const string UrpLit = "Universal Render Pipeline/Lit";

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var body = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Mat_Body.mat");
            if (body != null && body.shader.name != UrpLit) Apply();
        };
    }

    [MenuItem("Tools/Boss/Asignar materiales y animaciones")]
    static void Apply()
    {
        var log = new StringBuilder();
        try
        {
            ConvertMaterials(log);
            RemapFbx(log);
            SetupScene(log);
            log.AppendLine("OK");
        }
        catch (System.Exception e) { log.AppendLine("ERROR " + e); Debug.LogException(e); }
        System.IO.File.WriteAllText(Report, log.ToString());
        Debug.Log("[Boss] " + log);
    }

    static void ConvertMaterials(StringBuilder log)
    {
        var shader = Shader.Find(UrpLit);
        if (shader == null) throw new System.Exception("No se encontro el shader URP/Lit");

        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Root + "/Materials" }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat.shader == shader) continue; // respeta los ajustes hechos a mano

            var albedo = mat.GetTexture("_MainTex");
            var color = mat.GetColor("_Color");
            var normal = mat.GetTexture("_BumpMap");
            var metallic = mat.GetTexture("_MetallicGlossMap");
            var occlusion = mat.GetTexture("_OcclusionMap");
            var emission = mat.GetTexture("_EmissionMap");
            var emissionColor = mat.GetColor("_EmissionColor");
            var smoothness = mat.GetFloat(metallic != null ? "_GlossMapScale" : "_Glossiness");

            mat.shader = shader;
            mat.shaderKeywords = new string[0];
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            SetMap(mat, "_BumpMap", normal, "_NORMALMAP");
            SetMap(mat, "_MetallicGlossMap", metallic, "_METALLICSPECGLOSSMAP");
            SetMap(mat, "_OcclusionMap", occlusion, "_OCCLUSIONMAP");
            SetMap(mat, "_EmissionMap", emission, "_EMISSION");
            mat.SetColor("_EmissionColor", emission != null ? emissionColor : Color.black);
            EditorUtility.SetDirty(mat);
            log.AppendLine($"Material {mat.name} -> URP (albedo: {(albedo ? albedo.name : "NULL")})");
        }
        AssetDatabase.SaveAssets();
    }

    static void SetMap(Material mat, string property, Texture tex, string keyword)
    {
        mat.SetTexture(property, tex);
        if (tex != null) mat.EnableKeyword(keyword);
    }

    // El prefab del paquete dice que material lleva cada malla.
    static void RemapFbx(StringBuilder log)
    {
        var byMesh = new Dictionary<Mesh, Material[]>();
        foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(Prefab)
                     .GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMesh != null) byMesh[r.sharedMesh] = r.sharedMaterials;

        var slots = new Dictionary<string, Material>();
        foreach (var r in FbxRenderers())
        {
            if (r.sharedMesh == null || !byMesh.TryGetValue(r.sharedMesh, out var mats))
            {
                log.AppendLine($"AVISO: {r.name} no esta en el prefab");
                continue;
            }
            for (var i = 0; i < Mathf.Min(mats.Length, r.sharedMaterials.Length); i++)
            {
                var slot = r.sharedMaterials[i];
                if (slot == null || mats[i] == null) continue;
                if (slots.TryGetValue(slot.name, out var prev) && prev != mats[i])
                    log.AppendLine($"AVISO: {slot.name} usa {prev.name} y {mats[i].name}");
                else slots[slot.name] = mats[i];
            }
        }

        var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        foreach (var s in slots)
        {
            // Mat_Body1 es el nombre original del FBX para las piernas
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), s.Key), s.Value);
            log.AppendLine($"Slot {s.Key} -> {s.Value.name}");
        }
        importer.SaveAndReimport();

        foreach (var r in FbxRenderers())
            log.AppendLine($"FBX {r.name}: " + string.Join(", ", r.sharedMaterials.Select(m =>
                m == null ? "NULL" : AssetDatabase.GetAssetPath(m))));
    }

    static SkinnedMeshRenderer[] FbxRenderers() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(Fbx).GetComponentsInChildren<SkinnedMeshRenderer>(true);

    static void SetupScene(StringBuilder log)
    {
        var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Controller);
        if (controller == null) throw new System.Exception("Falta " + Controller);
        foreach (var c in controller.animationClips)
            log.AppendLine($"Clip {AssetDatabase.GetAssetPath(c)} ({c.length:0.0}s)");

        var found = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            var go = t.gameObject;
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(go) ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) != Fbx) continue;
            found++;

            var animator = go.GetComponent<Animator>();
            if (animator == null) animator = Undo.AddComponent<Animator>(go);
            if (animator.runtimeAnimatorController == null)
            {
                Undo.RecordObject(animator, "Animaciones del boss");
                animator.runtimeAnimatorController = controller;
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
                EditorSceneManager.MarkSceneDirty(go.scene);
            }
            log.AppendLine($"Escena {go.scene.name}: {go.name} -> {animator.runtimeAnimatorController.name}; " +
                "materiales: " + string.Join(", ", go.GetComponentsInChildren<Renderer>(true)
                    .SelectMany(r => r.sharedMaterials).Select(m => m == null ? "NULL" : m.name).Distinct()));
        }
        log.AppendLine($"Copias del FBX en la escena abierta: {found}");
    }
}
