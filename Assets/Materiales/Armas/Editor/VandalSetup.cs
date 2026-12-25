using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using FrecuenciaKynx.Combat;
using FrecuenciaKynx.Interactables;
using FrecuenciaKynx.Player;

// Crea los materiales URP de la Vandal, los asigna a su FBX y la coloca junto
// a la tienda del Campamento 1, dentro de Mision.prefab.
// Tambien la prepara para recogerla con E y calcula como se sujeta en la mano.
// Se ejecuta una vez si falta algo de eso; tambien desde Tools > Armas.
public static class VandalSetup
{
    const string Root = "Assets/Materiales/Armas";
    const string Fbx = Root + "/RGX+VANDAL+better.fbx";
    const string Mats = Root + "/Vandal";
    const string Mision = "Assets/Mision/Mision.prefab";
    const string Camp = "Campamentos del bosque/Campamento 1";
    const string WeaponName = "Vandal";
    const float Length = 0.9f; // metros
    static readonly Vector3 Spot = new Vector3(0f, 0f, 0.05f); // delante de la tienda
    static readonly Color Green = new Color(0.1f, 1f, 0.35f);

    [InitializeOnLoadMethod]
    static void Auto()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (AssetDatabase.LoadAssetAtPath<Material>(Mats + "/Vandal_Cuerpo.mat") == null) { Apply(); return; }
            var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(Mision).transform.Find(Camp + "/" + WeaponName);
            if (weapon != null && weapon.GetComponent<WeaponPickup>() == null) MakePickup();
        };
    }

    [MenuItem("Tools/Armas/Colocar Vandal en el campamento")]
    static void Apply()
    {
        var log = new StringBuilder();
        try
        {
            SetupModel(log);
            Place(log);
            log.AppendLine("OK");
            MakePickup();
        }
        catch (System.Exception e) { log.AppendLine("ERROR " + e); Debug.LogException(e); }
        try { Photos(log); }
        catch (System.Exception e) { log.AppendLine("AVISO fotos: " + e.Message); }
        System.IO.File.WriteAllText("Temp/vandal_setup_report.txt", log.ToString());
        Debug.Log("[Vandal] " + log);
    }

    static void SetupModel(StringBuilder log)
    {
        if (!AssetDatabase.IsValidFolder(Mats)) AssetDatabase.CreateFolder(Root, "Vandal");
        var body = Mat("Vandal_Cuerpo", new Color(0.09f, 0.095f, 0.11f), 0.7f, 0.55f);
        var sight = Mat("Vandal_Mira", new Color(0.04f, 0.04f, 0.045f), 0.3f, 0.4f);
        var led = Mat("Vandal_LED", Green * 0.4f, 0f, 0.6f, Green * 3f);
        var glass = Mat("Vandal_Cristal", new Color(0.1f, 0.6f, 0.3f, 0.35f), 0f, 0.9f, Green * 0.15f);
        var map = new Dictionary<string, Material>
        {
            { "AK_Afterglow_Opaque_MI", body },
            { "RedDot_Afterglow_MI", sight },
            { "AK_Afterglow_LEDs_MI", led },
            { "RedDot_Afterglow_LEDs_MI", led },
            { "1P_Afterglow_LightTrails_MI", led },
            { "AK_Afterglow_Transparent_MI", glass },
            { "Afterglow_BakedLight_MI", glass },
        };

        var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        importer.importCameras = false; // el FBX trae una camara y una luz de Blender
        importer.importLights = false;
        foreach (var m in map)
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.Key), m.Value);
        importer.SaveAndReimport();

        foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(Fbx).GetComponentsInChildren<Renderer>(true))
            log.AppendLine($"{r.GetType().Name} {r.name}: " +
                string.Join(", ", r.sharedMaterials.Select(m => m == null ? "NULL" : m.name)));
    }

    static Material Mat(string name, Color color, float metallic, float smoothness, Color? emission = null)
    {
        var path = $"{Mats}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat; // respeta los ajustes hechos a mano

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) throw new System.Exception("No se encontro el shader URP/Lit");
        mat = new Material(shader);
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.HasValue)
        {
            mat.SetColor("_EmissionColor", emission.Value);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            mat.EnableKeyword("_EMISSION");
        }
        if (color.a < 1f)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void Place(StringBuilder log)
    {
        using var scope = new PrefabUtility.EditPrefabContentsScope(Mision);
        var camp = scope.prefabContentsRoot.transform.Find(Camp);
        if (camp == null) throw new System.Exception("No existe " + Camp);
        var old = camp.Find(WeaponName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var weapon = new GameObject(WeaponName).transform;
        weapon.SetParent(camp, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Fbx), weapon);

        // Tumbada: el lado largo a lo ancho de la entrada y el fino hacia arriba
        var size = Measure(weapon, model).size;
        log.AppendLine($"Tamano original: {size}");
        int longest = 0, thinnest = 0;
        for (var i = 1; i < 3; i++)
        {
            if (size[i] > size[longest]) longest = i;
            if (size[i] <= size[thinnest]) thinnest = i;
        }
        Vector3 along = Vector3.zero, up = Vector3.zero;
        along[longest] = 1f;
        up[thinnest] = 1f;
        var lay = Quaternion.LookRotation(Vector3.right, Vector3.up) *
                  Quaternion.Inverse(Quaternion.LookRotation(along, up));
        model.transform.localRotation = lay * model.transform.localRotation;
        model.transform.localScale *= Length / size[longest];

        var box = Measure(weapon, model);
        model.transform.localPosition -= new Vector3(box.center.x, box.min.y, box.center.z);
        weapon.localPosition = Spot + Vector3.up * GroundHeight(camp, log);
        weapon.localRotation = Quaternion.Euler(0f, 12f, 0f);
        log.AppendLine($"Tamano final: {box.size}; posicion en el mundo: {weapon.position}");
    }

    // Limites reales de la malla, en el espacio de "space"
    static Bounds Measure(Transform space, GameObject model)
    {
        var points = new List<Vector3>();
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            var toSpace = space.worldToLocalMatrix * r.transform.localToWorldMatrix;
            if (r is SkinnedMeshRenderer skin)
            {
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                points.AddRange(baked.vertices.Select(v => toSpace.MultiplyPoint3x4(v)));
                Object.DestroyImmediate(baked);
            }
            else if (r.TryGetComponent<MeshFilter>(out var filter))
                points.AddRange(filter.sharedMesh.vertices.Select(v => toSpace.MultiplyPoint3x4(v)));
        }
        if (points.Count == 0) throw new System.Exception("La Vandal no tiene malla");
        var b = new Bounds(points[0], Vector3.zero);
        foreach (var p in points) b.Encapsulate(p);
        return b;
    }

    // Altura del suelo respecto al campamento, medida en la escena abierta
    static float GroundHeight(Transform camp, StringBuilder log)
    {
        var origin = camp.TransformPoint(Spot) + Vector3.up * 1.2f;
        var hits = Physics.RaycastAll(origin, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore)
            .Where(h => h.collider.transform.root.name != "Mision").OrderBy(h => h.distance).ToArray();
        if (hits.Length == 0)
        {
            log.AppendLine("AVISO: sin suelo bajo el arma; abre SampleScene y repite desde Tools > Armas");
            return 0.05f;
        }
        log.AppendLine($"Suelo: {hits[0].collider.name} a {hits[0].point.y}");
        return camp.InverseTransformPoint(hits[0].point).y + 0.01f;
    }

    // Fotos en Temp para revisar el resultado; no dejan nada en la escena
    static void Photos(StringBuilder log)
    {
        var weapon = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude)
            .FirstOrDefault(t => t.name == WeaponName && t.parent != null && t.parent.name == "Campamento 1");
        if (weapon == null) { log.AppendLine("AVISO: la Vandal no esta en la escena abierta"); return; }

        var go = new GameObject("Foto") { hideFlags = HideFlags.HideAndDontSave };
        var lamp = new GameObject("Foco") { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(1000, 650, 24);
        try
        {
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.nearClipPlane = 0.05f;
            cam.targetTexture = rt;
            var light = lamp.AddComponent<Light>();
            light.range = 6f;
            light.intensity = 3f;
            lamp.transform.position = weapon.position + new Vector3(0.3f, 1.5f, 0.3f);

            Shot(cam, rt, weapon, new Vector3(0.1f, 0.85f, 0.45f), "Temp/vandal_cerca.png");
            light.enabled = false;
            Shot(cam, rt, weapon, new Vector3(0.6f, 1.6f, 3.2f), "Temp/vandal_campamento.png");
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(lamp);
            Object.DestroyImmediate(rt);
        }
    }

    static void Shot(Camera cam, RenderTexture rt, Transform target, Vector3 offset, string file)
    {
        cam.transform.position = target.parent.TransformPoint(target.localPosition + offset);
        cam.transform.LookAt(target.position + Vector3.up * 0.05f);
        Save(cam, rt, file);
    }

    // ---- Recoger con E ----

    const string PlayerPrefab = "Assets/Materiales/Soldado/Jugador.prefab";
    const string IdleFbx = "Assets/Materiales/Soldado/Animaciones/Pistol Idle.fbx";
    // En la Vandal tumbada: el canon mira a -X, la parte de arriba a -Z
    static readonly Vector3 Grip = new Vector3(0.2f, 0.03f, 0f);

    [MenuItem("Tools/Armas/Preparar Vandal para recogerla")]
    static void MakePickup()
    {
        var log = new StringBuilder();
        GameObject player = null;
        try
        {
            var scenePlayer = Object.FindAnyObjectByType<PlayerInteractor>();
            var glock = scenePlayer == null ? null : scenePlayer.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "GLOCK19");
            if (glock == null) throw new System.Exception("Abre SampleScene: no encuentro al jugador con la GLOCK19");
            var handPath = AnimationUtility.CalculateTransformPath(glock.parent, scenePlayer.transform);

            using (var scope = new PrefabUtility.EditPrefabContentsScope(PlayerPrefab))
            {
                var hand = scope.prefabContentsRoot.transform.Find(handPath);
                if (hand == null) throw new System.Exception("No existe la mano " + handPath);
                var so = new SerializedObject(scope.prefabContentsRoot.GetComponentInChildren<WeaponRaycast>(true));
                so.FindProperty("weaponHolder").objectReferenceValue = hand;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            log.AppendLine("Mano: " + handPath);

            player = PosedCopy(scenePlayer.gameObject);
            Hold(player.transform, handPath, out var position, out var rotation, log);
            using (var scope = new PrefabUtility.EditPrefabContentsScope(Mision))
            {
                var weapon = scope.prefabContentsRoot.transform.Find(Camp + "/" + WeaponName).gameObject;
                var bounds = Measure(weapon.transform, weapon);
                if (!weapon.TryGetComponent<BoxCollider>(out var box)) box = weapon.AddComponent<BoxCollider>();
                box.isTrigger = true; // se detecta al mirarla, pero no hace tropezar
                box.center = bounds.center;
                box.size = bounds.size + new Vector3(0.05f, 0.1f, 0.05f);
                if (!weapon.TryGetComponent<WeaponPickup>(out var pickup)) pickup = weapon.AddComponent<WeaponPickup>();
                var so = new SerializedObject(pickup);
                so.FindProperty("holdPosition").vector3Value = position;
                so.FindProperty("holdRotation").quaternionValue = rotation;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            TestPickup(player, log);
            log.AppendLine("OK");
        }
        catch (System.Exception e) { log.AppendLine("ERROR " + e); Debug.LogException(e); }
        finally { if (player != null) Object.DestroyImmediate(player); }
        System.IO.File.WriteAllText("Temp/vandal_pickup_report.txt", log.ToString());
        Debug.Log("[Vandal] " + log);
    }

    // Copia temporal del jugador en su pose de reposo, delante del campamento
    static GameObject PosedCopy(GameObject original)
    {
        var copy = Object.Instantiate(original);
        copy.hideFlags = HideFlags.HideAndDontSave;
        var clip = AssetDatabase.LoadAllAssetsAtPath(IdleFbx).OfType<AnimationClip>()
            .First(c => !c.name.StartsWith("__preview__"));
        clip.SampleAnimation(copy.GetComponentInChildren<Animator>().gameObject, 0f);
        var hips = (Transform)new SerializedObject(copy.GetComponent<PlayerAnimator>())
            .FindProperty("hips").objectReferenceValue;
        hips.localPosition = new Vector3(0f, hips.localPosition.y, 0f); // igual que PlayerAnimator
        return copy;
    }

    static void Hold(Transform player, string handPath, out Vector3 position, out Quaternion rotation, StringBuilder log)
    {
        var hand = player.Find(handPath);
        var glock = hand.Find("GLOCK19");
        var b = Measure(player, glock.gameObject);
        log.AppendLine($"Glock respecto al jugador: centro {b.center}, tamano {b.size}; escala mano {hand.lossyScale}");
        // La empunadura de la pistola: atras y abajo
        var palm = player.TransformPoint(new Vector3(b.center.x, b.min.y + 0.45f * b.size.y, b.min.z + 0.2f * b.size.z));
        var world = Quaternion.LookRotation(player.forward, player.up) *
                    Quaternion.Inverse(Quaternion.LookRotation(Vector3.left, Vector3.back));
        position = hand.InverseTransformPoint(palm - world * Grip);
        rotation = Quaternion.Inverse(hand.rotation) * world;
        log.AppendLine($"Sujecion: {position} {rotation.eulerAngles}");
    }

    // Recoge una copia del arma con el codigo real del juego y hace dos fotos
    static void TestPickup(GameObject player, StringBuilder log)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Mision).transform.Find(Camp + "/" + WeaponName);
        var weapon = Object.Instantiate(source.gameObject);
        weapon.hideFlags = HideFlags.HideAndDontSave;
        var camp = source.parent;
        var feet = camp.TransformPoint(new Vector3(0f, 0.1f, 3f));
        var look = camp.position - feet;
        look.y = 0f;
        player.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(look));
        Physics.SyncTransforms();

        var raycast = player.GetComponentInChildren<WeaponRaycast>();
        var before = $"{raycast.CurrentAmmo}/{raycast.ReserveAmmo}";
        var pickup = weapon.GetComponent<WeaponPickup>();
        log.AppendLine("Aviso: " + pickup.GetInteractionPrompt());
        pickup.Interact(player);
        log.AppendLine($"Municion: {before} -> {raycast.CurrentAmmo}/{raycast.ReserveAmmo}");
        log.AppendLine($"En la mano: {weapon.transform.IsChildOf(player.transform)}; escala {weapon.transform.lossyScale}");
        var lantern = player.GetComponentInChildren<Flashlight>(true);
        log.AppendLine($"Linterna activa: {lantern != null && lantern.gameObject.activeInHierarchy}");

        var eye = player.GetComponentInChildren<Camera>();
        var go = new GameObject("Foto") { hideFlags = HideFlags.HideAndDontSave };
        var lamp = new GameObject("Foco") { hideFlags = HideFlags.HideAndDontSave };
        var rt = new RenderTexture(1000, 600, 24);
        try
        {
            var light = lamp.AddComponent<Light>();
            light.range = 8f;
            light.intensity = 3f;
            lamp.transform.position = eye.transform.position + Vector3.up * 0.7f - player.transform.forward * 0.3f;
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(eye);
            cam.enabled = false;
            cam.targetTexture = rt;
            cam.transform.SetPositionAndRotation(eye.transform.position, eye.transform.rotation);
            Save(cam, rt, "Temp/vandal_primera_persona.png");
            var chest = eye.transform.position - Vector3.up * 0.25f + player.transform.forward * 0.3f;
            cam.fieldOfView = 50f;
            cam.transform.position = chest + player.transform.right * 1.8f + Vector3.up * 0.1f;
            cam.transform.LookAt(chest);
            Save(cam, rt, "Temp/vandal_lateral.png");
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(lamp);
            Object.DestroyImmediate(rt);
        }
    }

    static void Save(Camera cam, RenderTexture rt, string file)
    {
        cam.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = previous;
        System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
