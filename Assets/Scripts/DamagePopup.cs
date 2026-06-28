using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    [SerializeField] private float moveSpeedY = 1.5f;  // Kecepatan melayang ke atas
    [SerializeField] private float fadeDuration = 0.4f;  // Durasi efek memudar
    [SerializeField] private float lifetime = 0.8f;      // Total waktu aktif sebelum hancur

    private Color textColor;
    private float timer;

    // Komponen referensi internal untuk mendeteksi berbagai jenis teks
    private TextMeshPro tmpWorld;
    private TextMeshProUGUI tmpCanvas;
    private TextMesh legacyText;

    // --- MEKANIK DETEKSI TEKS BERLAPIS (MENCEGAH BUG 'SAMPLE TEXT') ---
    public void Setup(string text, Color color)
    {
        timer = lifetime;
        textColor = color;

        // Cek 1: Deteksi komponen TextMeshPro (World Space - Standar RPG)
        tmpWorld = GetComponent<TextMeshPro>();
        if (tmpWorld != null)
        {
            tmpWorld.text = text;
            tmpWorld.color = color;
            return;
        }

        // Cek 2: Deteksi komponen TextMeshProUGUI (Canvas UI - Jika salah membuat prefab)
        tmpCanvas = GetComponentInChildren<TextMeshProUGUI>();
        if (tmpCanvas != null)
        {
            tmpCanvas.text = text;
            tmpCanvas.color = color;
            return;
        }

        // Cek 3: Deteksi komponen legacy TextMesh (3D Text bawaan Unity lama)
        legacyText = GetComponent<TextMesh>();
        if (legacyText != null)
        {
            legacyText.text = text;
            legacyText.color = color;
        }
    }

    private void Update()
    {
        // Teks melayang ke atas secara perlahan
        transform.position += new Vector3(0f, moveSpeedY * Time.deltaTime, 0f);

        timer -= Time.deltaTime;

        // Efek memudar (Fade Out) sebelum objek dihancurkan
        if (timer <= fadeDuration)
        {
            textColor.a = Mathf.Lerp(0f, 1f, timer / fadeDuration);

            // Terapkan transparansi warna ke komponen teks yang aktif
            if (tmpWorld != null) tmpWorld.color = textColor;
            else if (tmpCanvas != null) tmpCanvas.color = textColor;
            else if (legacyText != null) legacyText.color = textColor;
        }

        if (timer <= 0)
        {
            Destroy(gameObject);
        }
    }
}