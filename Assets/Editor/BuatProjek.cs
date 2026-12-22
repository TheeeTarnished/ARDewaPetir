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
    const float LebarMarker = 0.1f; // QR dicetak 10 x 10 cm (termasuk tepi putih)
    const string ScenePath = "Assets/Scenes/ARMarker.unity";

    static Font Huruf => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    public static void Buat()
    {
        AturTekstur();
        AturPlayerDanXR();
        var pustaka = BuatPustakaMarker();
        var prefab = BuatGuntara();
        BuatScene(pustaka, prefab);
        BuatLingkunganSimulasi();
        AssetDatabase.SaveAssets();
        Debug.Log("BUAT_SELESAI");
    }

    static void AturTekstur()
    {
        AssetDatabase.Refresh();
        var m = (TextureImporter)AssetImporter.GetAtPath("Assets/Marker/MarkerQR.png");
        m.npotScale = TextureImporterNPOTScale.None; m.isReadable = true; m.mipmapEnabled = false;
        m.textureCompression = TextureImporterCompression.Uncompressed; m.SaveAndReimport();
    }

    static void AturPlayerDanXR()
    {
        PlayerSettings.companyName = "TheeeTarnished";
        PlayerSettings.productName = "AR Guntara";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        foreach (var t in new[] { NamedBuildTarget.iOS, NamedBuildTarget.Android })
        {
            PlayerSettings.SetApplicationIdentifier(t, "com.theeetarnished.arguntara");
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
        lib.SetTexture(0, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Marker/MarkerQR.png"), true);
        lib.SetName(0, "MarkerQR");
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

    // nama material di Guntara.fbx -> (warna, kilap, emisi)
    static readonly Dictionary<string, (Color warna, float kilap, float emisi)> Warna = new()
    {
        ["Kulit"] = (new Color(.74f, .52f, .38f), .25f, 0), ["Zirah"] = (new Color(.10f, .46f, .48f), .65f, 0),
        ["Emas"] = (new Color(.95f, .72f, .25f), .7f, .08f), ["Awan"] = (new Color(.42f, .41f, .62f), .1f, 0),
        ["AwanTerang"] = (new Color(.66f, .67f, .84f), .1f, 0), ["Gelap"] = (new Color(.14f, .12f, .20f), .3f, 0),
        ["Petir"] = (new Color(.45f, .93f, 1f), .5f, .9f), ["Kayu"] = (new Color(.44f, .28f, .20f), .3f, 0),
        ["Putih"] = (Color.white, .5f, 0), ["Kain"] = (Color.white, .1f, 0),
    };

    static GameObject BuatGuntara()
    {
        AssetDatabase.Refresh();
        var bahan = Warna.ToDictionary(w => w.Key, w => Mat(w.Key, "Standard", w.Key == "Kain" ? "Kawung" : null, m =>
        {
            m.color = w.Value.warna; m.SetFloat("_Glossiness", w.Value.kilap);
            if (w.Value.emisi > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", w.Value.warna * w.Value.emisi); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        }));

        var root = new GameObject("GuntaraAR").transform;
        var muncul = Kosong("Muncul", root); muncul.gameObject.AddComponent<MunculPerlahan>();
        muncul.gameObject.AddComponent<BerdiriTegak>(); // di anak, karena posisi root diatur oleh pelacak marker
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Model/Guntara.fbx"));
        model.name = "Guntara"; var tm = model.transform; tm.SetParent(muncul, false);
        const float skala = .085f; // tinggi sekitar 16 cm
        tm.localScale = Vector3.one * skala; tm.localPosition = new Vector3(0, .022f, 0);
        tm.localRotation = Quaternion.Euler(0, 180, 0); // menghadap sisi bawah marker, ke arah pengguna

        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = r.sharedMaterials.Select(m => bahan[m.name]).ToArray();
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        var kotak = model.AddComponent<BoxCollider>(); kotak.center = new Vector3(0, .75f, 0); kotak.size = new Vector3(1f, 1.9f, .8f);

        Transform Bagian(string n) => tm.GetComponentsInChildren<Transform>().First(t => t.name == n);
        var g = model.AddComponent<Guntara>();
        g.badan = Bagian("Badan"); g.kepala = Bagian("Kepala"); g.lenganKiri = Bagian("LenganKiri"); g.lenganKanan = Bagian("LenganKanan");
        var mesh = g.lenganKanan.GetComponent<MeshFilter>().sharedMesh;
        g.ujungTombak = Kosong("UjungTombak", g.lenganKanan, mesh.vertices.OrderByDescending(v => v.y).First());

        var matKilat = Mat("Kilat", "Sprites/Default");
        g.kilat = Enumerable.Range(0, 3).Select(i =>
        {
            var l = Kosong("Kilat " + (i + 1), tm).gameObject.AddComponent<LineRenderer>();
            l.useWorldSpace = true; l.positionCount = 14; l.sharedMaterial = matKilat; l.numCornerVertices = 2; l.shadowCastingMode = ShadowCastingMode.Off;
            l.startColor = l.endColor = i == 0 ? Color.white : new Color(.45f, .93f, 1f, .85f); return l;
        }).ToArray();
        g.cahayaKilat = Kosong("CahayaKilat", g.ujungTombak).gameObject.AddComponent<Light>();
        g.cahayaKilat.type = LightType.Point; g.cahayaKilat.range = .5f; g.cahayaKilat.intensity = 2.5f; g.cahayaKilat.color = new Color(.6f, .92f, 1f);
        g.suara = model.AddComponent<AudioSource>(); g.suara.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Guntur.wav"); g.suara.playOnAwake = false; g.suara.spatialBlend = 0;

        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, "Assets/Prefabs/GuntaraAR.prefab");
        UnityEngine.Object.DestroyImmediate(root.gameObject);
        return prefab;
    }

    static void BuatScene(XRReferenceImageLibrary pustaka, GameObject prefab)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.50f, .51f, .56f);
        RenderSettings.skybox = null; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

        if (!EditorApplication.ExecuteMenuItem("GameObject/XR/AR Session")) throw new Exception("AR Session gagal dibuat");
        if (!EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (Mobile AR)")) throw new Exception("XR Origin gagal dibuat");
        var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
        origin.CameraYOffset = 0f; origin.CameraFloorOffsetObject.transform.localPosition = Vector3.zero;
        origin.Camera.tag = "MainCamera"; origin.Camera.nearClipPlane = .02f; origin.Camera.farClipPlane = 20f;

        var mgr = origin.gameObject.AddComponent<ARTrackedImageManager>();
        mgr.referenceLibrary = pustaka; mgr.trackedImagePrefab = prefab; mgr.requestedMaxNumberOfMovingImages = 1;

        var lampu = new GameObject("Lampu").AddComponent<Light>(); lampu.type = LightType.Directional; lampu.intensity = .95f;
        lampu.color = new Color(1f, .97f, .92f); lampu.transform.rotation = Quaternion.Euler(48, 28, 0);

        // UI
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = canvas.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1080, 1920);
        var petunjuk = Panel(canvas.transform, "PanelPetunjuk", 1f, -220, 150, out var tp); tp.text = "Arahkan kamera ke kode QR"; tp.alignment = TextAnchor.MiddleCenter;
        var info = Panel(canvas.transform, "PanelInfo", 0f, 220, 330, out var ti); ti.text = "<b>Guntara, Penjaga Badai</b>\nPenjaga langit yang lahir dari awan badai. Tombaknya memanggil petir setiap kali kamu menyentuhnya."; info.SetActive(false);

        var g = new GameObject("PengaturMarker"); g.SetActive(false);
        var pm = g.AddComponent<PengaturMarker>();
        pm.trackedImageManager = mgr; pm.kamera = origin.Camera; pm.panelPetunjuk = petunjuk; pm.panelInfo = info;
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
        so.FindProperty("m_CameraStartingPose").FindPropertyRelative("position").vector3Value = new Vector3(0, .37f, -.33f);
        so.FindProperty("m_CameraStartingPose").FindPropertyRelative("rotation").quaternionValue = Quaternion.Euler(43, 0, 0);
        so.FindProperty("m_CameraMovementBounds").boundsValue = new Bounds(Vector3.up, Vector3.one * 4);
        so.ApplyModifiedPropertiesWithoutUndo();
        var meja = GameObject.CreatePrimitive(PrimitiveType.Cube); meja.name = "Meja"; meja.transform.SetParent(root.transform);
        meja.transform.localPosition = new Vector3(0, -.021f, 0); meja.transform.localScale = new Vector3(1.4f, .04f, 1.1f);
        var mm = Mat("Meja", "Unlit/Color", null, m => m.color = new Color(.36f, .27f, .20f)); meja.GetComponent<MeshRenderer>().sharedMaterial = mm;
        var img = new GameObject("Marker", typeof(MeshFilter), typeof(MeshRenderer)); img.transform.SetParent(root.transform);
        var sti = img.AddComponent<SimulatedTrackedImage>(); var s2 = new SerializedObject(sti);
        s2.FindProperty("m_Image").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Marker/MarkerQR.png");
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
