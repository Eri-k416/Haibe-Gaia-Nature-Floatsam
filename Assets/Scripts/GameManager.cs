using UnityEngine;
using UnityEngine.SceneManagement; // Diperlukan untuk memuat ulang scene/level

// --- SOLUSI ERROR AMBIGUOUS REFERENCE ---
// Menegaskan kepada compiler untuk menggunakan kelas Debug milik UnityEngine
using Debug = UnityEngine.Debug;
// ----------------------------------------

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Victory UI Panel")]
    [Tooltip("Tarik objek VictoryCanvas dari Hierarchy ke sini")]
    public GameObject victoryCanvas;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        // Matikan Canvas saat Awake
        DeactivateVictoryUI();
    }

    private void Start()
    {
        // Pengaman ganda: Pastikan Canvas mati saat awal Scene dimuat
        DeactivateVictoryUI();
    }

    private void DeactivateVictoryUI()
    {
        if (victoryCanvas != null)
        {
            victoryCanvas.SetActive(false);
        }
    }

    public void TriggerVictory()
    {
        if (victoryCanvas != null)
        {
            victoryCanvas.SetActive(true);
            Debug.Log("UI Kemenangan sukses diaktifkan!");

            // --- MEKANIK AUDIO KEMENANGAN ---
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopBGM(); // Hentikan musik tenang hutan
                AudioManager.Instance.PlaySFX(AudioManager.Instance.victoryMusicClip); // Bunyikan terompet menang
            }
        }
        else
        {
            // PESAN ERROR DETEKSI MANDIRI:
            // Log ini akan muncul di jendela Unity Console jika Anda belum men-drag objek Canvas kemenangan
            Debug.LogError("Error: Victory Canvas belum ditarik ke dalam slot Inspector objek GameManager Anda!");
        }

        // Hentikan pergerakan waktu game
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}