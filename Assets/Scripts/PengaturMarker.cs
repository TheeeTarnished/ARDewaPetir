using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// Menampilkan petunjuk sampai marker terdeteksi, dan memanggil petir saat tokohnya disentuh.
/// Objek 3D-nya sendiri dimunculkan oleh ARTrackedImageManager (Tracked Image Prefab).
public class PengaturMarker : MonoBehaviour
{
    public ARTrackedImageManager trackedImageManager;
    public Camera kamera;
    public GameObject panelPetunjuk;

    void OnEnable() => trackedImageManager.trackablesChanged.AddListener(SaatMarkerBerubah);
    void OnDisable() => trackedImageManager.trackablesChanged.RemoveListener(SaatMarkerBerubah);

    void SaatMarkerBerubah(ARTrackablesChangedEventArgs<ARTrackedImage> _)
    {
        bool terlihat = false;
        foreach (var marker in trackedImageManager.trackables)
        {
            // Limited = marker lepas dari pandangan kamera. Objek tetap ditampilkan di posisi
            // terakhirnya supaya tokohnya bisa dilihat dari dekat.
            marker.gameObject.SetActive(marker.trackingState != TrackingState.None);
            terlihat |= marker.trackingState == TrackingState.Tracking;
        }

        panelPetunjuk.SetActive(!terlihat);
    }

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer != null && pointer.press.wasPressedThisFrame)
            Sentuh(pointer.position.ReadValue());
    }

    public void Sentuh(Vector2 posisiLayar)
    {
        if (!Physics.Raycast(kamera.ScreenPointToRay(posisiLayar), out var kena)) return;
        var tokoh = kena.collider.GetComponentInParent<DewaPetir>();
        if (tokoh != null) tokoh.Sambar(true);
    }
}
