using UnityEngine;

/// Memutar planet mengelilingi matahari (revolusi) dan pada porosnya (rotasi).
/// Dipasang pada poros orbit; planetnya adalah anak dari poros ini.
public class Orbit : MonoBehaviour
{
    public Transform planet;
    public float detikRevolusi = 10f; // 0 = tidak mengorbit
    public float detikRotasi = 4f;    // negatif = berputar terbalik

    void Update()
    {
        if (detikRevolusi != 0f)
            transform.Rotate(0f, -360f / detikRevolusi * Time.deltaTime, 0f, Space.Self);
        if (planet != null && detikRotasi != 0f)
            planet.Rotate(0f, -360f / detikRotasi * Time.deltaTime, 0f, Space.Self);
    }
}
