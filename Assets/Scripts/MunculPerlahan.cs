using UnityEngine;

/// Membesarkan objek dari nol setiap kali marker mulai terdeteksi.
public class MunculPerlahan : MonoBehaviour
{
    public float durasi = 1.2f;
    float waktu;

    void OnEnable()
    {
        waktu = 0f;
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        if (waktu >= durasi) return;
        waktu += Time.deltaTime;
        transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, waktu / durasi);
    }
}
