using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.ARFoundation;

/// Menguji alur lengkap di XR Simulation: marker terdeteksi -> tata surya muncul -> planet disentuh -> marker hilang.
public class UjiDeteksiMarker
{
    static IEnumerator Foto(string nama)
    {
        var kamera = Camera.main; var canvas = Object.FindFirstObjectByType<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = kamera; canvas.planeDistance = .05f;
        var rt = new RenderTexture(810, 1440, 24) { antiAliasing = 4 };
        kamera.targetTexture = rt; yield return null; yield return null; yield return null;
        RenderTexture.active = rt; var t = new Texture2D(810, 1440, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 810, 1440), 0, 0); t.Apply();
        RenderTexture.active = null; kamera.targetTexture = null; canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        Directory.CreateDirectory("Logs/Foto"); File.WriteAllBytes($"Logs/Foto/{nama}.png", t.EncodeToPNG());
    }

    [UnityTest]
    public IEnumerator MarkerMemunculkanTataSurya()
    {
        yield return SceneManager.LoadSceneAsync("ARMarker");
        yield return null;
        var petunjuk = GameObject.Find("PanelPetunjuk");
        Assert.IsTrue(petunjuk != null && petunjuk.activeSelf, "Petunjuk harus tampil sebelum marker terdeteksi");

        var mgr = Object.FindFirstObjectByType<ARTrackedImageManager>();
        for (float t = 0; t < 20 && mgr.trackables.count == 0; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(1, mgr.trackables.count, "Marker harus terdeteksi tepat satu kali");
        ARTrackedImage marker = null; foreach (var m in mgr.trackables) marker = m;
        Assert.AreEqual("MarkerTataSurya", marker.referenceImage.name);

        yield return new WaitForSeconds(2f);
        Assert.IsFalse(petunjuk.activeSelf, "Petunjuk harus hilang setelah marker terdeteksi");
        Assert.AreEqual(1f, marker.transform.localScale.x, .01f, "Objek harus sudah berukuran penuh");
        Assert.AreEqual(9, marker.GetComponentsInChildren<SphereCollider>().Length, "Matahari + 8 planet");
        // Objek harus tampak tepat di atas marker dari sudut pandang kamera.
        Transform asli = null, kameraSimulasi = null;
        foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>()) if (r.name == "Marker" && r.gameObject.scene.IsValid()) asli = r.transform;
        foreach (var c in Resources.FindObjectsOfTypeAll<Camera>()) if (c.name == "SimulationCamera" && c.gameObject.scene.IsValid()) kameraSimulasi = c.transform;
        Assert.Less(Vector3.Distance(Camera.main.transform.InverseTransformPoint(marker.transform.position),
            kameraSimulasi.InverseTransformPoint(asli.position)), .005f, "Posisi objek terhadap kamera harus sama dengan marker asli");
        yield return Foto("1_muncul");

        var bumi = marker.transform.Find("Pusat/Orbit Bumi"); var awal = bumi.localRotation;
        yield return new WaitForSeconds(1f);
        Assert.Greater(Quaternion.Angle(awal, bumi.localRotation), 20f, "Bumi harus mengorbit");

        // sentuh Jupiter
        var jupiter = marker.transform.Find("Pusat/Orbit Jupiter/Kemiringan/Jupiter");
        Physics.SyncTransforms();
        GameObject.Find("PengaturMarker").SendMessage("PilihPlanet", (Vector2)Camera.main.WorldToScreenPoint(jupiter.position));
        var info = GameObject.Find("PanelInfo");
        Assert.IsNotNull(info, "Panel info harus muncul saat planet disentuh");
        StringAssert.Contains("Jupiter", info.GetComponentInChildren<UnityEngine.UI.Text>().text);
        yield return Foto("2_info");

        // marker digeser: objek harus ikut
        asli.position += new Vector3(.08f, 0, .05f);
        yield return new WaitForSeconds(1f);
        Assert.Less(Vector3.Distance(marker.transform.position, asli.position), .005f, "Objek harus mengikuti marker yang digeser");

        // marker keluar dari pandangan kamera
        asli.position += Vector3.right * 5f;
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(petunjuk.activeSelf, "Petunjuk harus tampil lagi setelah marker hilang");
    }
}
