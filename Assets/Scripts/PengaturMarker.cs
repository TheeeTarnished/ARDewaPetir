using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// Menampilkan petunjuk sampai marker terdeteksi, lalu menampilkan info planet yang disentuh.
/// Objek 3D-nya sendiri dimunculkan oleh ARTrackedImageManager (Tracked Image Prefab).
public class PengaturMarker : MonoBehaviour
{
    public ARTrackedImageManager trackedImageManager;
    public Camera kamera;
    public GameObject panelPetunjuk;
    public GameObject panelInfo;
    public Text teksInfo;

    void OnEnable() => trackedImageManager.trackablesChanged.AddListener(SaatMarkerBerubah);
    void OnDisable() => trackedImageManager.trackablesChanged.RemoveListener(SaatMarkerBerubah);

    void SaatMarkerBerubah(ARTrackablesChangedEventArgs<ARTrackedImage> _)
    {
        bool terlihat = false, adaObjek = false;
        foreach (var marker in trackedImageManager.trackables)
        {
            // Limited = marker lepas dari pandangan kamera. Objek tetap ditampilkan di posisi
            // terakhirnya supaya planet bisa dilihat dari dekat.
            bool tampil = marker.trackingState != TrackingState.None;
            marker.gameObject.SetActive(tampil);
            adaObjek |= tampil;
            terlihat |= marker.trackingState == TrackingState.Tracking;
        }

        panelPetunjuk.SetActive(!terlihat);
        if (!adaObjek) panelInfo.SetActive(false);
    }

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame)
            PilihPlanet(pointer.position.ReadValue());
    }

    public void PilihPlanet(Vector2 posisiLayar)
    {
        InfoPlanet info = null;
        if (Physics.Raycast(kamera.ScreenPointToRay(posisiLayar), out var kena))
            info = kena.collider.GetComponent<InfoPlanet>();

        panelInfo.SetActive(info != null);
        if (info != null) teksInfo.text = $"<b>{info.nama}</b>\n{info.fakta}";
    }
}
