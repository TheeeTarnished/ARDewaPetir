using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.ARFoundation;

/// Menguji alur lengkap di XR Simulation: marker terdeteksi -> Guntara muncul -> disentuh, petir menyambar -> marker hilang.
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
    public IEnumerator QRMemunculkanGuntara()
    {
        yield return SceneManager.LoadSceneAsync("ARMarker");
        yield return null;
        var petunjuk = GameObject.Find("PanelPetunjuk");
        Assert.IsTrue(petunjuk != null && petunjuk.activeSelf, "Petunjuk harus tampil sebelum marker terdeteksi");

        var mgr = Object.FindFirstObjectByType<ARTrackedImageManager>();
        for (float t = 0; t < 20 && mgr.trackables.count == 0; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(1, mgr.trackables.count, "Marker harus terdeteksi tepat satu kali");
        ARTrackedImage marker = null; foreach (var m in mgr.trackables) marker = m;
        Assert.AreEqual("MarkerQR", marker.referenceImage.name);

        yield return new WaitForSeconds(2f);
        Assert.IsFalse(petunjuk.activeSelf, "Petunjuk harus hilang setelah marker terdeteksi");
        Assert.AreEqual(1f, marker.transform.Find("Muncul").localScale.x, .01f, "Objek harus sudah berukuran penuh");
        // Objek harus tampak tepat di atas marker dari sudut pandang kamera.
        Transform asli = null, kameraSimulasi = null;
        foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>()) if (r.name == "Marker" && r.gameObject.scene.IsValid()) asli = r.transform;
        foreach (var c in Resources.FindObjectsOfTypeAll<Camera>()) if (c.name == "SimulationCamera" && c.gameObject.scene.IsValid()) kameraSimulasi = c.transform;
        Assert.Less(Vector3.Distance(Camera.main.transform.InverseTransformPoint(marker.transform.position),
            kameraSimulasi.InverseTransformPoint(asli.position)), .005f, "Posisi objek terhadap kamera harus sama dengan marker asli");
        yield return Foto("1_muncul");

        var guntara = marker.transform.Find("Muncul/Guntara");
        var kilat = guntara.GetComponentsInChildren<LineRenderer>();
        bool Menyala() { foreach (var k in kilat) if (k.enabled) return true; return false; }
        for (float t = 0; t < 4 && Menyala(); t += Time.deltaTime) yield return null; // tunggu petir otomatis selesai
        yield return new WaitForSeconds(1f);

        // sentuh Guntara
        Physics.SyncTransforms();
        GameObject.Find("PengaturMarker").SendMessage("Sentuh", (Vector2)Camera.main.WorldToScreenPoint(guntara.GetComponent<Collider>().bounds.center));
        var info = GameObject.Find("PanelInfo");
        Assert.IsNotNull(info, "Panel info harus muncul saat Guntara disentuh");
        bool menyambar = false;
        for (float t = 0; t < 2 && !menyambar; t += Time.deltaTime) { yield return null; menyambar = Menyala(); }
        Assert.IsTrue(menyambar, "Petir harus menyambar setelah disentuh");
        yield return Foto("2_petir");

        // marker digeser: objek harus ikut
        asli.position += new Vector3(.08f, 0, .05f);
        yield return new WaitForSeconds(1f);
        Assert.Less(Vector3.Distance(marker.transform.position, asli.position), .005f, "Objek harus mengikuti marker yang digeser");

        // marker di layar/dinding (tegak): Guntara tetap berdiri tegak dan menghadap ke arah marker menghadap
        asli.rotation = Quaternion.Euler(-90, 0, 0); asli.position = new Vector3(0, .1f, 0);
        yield return new WaitForSeconds(1f);
        Assert.Less(Vector3.Angle(marker.transform.up, Vector3.back), 2f);
        Assert.Less(Vector3.Angle(guntara.up, Vector3.up), 2f, "Guntara harus tetap berdiri tegak");
        yield return Foto("3_tegak");

        // marker keluar dari pandangan kamera
        asli.position += Vector3.right * 5f;
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(petunjuk.activeSelf, "Petunjuk harus tampil lagi setelah marker hilang");
    }
}
