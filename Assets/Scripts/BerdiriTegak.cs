using UnityEngine;

/// Marker di meja: karakter berdiri tegak lurus dari marker.
/// Marker di layar laptop/dinding: karakter tetap berdiri tegak menurut gravitasi, di depan marker.
public class BerdiriTegak : MonoBehaviour
{
    public float jarakDepan = .045f, turun = .05f; // meter, dipakai saat marker tegak

    void LateUpdate()
    {
        var marker = transform.parent;
        if (marker == null) return;
        bool mendatar = Vector3.Dot(marker.up, Vector3.up) > .6f;
        var depan = Vector3.ProjectOnPlane(marker.up, Vector3.up);
        if (mendatar || depan.sqrMagnitude < .01f)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            return;
        }
        depan.Normalize();
        transform.SetPositionAndRotation(marker.position + depan * jarakDepan + Vector3.down * turun, Quaternion.LookRotation(-depan, Vector3.up));
    }
}
