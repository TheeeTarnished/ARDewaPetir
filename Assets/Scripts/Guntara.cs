using UnityEngine;

/// Menggerakkan Guntara: melayang, menoleh, dan memanggil petir ke ujung tombaknya.
/// Petir menyambar sendiri setiap beberapa detik, atau langsung saat ia disentuh.
public class Guntara : MonoBehaviour
{
    public Transform badan, kepala, lenganKiri, lenganKanan, ujungTombak;
    public LineRenderer[] kilat;
    public Light cahayaKilat;
    public AudioSource suara;
    public float jedaPetir = 5f;
    public float tinggiLangit = 1.3f; // satuan lokal model, di atas ujung tombak

    const float DurasiAngkat = .35f, DurasiKilat = .55f, DurasiTurun = .5f;
    float waktuPetir = -1f, hitungMundur = 2f, intensitas, angkat, dasarLengan;
    bool sudahMenyambar;
    Vector3 posisiAwal;

    void Awake()
    {
        posisiAwal = transform.localPosition;
        dasarLengan = lenganKanan.localPosition.y;
        intensitas = cahayaKilat.intensity;
        Padamkan();
    }

    public void Sambar(bool denganSuara)
    {
        if (waktuPetir >= 0f && waktuPetir < DurasiAngkat + DurasiKilat)
        {
            // Petir otomatis sedang berlangsung: cukup nyalakan suaranya.
            if (denganSuara && suara.mute) { suara.mute = false; if (sudahMenyambar) suara.Play(); }
            return;
        }
        waktuPetir = angkat * DurasiAngkat; // lanjut dari posisi lengan sekarang
        sudahMenyambar = false;
        suara.mute = !denganSuara;
    }

    void Update()
    {
        float t = Time.time;
        transform.localPosition = posisiAwal + Vector3.up * (Mathf.Sin(t * 1.6f) * .03f * transform.localScale.y);
        kepala.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f, Mathf.Sin(t * .7f) * 12f, 0f);
        badan.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.6f) * 1f);
        lenganKiri.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.6f) * 6f, 0f, 0f);

        hitungMundur -= Time.deltaTime;
        if (hitungMundur <= 0f) Sambar(false);
        AnimasiPetir();
    }

    void AnimasiPetir()
    {
        if (waktuPetir < 0f) return;
        waktuPetir += Time.deltaTime;
        hitungMundur = jedaPetir;

        float akhirKilat = DurasiAngkat + DurasiKilat;
        angkat = waktuPetir < akhirKilat ? Mathf.SmoothStep(0, 1, waktuPetir / DurasiAngkat)
                                               : Mathf.SmoothStep(1, 0, (waktuPetir - akhirKilat) / DurasiTurun);
        lenganKanan.localPosition = new Vector3(lenganKanan.localPosition.x, dasarLengan + angkat * .16f, lenganKanan.localPosition.z);

        bool menyala = waktuPetir >= DurasiAngkat && waktuPetir < akhirKilat;
        if (menyala && !sudahMenyambar)
        {
            sudahMenyambar = true;
            if (!suara.mute) suara.Play();
        }
        if (menyala) GambarKilat(); else Padamkan();
        if (waktuPetir >= akhirKilat + DurasiTurun) waktuPetir = -1f;
    }

    void GambarKilat()
    {
        float skala = transform.lossyScale.y;
        Vector3 bawah = ujungTombak.position, atas = bawah + transform.up * (tinggiLangit * skala);
        foreach (var garis in kilat)
        {
            garis.enabled = Random.value > .2f; // berkedip
            garis.widthMultiplier = Random.Range(.012f, .035f) * skala;
            int n = garis.positionCount;
            var geserLangit = transform.right * (Random.Range(-.3f, .3f) * skala);
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f);
                var acak = Random.insideUnitSphere * (.09f * skala * Mathf.Sin(k * Mathf.PI));
                garis.SetPosition(i, Vector3.Lerp(bawah, atas + geserLangit, k) + acak);
            }
        }
        cahayaKilat.enabled = true;
        cahayaKilat.intensity = intensitas * Random.Range(.4f, 1f);
    }

    void Padamkan()
    {
        foreach (var garis in kilat) garis.enabled = false;
        cahayaKilat.enabled = false;
    }
}
