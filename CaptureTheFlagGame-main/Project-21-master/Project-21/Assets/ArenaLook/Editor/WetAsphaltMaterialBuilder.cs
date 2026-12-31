// Menu: Tools > Wet Asphalt Material Builder
// Saving over "WetAsphalt" in Assets/ArenaLook/Resources changes the floor of Level 1.
using System.IO;
using UnityEditor;
using UnityEngine;

public class WetAsphaltMaterialBuilder : EditorWindow
{
    const string AsphaltShader = "Arena/Wet Asphalt";

    Texture2D albedo, normal, height, roughness, metallic, occlusion;
    string materialName = "WetAsphalt";
    string outputFolder = "Assets/ArenaLook/Resources";
    float metresPerTile = 2.5f;
    float depthInCm = 0.9f;
    bool sourceIsSmoothness;

    [MenuItem("Tools/Wet Asphalt Material Builder")]
    static void Open() { GetWindow<WetAsphaltMaterialBuilder>("Wet Asphalt"); }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Select your texture files in the Project window and press Fill, or drop them in by hand.", MessageType.Info);
        if (GUILayout.Button("Fill from selection")) FillFromSelection();

        albedo = Slot("Albedo", albedo);
        normal = Slot("Normal (OpenGL, +Y)", normal);
        height = Slot("Height", height);
        roughness = Slot(sourceIsSmoothness ? "Smoothness" : "Roughness", roughness);
        sourceIsSmoothness = EditorGUILayout.Toggle("Already smoothness", sourceIsSmoothness);
        metallic = Slot("Metallic (empty = 0)", metallic);
        occlusion = Slot("Ambient occlusion (empty = 1)", occlusion);

        EditorGUILayout.Space();
        materialName = EditorGUILayout.TextField("Material name", materialName);
        outputFolder = EditorGUILayout.TextField("Output folder", outputFolder);
        metresPerTile = Mathf.Max(0.01f, EditorGUILayout.FloatField("Metres per tile", metresPerTile));
        depthInCm = EditorGUILayout.Slider("Surface depth (cm)", depthInCm, 0f, 10f);

        bool folderOk = outputFolder == "Assets" || outputFolder.StartsWith("Assets/");
        if (!folderOk) EditorGUILayout.HelpBox("The output folder must start with Assets/", MessageType.Error);
        if (albedo == null || roughness == null)
            EditorGUILayout.HelpBox("Albedo and roughness are required.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(!folderOk || albedo == null || roughness == null || materialName.Trim() == ""))
            if (GUILayout.Button("Pack maps and build material", GUILayout.Height(32))) Build();
    }

    static Texture2D Slot(string label, Texture2D t)
    {
        return (Texture2D)EditorGUILayout.ObjectField(label, t, typeof(Texture2D), false, GUILayout.Height(18));
    }

    void FillFromSelection()
    {
        foreach (Object o in Selection.objects)
        {
            var t = o as Texture2D;
            if (t == null) continue;
            string n = t.name.ToLowerInvariant();
            if (Has(n, "albedo", "basecolor", "base_color", "diffuse", "_color", "_col")) albedo = t;
            else if (Has(n, "normal", "_nrm", "_nor")) normal = t;
            else if (Has(n, "height", "displace", "_disp")) height = t;
            else if (Has(n, "rough")) { roughness = t; sourceIsSmoothness = false; }
            else if (Has(n, "smooth", "gloss")) { roughness = t; sourceIsSmoothness = true; }
            else if (Has(n, "metal")) metallic = t;
            else if (Has(n, "occlusion", "ambient", "_ao")) occlusion = t;
        }
    }

    static bool Has(string name, params string[] keys)
    {
        foreach (string k in keys) if (name.Contains(k)) return true;
        return false;
    }

    // ---------------------------------------------------------------- build

    void Build()
    {
        try
        {
            EditorUtility.DisplayProgressBar("Wet Asphalt", "Packing the mask map", 0.2f);
            Directory.CreateDirectory(outputFolder);
            string maskPath = outputFolder + "/" + materialName + "_Mask.png";
            PackMask(maskPath);

            EditorUtility.DisplayProgressBar("Wet Asphalt", "Setting import options", 0.6f);
            Configure(albedo, TextureImporterType.Default, true, TextureImporterFormat.BC7);
            Configure(normal, TextureImporterType.NormalMap, false, TextureImporterFormat.BC5);
            Configure(height, TextureImporterType.Default, false, TextureImporterFormat.BC4);
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            Configure(mask, TextureImporterType.Default, false, TextureImporterFormat.BC7);

            EditorUtility.DisplayProgressBar("Wet Asphalt", "Creating the material", 0.9f);
            Material m = BuildMaterial(mask);
            Selection.activeObject = m;
            EditorGUIUtility.PingObject(m);
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    // R metallic, G occlusion, B detail mask (1), A smoothness. 
    void PackMask(string path)
    {
        int w = 0, h = 0;
        Color32[] rough = ReadRaw(roughness, ref w, ref h);
        Color32[] metal = metallic != null ? ReadRaw(metallic, ref w, ref h) : null;
        Color32[] ao = occlusion != null ? ReadRaw(occlusion, ref w, ref h) : null;

        var pixels = new Color32[w * h];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(
                metal != null ? metal[i].r : (byte)0,
                ao != null ? ao[i].r : (byte)255,
                255,
                sourceIsSmoothness ? rough[i].r : (byte)(255 - rough[i].r));

        var packed = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        packed.SetPixels32(pixels);
        packed.Apply(false);
        File.WriteAllBytes(path, packed.EncodeToPNG());
        DestroyImmediate(packed);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    // Reads the stored values from a temporary copy, imported without sRGB conversion, block
    // compression or resizing. Your raw file and its import settings are never touched.
    // Pass w = 0 to use the file's own size; later maps are resized to match.
    static Color32[] ReadRaw(Texture2D source, ref int w, ref int h)
    {
        string path = AssetDatabase.GetAssetPath(source);
        string temp = AssetDatabase.GenerateUniqueAssetPath("Assets/__WetAsphaltTemp" + Path.GetExtension(path));
        if (!AssetDatabase.CopyAsset(path, temp))
            throw new IOException("Could not read " + path);
        try
        {
            var importer = AssetImporter.GetAtPath(temp) as TextureImporter;
            if (importer == null) throw new IOException(path + " is not an image file.");
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 8192;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings pc = importer.GetPlatformTextureSettings("Standalone");
            pc.overridden = false;
            importer.SetPlatformTextureSettings(pc);
            importer.SaveAndReimport();

            var raw = AssetDatabase.LoadAssetAtPath<Texture2D>(temp);
            if (w == 0) { w = raw.width; h = raw.height; }
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(raw, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply(false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] result = copy.GetPixels32();
            DestroyImmediate(copy);
            return result;
        }
        finally { AssetDatabase.DeleteAsset(temp); }
    }

    static void Configure(Texture2D t, TextureImporterType type, bool sRGB, TextureImporterFormat pcFormat)
    {
        if (t == null) return;
        var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
        if (importer == null) return;

        importer.textureType = type;
        if (type != TextureImporterType.NormalMap) importer.sRGBTexture = sRGB;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = true;
        importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        importer.streamingMipmaps = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;   // other platforms choose their own format

        TextureImporterPlatformSettings pc = importer.GetPlatformTextureSettings("Standalone");
        pc.overridden = true;
        pc.maxTextureSize = Mathf.Max(importer.maxTextureSize, 4096);
        pc.format = pcFormat;
        importer.SetPlatformTextureSettings(pc);
        importer.SaveAndReimport();
    }

    Material BuildMaterial(Texture2D mask)
    {
        Shader shader = Shader.Find(AsphaltShader);
        if (shader == null) throw new System.InvalidOperationException("The shader '" + AsphaltShader + "' is missing.");

        string path = outputFolder + "/" + materialName + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else m.shader = shader;

        // Depth in UV units, so the relief stays physically sized when the tiling changes
        float amplitude = depthInCm * 0.01f / metresPerTile;

        m.SetTexture("_BaseMap", albedo);
        m.SetTexture("_NormalMap", normal);
        m.SetTexture("_HeightMap", height);
        m.SetTexture("_MaskMap", mask);
        m.SetTexture("_NoiseTex", Resources.Load<Texture2D>("ArenaNoise"));
        m.SetFloat("_TileMetres", metresPerTile);
        m.SetFloat("_POMAmplitude", height != null ? amplitude : 0f);

        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }
}
