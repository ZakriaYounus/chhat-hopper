using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Turns the low-poly athlete made in Blender (Art/Source/Blender/athlete_build.py -> Art/Models/*.fbx)
/// into a clean joint hierarchy for PlayerRig3D.
///
/// Blender and Unity use different axes, so the imported FBX nodes carry odd rotations. Animating those
/// joints would be confusing, so every part's vertices are "baked" into world space and re-centred on its
/// joint (pivot). The result: each joint has rotation (0,0,0) and the character faces +Z, so
/// "rotate X = swing forward/back" and "rotate Z = raise sideways" hold for every limb.
/// </summary>
public static class ChhatHopperAthlete
{
    const string ModelDir = "Assets/ChhatHopper/Art/Models";
    const string MatDir = "Assets/ChhatHopper/Materials";
    const string BakedPath = ModelDir + "/AthleteParts.asset";

    public class Parts
    {
        public Transform model, hips, chest, head, upperArmL, upperArmR, forearmL, forearmR, thighL, thighR, shinL, shinR;
        public GameObject[] jetpacks;   // tier 0 (start) + 3 evolutions
        public Vector3 jetpackLocal;    // jetpack position in chest space
    }

    // Child -> parent joint names (as named in Blender).
    static readonly Dictionary<string, string> ParentOf = new()
    {
        { "Chest", "Athlete" }, { "Head", "Chest" },
        { "UpperArm.L", "Chest" }, { "Forearm.L", "UpperArm.L" }, { "UpperArm.R", "Chest" }, { "Forearm.R", "UpperArm.R" },
        { "Thigh.L", "Athlete" }, { "Shin.L", "Thigh.L" }, { "Thigh.R", "Athlete" }, { "Shin.R", "Thigh.R" },
    };

    /// <summary>Builds Model > Hips > ... under <paramref name="parent"/>. The model is scaled to <paramref name="height"/> metres.</summary>
    public static Parts Build(Transform parent, Shader lit, float height)
    {
        var baked = Bake(out Vector3 jetPivot, out float modelHeight);
        var mat = PaletteMaterial(lit, "M_Athlete", Color.white, 0.15f, 0f);

        var p = new Parts();
        p.model = new GameObject("Model").transform;
        p.model.SetParent(parent, false);
        p.model.localScale = Vector3.one * (height / modelHeight);

        var made = new Dictionary<string, Transform>();
        Transform Make(string name)
        {
            if (made.TryGetValue(name, out var t)) return t;
            var (mesh, pivot) = baked[name];
            Transform par = p.model;
            Vector3 parPivot = Vector3.zero;
            if (ParentOf.TryGetValue(name, out var parentName))
            {
                par = Make(parentName);
                parPivot = baked[parentName].pivot;
            }
            var go = new GameObject(name == "Athlete" ? "Hips" : name);
            go.transform.SetParent(par, false);
            go.transform.localPosition = pivot - parPivot;   // pure offsets, no rotation
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            made[name] = go.transform;
            return go.transform;
        }
        foreach (var name in baked.Keys) if (name != "Jetpack") Make(name);

        p.hips = made["Athlete"]; p.chest = made["Chest"]; p.head = made["Head"];
        p.upperArmL = made["UpperArm.L"]; p.upperArmR = made["UpperArm.R"];
        p.forearmL = made["Forearm.L"]; p.forearmR = made["Forearm.R"];
        p.thighL = made["Thigh.L"]; p.thighR = made["Thigh.R"];
        p.shinL = made["Shin.L"]; p.shinR = made["Shin.R"];

        // Jetpack evolution: tier 0 = small plain tanks, tier 1 = gold paint, tier 2 = big truck-art pink + chrome,
        // tier 3 = the huge emerald "Basant Rocket".
        p.jetpackLocal = jetPivot - baked["Chest"].pivot;
        var jetMesh = baked["Jetpack"].mesh;
        GameObject Jet(string name, Material m, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p.chest, false);
            go.transform.localPosition = p.jetpackLocal;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = jetMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
        p.jetpacks = new[]
        {
            Jet("Jetpack_T0", mat, 0.9f),
            Jet("Jetpack_T1", PaletteMaterial(lit, "M_Jetpack_Gold", new Color(1f, 0.84f, 0.45f), 0.55f, 0.4f), 1f),
            Jet("Jetpack_T2", PaletteMaterial(lit, "M_Jetpack_TruckArt", new Color(1f, 0.62f, 0.85f), 0.7f, 0.6f), 1.12f),
            Jet("Jetpack_T3", PaletteMaterial(lit, "M_Jetpack_BasantRocket", new Color(0.55f, 1f, 0.75f), 0.85f, 0.75f), 1.25f),
        };
        p.jetpacks[3].SetActive(false);
        p.jetpacks[1].SetActive(false);
        p.jetpacks[2].SetActive(false);
        return p;
    }

    /// <summary>One URP Lit material on the 16-colour palette texture (all parts share it: one draw batch).</summary>
    static Material PaletteMaterial(Shader lit, string name, Color tint, float smoothness, float metallic)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(lit);
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = lit;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelDir + "/AthletePalette.png");
        m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Re-centres every FBX part on its joint with identity rotation, facing +Z. Saved to AthleteParts.asset.</summary>
    static Dictionary<string, (Mesh mesh, Vector3 pivot)> Bake(out Vector3 jetPivot, out float modelHeight)
    {
        PrepareImport(ModelDir + "/Athlete.fbx");
        PrepareImport(ModelDir + "/Jetpack.fbx");
        var tex = (TextureImporter)AssetImporter.GetAtPath(ModelDir + "/AthletePalette.png");
        if (tex && (tex.filterMode != FilterMode.Point || tex.mipmapEnabled))
        {
            tex.filterMode = FilterMode.Point;   // each face samples one flat colour
            tex.mipmapEnabled = false;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.textureCompression = TextureImporterCompression.Uncompressed;
            tex.SaveAndReimport();
        }

        var sources = new List<(string name, Mesh mesh, Matrix4x4 toWorld)>();
        foreach (var file in new[] { "Athlete.fbx", "Jetpack.fbx" })
        {
            var inst = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "/" + file));
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                sources.Add((mf.name.Replace("(Clone)", ""), mf.sharedMesh, mf.transform.localToWorldMatrix));
            Object.DestroyImmediate(inst);
        }

        // The jetpack sits on the back. If it ended up on +Z the model faces -Z: turn everything around.
        var jet = sources.Find(s => s.name == "Jetpack");
        Quaternion turn = jet.toWorld.GetColumn(3).z > 0f ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

        AssetDatabase.DeleteAsset(BakedPath);
        var result = new Dictionary<string, (Mesh, Vector3)>();
        float minY = float.MaxValue, maxY = float.MinValue;
        bool first = true;
        jetPivot = Vector3.zero;
        foreach (var (name, src, toWorld) in sources)
        {
            Vector3 pivot = turn * (Vector3)toWorld.GetColumn(3);
            var verts = src.vertices;
            var normals = src.normals;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = turn * toWorld.MultiplyPoint3x4(verts[i]);
                if (name != "Jetpack") { minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y); }
                verts[i] = w - pivot;
                if (i < normals.Length) normals[i] = (turn * toWorld.MultiplyVector(normals[i])).normalized;
            }
            var mesh = new Mesh { name = "SM_" + name };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = src.uv;
            mesh.triangles = src.triangles;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            if (first) { AssetDatabase.CreateAsset(mesh, BakedPath); first = false; }
            else AssetDatabase.AddObjectToAsset(mesh, BakedPath);
            result[name] = (mesh, pivot);
            if (name == "Jetpack") jetPivot = pivot;
        }
        AssetDatabase.SaveAssets();
        modelHeight = maxY - minY;
        return result;
    }

    static void PrepareImport(string path)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(path);
        if (mi == null) throw new System.Exception("Missing " + path + " - run Art/Source/Blender/athlete_build.py in Blender first.");
        if (mi.isReadable && mi.materialImportMode == ModelImporterMaterialImportMode.None && mi.bakeAxisConversion) return;
        mi.isReadable = true;                                         // the baker reads the vertices
        mi.materialImportMode = ModelImporterMaterialImportMode.None;  // we use our own palette material
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importCameras = false;
        mi.importLights = false;
        mi.bakeAxisConversion = true;
        mi.SaveAndReimport();
    }
}
