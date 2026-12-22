using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// Menampilkan petunjuk sampai marker terdeteksi, lalu menampilkan info tokoh saat disentuh.
/// Objek 3D-nya sendiri dimunculkan oleh ARTrackedImageManager (Tracked Image Prefab).
public class PengaturMarker : MonoBehaviour
{
    public ARTrackedImageManager trackedImageManager;
    public Camera kamera;
    public GameObject panelPetunjuk;
    public GameObject panelInfo;

    void OnEnable() => trackedImageManager.trackablesChanged.AddListener(SaatMarkerBerubah);
    void OnDisable() => trackedImageManager.trackablesChanged.RemoveListener(SaatMarkerBerubah);

    void SaatMarkerBerubah(ARTrackablesChangedEventArgs<ARTrackedImage> _)
    {
        bool terlihat = false, adaObjek = false;
        foreach (var marker in trackedImageManager.trackables)
        {
            // Limited = marker lepas dari pandangan kamera. Objek tetap ditampilkan di posisi
            // terakhirnya supaya tokohnya bisa dilihat dari dekat.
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
            Sentuh(pointer.position.ReadValue());
    }

    public void Sentuh(Vector2 posisiLayar)
    {
        Guntara tokoh = null;
        if (Physics.Raycast(kamera.ScreenPointToRay(posisiLayar), out var kena))
            tokoh = kena.collider.GetComponentInParent<Guntara>();

        panelInfo.SetActive(tokoh != null);
        if (tokoh != null) tokoh.Sambar(true);
    }
}
