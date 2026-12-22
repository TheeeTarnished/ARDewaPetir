using UnityEngine;

/// Membuat label selalu menghadap kamera dan berada di atas induknya.
public class HadapKamera : MonoBehaviour
{
    public Transform target;
    public float tinggi;

    void LateUpdate()
    {
        var kamera = Camera.main;
        if (kamera == null) return;
        if (target != null)
            transform.position = target.position + transform.parent.up * (tinggi * transform.parent.lossyScale.y);
        transform.rotation = kamera.transform.rotation;
    }
}
