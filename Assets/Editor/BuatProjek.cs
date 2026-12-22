using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
using UnityEngine.XR.Simulation;

public static class BuatProjek
{
    const float LebarMarker = 0.2f; // 600 px, skala cetak 40 mm = 120 px -> 200 mm
    const string ScenePath = "Assets/Scenes/ARMarker.unity";

    class P
    {
        public string nama, fakta; public float jarak, jari, revolusi, rotasi, miring;
        public P(string n, float j, float r, float rev, float rot, float m, string f)
        { nama = n; jarak = j; jari = r; revolusi = rev; rotasi = rot; miring = m; fakta = f; }
    }

    // Jarak & ukuran disederhanakan supaya muat di atas marker; urutan dan arah putar sesuai aslinya.
    static readonly P[] Planet =
    {
        new P("Merkurius", .032f, .0032f, 5f, 12f, 0f, "Planet terkecil dan paling dekat dengan Matahari. Satu tahunnya hanya 88 hari Bumi."),
        new P("Venus", .045f, .0050f, 8f, -16f, 3f, "Planet terpanas, sekitar 465 °C. Arah rotasinya berlawanan dengan kebanyakan planet."),
        new P("Bumi", .061f, .0054f, 10f, 4f, 23f, "Satu-satunya planet yang diketahui memiliki kehidupan. Punya satu satelit alami, Bulan."),
        new P("Mars", .078f, .0042f, 14f, 4f, 25f, "Disebut planet merah karena permukaannya mengandung besi oksida (karat)."),
        new P("Jupiter", .097f, .0098f, 24f, 2f, 3f, "Planet terbesar. Bintik Merah Raksasanya adalah badai yang lebih besar dari Bumi."),
        new P("Saturnus", .125f, .0080f, 34f, 2f, 27f, "Terkenal dengan cincinnya, yang sebagian besar tersusun dari bongkahan es."),
        new P("Uranus", .150f, .0064f, 48f, -3f, 82f, "Porosnya miring sekitar 98°, sehingga planet ini seperti berputar sambil rebahan."),
        new P("Neptunus", .168f, .0062f, 60f, 3f, 28f, "Planet terjauh dari Matahari. Satu tahunnya sekitar 165 tahun Bumi."),
    };

    static Font Huruf => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public static void Buat()
    {
        AturTekstur();
        AturPlayerDanXR();
        var pustaka = BuatPustakaMarker();
        var prefab = BuatTataSurya();
        BuatScene(pustaka, prefab);
        BuatLingkunganSimulasi();
        AssetDatabase.SaveAssets();
        Debug.Log("BUAT_SELESAI");
    }

    static void AturTekstur()
    {
        AssetDatabase.Refresh();
        foreach (var f in new[] { "Cahaya", "CincinSaturnus" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"Assets/Textures/{f}.png");
            ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport();
        }
        var m = (TextureImporter)AssetImporter.GetAtPath("Assets/Marker/Marker.jpg");
        m.npotScale = TextureImporterNPOTScale.None; m.isReadable = true; m.mipmapEnabled = false;
        m.textureCompression = TextureImporterCompression.Uncompressed; m.SaveAndReimport();
    }

    static void AturPlayerDanXR()
    {
        PlayerSettings.companyName = "TheeeTarnished";
        PlayerSettings.productName = "AR Tata Surya";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        foreach (var t in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android })
        {
            PlayerSettings.SetApplicationIdentifier(t, "com.theeetarnished.artatasurya");
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP);
        }
        // Wajib ada SEBELUM build batch; tanpa ini plugin ARKit dan gambar marker tidak ikut ke project Xcode.
        PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.iOS, "UNITY_XR_ARKIT_LOADER_ENABLED");
        PlayerSettings.iOS.cameraUsageDescription = "Kamera digunakan untuk mendeteksi marker AR";
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

        // Input System (New) saja
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        ps.FindProperty("activeInputHandler").intValue = 1; ps.ApplyModifiedPropertiesWithoutUndo();

        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget per) || per == null)
        {
            Directory.CreateDirectory("Assets/XR");
            per = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, per, true);
        }
        foreach (var (grup, loader) in new[] {
            (BuildTargetGroup.iOS, "UnityEngine.XR.ARKit.ARKitLoader"),
            (BuildTargetGroup.Android, "UnityEngine.XR.ARCore.ARCoreLoader"),
            (BuildTargetGroup.Standalone, "UnityEngine.XR.Simulation.SimulationLoader") })
        {
            if (!per.HasManagerSettingsForBuildTarget(grup)) per.CreateDefaultManagerSettingsForBuildTarget(grup);
            var mgr = per.ManagerSettingsForBuildTarget(grup);
            if (!mgr.activeLoaders.Any(l => l.GetType().FullName == loader) && !XRPackageMetadataStore.AssignLoader(mgr, loader, grup))
                throw new Exception("Gagal memasang " + loader);
            EditorUtility.SetDirty(mgr);
        }
        EditorUtility.SetDirty(per);
    }

    static XRReferenceImageLibrary BuatPustakaMarker()
    {
        const string path = "Assets/Marker/PustakaMarker.asset";
        AssetDatabase.DeleteAsset(path);
        var lib = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
        AssetDatabase.CreateAsset(lib, path);
        lib.Add();
        lib.SetTexture(0, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Marker/Marker.jpg"), true);
        lib.SetName(0, "MarkerTataSurya");
        lib.SetSpecifySize(0, true);
        lib.SetSize(0, new Vector2(LebarMarker, LebarMarker));
        EditorUtility.SetDirty(lib);
        return lib;
    }

    static Material Mat(string nama, string shader, string tekstur = null, Action<Material> atur = null)
    {
        var path = $"Assets/Materials/{nama}.mat";
        AssetDatabase.DeleteAsset(path);
        var s = Shader.Find(shader); if (s == null) throw new Exception("Shader hilang: " + shader);
        var m = new Material(s);
        if (tekstur != null) m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/{tekstur}.png");
        atur?.Invoke(m);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Transform Kosong(string nama, Transform induk, Vector3 pos = default)
    {
        var t = new GameObject(nama).transform; t.SetParent(induk, false); t.localPosition = pos; return t;
    }

    static Transform Bola(string nama, Transform induk, Vector3 pos, float jari, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); g.name = nama;
        g.transform.SetParent(induk, false); g.transform.localPosition = pos; g.transform.localScale = Vector3.one * jari * 2;
        var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        g.GetComponent<SphereCollider>().radius = Mathf.Max(.5f, .008f / (jari * 2)); // planet kecil tetap mudah disentuh
        return g.transform;
    }

    static void Info(Transform t, string nama, string fakta)
    { var i = t.gameObject.AddComponent<InfoPlanet>(); i.nama = nama; i.fakta = fakta; }

    static void Label(Transform induk, Transform target, string teks, float tinggi)
    {
        var t = Kosong("Label " + teks, induk);
        var tm = t.gameObject.AddComponent<TextMesh>();
        tm.text = teks; tm.font = Huruf; tm.fontSize = 60; tm.characterSize = .0017f; tm.anchor = TextAnchor.LowerCenter;
        tm.color = Color.white; t.GetComponent<MeshRenderer>().sharedMaterial = Huruf.material;
        t.GetComponent<MeshRenderer>().sortingOrder = 2;
        // bayangan hitam agar tulisan terbaca di atas marker yang ramai
        foreach (var geser in new[] { new Vector3(.0005f, -.0005f), new Vector3(-.0005f, .0005f), new Vector3(.0005f, .0005f), new Vector3(-.0005f, -.0005f) })
        {
            var b = Kosong("Bayangan", t, geser); var tb = b.gameObject.AddComponent<TextMesh>();
            tb.text = teks; tb.font = Huruf; tb.fontSize = 60; tb.characterSize = .0017f; tb.anchor = TextAnchor.LowerCenter; tb.color = new Color(0, 0, 0, .85f);
            var rb = b.GetComponent<MeshRenderer>(); rb.sharedMaterial = Huruf.material; rb.sortingOrder = 1;
        }
        var h = t.gameObject.AddComponent<HadapKamera>(); h.target = target; h.tinggi = tinggi;
    }

    static GameObject BuatTataSurya()
    {
        var root = new GameObject("TataSurya").transform;
        root.gameObject.AddComponent<MunculPerlahan>();
        var pusat = Kosong("Pusat", root, new Vector3(0, .05f, 0)); // melayang 5 cm di atas marker

        var matahari = Bola("Matahari", pusat, Vector3.zero, .019f, Mat("Matahari", "Unlit/Texture", "Matahari"));
        Info(matahari, "Matahari", "Bintang di pusat tata surya. Massanya sekitar 99,8% dari seluruh massa tata surya.");
        var putar = pusat.gameObject.AddComponent<Orbit>(); putar.detikRevolusi = 0; putar.planet = matahari; putar.detikRotasi = 25;

        var cahaya = Kosong("Cahaya", pusat).gameObject.AddComponent<Light>();
        cahaya.type = LightType.Point; cahaya.range = 3f; cahaya.intensity = 1.6f; cahaya.color = new Color(1f, .96f, .88f); cahaya.renderMode = LightRenderMode.ForcePixel;

        var kilau = GameObject.CreatePrimitive(PrimitiveType.Quad); kilau.name = "Kilau"; UnityEngine.Object.DestroyImmediate(kilau.GetComponent<Collider>());
        kilau.transform.SetParent(pusat, false); kilau.transform.localScale = Vector3.one * .085f;
        kilau.GetComponent<MeshRenderer>().sharedMaterial = Mat("Kilau", "Legacy Shaders/Particles/Additive", "Cahaya", m => m.SetColor("_TintColor", new Color(.5f, .5f, .5f, .35f)));
        kilau.AddComponent<HadapKamera>();

        var matGaris = Mat("GarisOrbit", "Sprites/Default");
        var rng = new System.Random(7);
        for (int i = 0; i < Planet.Length; i++)
        {
            var p = Planet[i];
            var garis = Kosong("Garis " + p.nama, pusat).gameObject.AddComponent<LineRenderer>();
            garis.useWorldSpace = false; garis.loop = true; garis.positionCount = 96; garis.widthMultiplier = .0006f; garis.sharedMaterial = matGaris;
            garis.startColor = garis.endColor = new Color(1, 1, 1, .55f); garis.shadowCastingMode = ShadowCastingMode.Off;
            for (int k = 0; k < 96; k++) { float a = k / 96f * Mathf.PI * 2; garis.SetPosition(k, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * p.jarak); }

            var poros = Kosong("Orbit " + p.nama, pusat);
            poros.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            var miring = Kosong("Kemiringan", poros, new Vector3(p.jarak, 0, 0)); miring.localRotation = Quaternion.Euler(0, 0, -p.miring);
            var planet = Bola(p.nama, miring, Vector3.zero, p.jari, Mat(p.nama, "Standard", p.nama, m => { m.SetFloat("_Glossiness", .1f); }));
            Info(planet, p.nama, p.fakta);
            var o = poros.gameObject.AddComponent<Orbit>(); o.planet = planet; o.detikRevolusi = p.revolusi; o.detikRotasi = p.rotasi;

            if (p.nama == "Bumi")
            {
                var porosBulan = Kosong("Orbit Bulan", poros, new Vector3(p.jarak, 0, 0));
                var bulan = Bola("Bulan", porosBulan, new Vector3(.0098f, 0, 0), .0015f, Mat("Bulan", "Standard", "Bulan", m => m.SetFloat("_Glossiness", 0)));
                UnityEngine.Object.DestroyImmediate(bulan.GetComponent<Collider>());
                porosBulan.gameObject.AddComponent<Orbit>().detikRevolusi = 3f;
            }
            if (p.nama == "Saturnus")
            {
                var c = new GameObject("Cincin", typeof(MeshFilter), typeof(MeshRenderer)); c.transform.SetParent(miring, false);
                c.GetComponent<MeshFilter>().sharedMesh = MeshCincin(p.jari * 1.25f, p.jari * 2.2f);
                c.GetComponent<MeshRenderer>().sharedMaterial = Mat("CincinSaturnus", "Sprites/Default", "CincinSaturnus");
            }
            Label(root, planet, p.nama, p.jari + .003f);
        }
        Label(root, matahari, "Matahari", .023f);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, "Assets/Prefabs/TataSurya.prefab");
        UnityEngine.Object.DestroyImmediate(root.gameObject);
        return prefab;
    }

    static Mesh MeshCincin(float dalam, float luar)
    {
        const int n = 72; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var w = new List<Color>();
        for (int i = 0; i <= n; i++)
        {
            float a = i / (float)n * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            v.Add(d * dalam); v.Add(d * luar); uv.Add(new Vector2(0, .5f)); uv.Add(new Vector2(1, .5f)); w.Add(Color.white); w.Add(Color.white);
            if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); }
        }
        var m = new Mesh { name = "Cincin" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(w); m.SetTriangles(t, 0); m.RecalculateBounds();
        AssetDatabase.DeleteAsset("Assets/Prefabs/Cincin.asset"); AssetDatabase.CreateAsset(m, "Assets/Prefabs/Cincin.asset");
        return m;
    }

    static void BuatScene(XRReferenceImageLibrary pustaka, GameObject prefab)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.62f, .63f, .68f);
        RenderSettings.skybox = null; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

        if (!EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session")) throw new Exception("AR Session gagal dibuat");
        if (!EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)")) throw new Exception("XR Origin gagal dibuat");
        var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
        origin.CameraYOffset = 0f; origin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
        origin.Camera.tag = "MainCamera"; origin.Camera.nearClipPlane = .02f; origin.Camera.farClipPlane = 20f;

        var mgr = origin.gameObject.AddComponent<ARTrackedImageManager>();
        mgr.referenceLibrary = pustaka; mgr.trackedImagePrefab = prefab; mgr.requestedMaxNumberOfMovingImages = 1;

        // UI
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = canvas.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1080, 1920);
        var petunjuk = Panel(canvas.transform, "PanelPetunjuk", 1f, -220, 150, out var tp); tp.text = "Arahkan kamera ke marker"; tp.alignment = TextAnchor.MiddleCenter;
        var info = Panel(canvas.transform, "PanelInfo", 0f, 220, 330, out var ti); info.SetActive(false);

        var g = new GameObject("PengaturMarker"); g.SetActive(false);
        var pm = g.AddComponent<PengaturMarker>();
        pm.trackedImageManager = mgr; pm.kamera = origin.Camera; pm.panelPetunjuk = petunjuk; pm.panelInfo = info; pm.teksInfo = ti;
        g.SetActive(true);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    static GameObject Panel(Transform induk, string nama, float y, float posY, float tinggi, out Text teks)
    {
        var g = new GameObject(nama, typeof(RectTransform), typeof(Image)); g.transform.SetParent(induk, false);
        var r = (RectTransform)g.transform; r.anchorMin = new Vector2(.06f, y); r.anchorMax = new Vector2(.94f, y); r.pivot = new Vector2(.5f, y);
        r.anchoredPosition = new Vector2(0, posY); r.sizeDelta = new Vector2(0, tinggi);
        var im = g.GetComponent<Image>(); im.color = new Color(.04f, .06f, .14f, .82f); im.raycastTarget = false;
        im.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"); im.type = Image.Type.Sliced;
        var tg = new GameObject("Teks", typeof(RectTransform), typeof(Text)); tg.transform.SetParent(g.transform, false);
        var tr = (RectTransform)tg.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(40, 24); tr.offsetMax = new Vector2(-40, -24);
        teks = tg.GetComponent<Text>(); teks.font = Huruf; teks.fontSize = 46; teks.color = Color.white; teks.alignment = TextAnchor.MiddleLeft; teks.raycastTarget = false; teks.supportRichText = true;
        return g;
    }

    // Ruangan tiruan untuk menguji marker di Editor (XR Simulation).
    static void BuatLingkunganSimulasi()
    {
        Directory.CreateDirectory("Assets/Simulasi"); AssetDatabase.Refresh();
        var root = new GameObject("MejaMarker"); var env = root.AddComponent(typeof(SimulationLoader).Assembly.GetType("UnityEngine.XR.Simulation.SimulationEnvironment"));
        var so = new SerializedObject(env);
        so.FindProperty("m_CameraStartingPose").FindPropertyRelative("position").vector3Value = new Vector3(0, .42f, -.40f);
        so.FindProperty("m_CameraStartingPose").FindPropertyRelative("rotation").quaternionValue = Quaternion.Euler(43, 0, 0);
        so.FindProperty("m_CameraMovementBounds").boundsValue = new Bounds(Vector3.up, Vector3.one * 4);
        so.ApplyModifiedPropertiesWithoutUndo();
        var meja = GameObject.CreatePrimitive(PrimitiveType.Cube); meja.name = "Meja"; meja.transform.SetParent(root.transform);
        meja.transform.localPosition = new Vector3(0, -.021f, 0); meja.transform.localScale = new Vector3(1.4f, .04f, 1.1f);
        var mm = Mat("Meja", "Unlit/Color", null, m => m.color = new Color(.36f, .27f, .20f)); meja.GetComponent<MeshRenderer>().sharedMaterial = mm;
        var img = new GameObject("Marker", typeof(MeshFilter), typeof(MeshRenderer)); img.transform.SetParent(root.transform);
        var sti = img.AddComponent<SimulatedTrackedImage>(); var s2 = new SerializedObject(sti);
        s2.FindProperty("m_Image").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Marker/Marker.jpg");
        s2.FindProperty("m_ImagePhysicalSizeMeters").vector2Value = new Vector2(LebarMarker, LebarMarker);
        s2.ApplyModifiedProperties();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Simulasi/MejaMarker.prefab");
        AssetDatabase.SetLabels(prefab, new[] { "XRSimulationEnvironment" }.Concat(AssetDatabase.GetLabels(prefab)).Distinct().ToArray());
        UnityEngine.Object.DestroyImmediate(root);

        var tipe = typeof(SimulationLoader).Assembly.GetType("UnityEngine.XR.Simulation.XRSimulationPreferences");
        var inst = (ScriptableObject)tipe.GetProperty("Instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.FlattenHierarchy).GetValue(null);
        var s3 = new SerializedObject(inst); s3.FindProperty("m_EnvironmentPrefab").objectReferenceValue = prefab; s3.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(inst);
    }
}
