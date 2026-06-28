using UnityEngine;

// --- SOLUSI ERROR AMBIGUOUS REFERENCE ---
using Debug = UnityEngine.Debug;
// ----------------------------------------

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioSource playerWalkSource;

    [Header("Volume Settings (Inspector Slider)")]
    [Range(0f, 1f)]
    [Tooltip("Mengatur keras suara Musik Latar (Default: 0.5 / 50%)")]
    public float bgmVolume = 0.5f; // Slider volume BGM diatur ke 50%

    [Range(0f, 1f)]
    [Tooltip("Mengatur keras suara Efek Suara (SFX)")]
    public float sfxVolume = 1f;

    [Header("BGM Clips")]
    public AudioClip backgroundMusic;

    [Header("Player SFX Clips")]
    public AudioClip playerJumpClip;
    public AudioClip playerDashClip;
    public AudioClip playerHurtClip;
    public AudioClip playerHealClip;
    public AudioClip playerWalkClip;

    [Header("Enemy & Boss SFX Clips")]
    public AudioClip projectileShootClip;
    public AudioClip laserBurnClip;
    public AudioClip enemyDieClip;
    public AudioClip enemyHurtClip;

    [Header("UI SFX Clips")]
    public AudioClip victoryMusicClip;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // --- SISTEM AUTOPLAY: Membuat objek AudioSource anak secara otomatis ---
        GameObject bgmObj = new GameObject("BGM_Source");
        bgmObj.transform.SetParent(transform);
        bgmSource = bgmObj.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume; // Atur volume BGM ke 50%

        GameObject sfxObj = new GameObject("SFX_Source");
        sfxObj.transform.SetParent(transform);
        sfxSource = sfxObj.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;

        GameObject walkObj = new GameObject("Walk_Source");
        walkObj.transform.SetParent(transform);
        playerWalkSource = walkObj.AddComponent<AudioSource>();
        playerWalkSource.loop = true;
        playerWalkSource.playOnAwake = false;
        playerWalkSource.volume = sfxVolume;
    }

    private void Start()
    {
        PlayBGM(backgroundMusic);
    }

    // Pembaruan dinamis jika Anda menggeser slider volume di Inspector saat game berjalan
    private void Update()
    {
        if (bgmSource != null) bgmSource.volume = bgmVolume;
        if (sfxSource != null) sfxSource.volume = sfxVolume;
        if (playerWalkSource != null) playerWalkSource.volume = sfxSource.volume;
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void PlayWalkSound()
    {
        if (playerWalkClip != null && playerWalkSource != null)
        {
            if (!playerWalkSource.isPlaying)
            {
                playerWalkSource.clip = playerWalkClip;
                playerWalkSource.Play();
            }
        }
    }

    public void StopWalkSound()
    {
        if (playerWalkSource != null && playerWalkSource.isPlaying)
        {
            playerWalkSource.Stop();
        }
    }

    public void PlayBGM(AudioClip clip)
    {
        if (clip != null && bgmSource != null)
        {
            bgmSource.clip = clip;
            bgmSource.Play();
        }
    }

    public void StopBGM()
    {
        if (bgmSource != null)
        {
            bgmSource.Stop();
        }
    }
}