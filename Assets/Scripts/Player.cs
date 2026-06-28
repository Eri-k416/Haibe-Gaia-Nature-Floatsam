using System;
using System.Collections; // Ditambahkan untuk menggunakan Coroutine
using UnityEngine;
using UnityEngine.InputSystem;

// --- SOLUSI ERROR AMBIGUOUS REFERENCE ---
// Menegaskan kepada compiler untuk menggunakan kelas milik UnityEngine
using Debug = UnityEngine.Debug;
using Application = UnityEngine.Application;
// ----------------------------------------

public class Player : MonoBehaviour
{
    private Rigidbody2D playerRigidBody2D;
    private float playerHealth = 100f;
    private readonly float playerHealthMax = 100f;

    public static Player Instance { get; private set; }

    [SerializeField] private float jumpStrength;
    [SerializeField] private float movementSpeed;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform feetPos;
    [SerializeField] private float checkRadius;
    [SerializeField] private Transform spawnPos;

    // --- VARIABEL DASH BARU ---
    [Header("Dash Settings")]
    [SerializeField] private float dashSpeed = 24f; // Kecepatan saat dash
    [SerializeField] private float dashDuration = 0.2f; // Lama waktu dash berlangsung
    [SerializeField] private float dashCooldown = 3f; // Cooldown 3 detik agar tidak spam

    [Header("Dash Counter Damage (Customizable)")]
    [Tooltip("Damage yang diberikan ke musuh Slime biasa saat sukses melakukan counter-dash")]
    public int dashDamageToSlime = 15; // Publik agar bisa diedit di Inspector

    [Tooltip("Damage yang diberikan ke Bos saat sukses melakukan counter-dash")]
    public int dashDamageToBoss = 30; // Publik agar bisa diedit di Inspector

    [Header("Layer Collision Settings")]
    [SerializeField] private string playerLayerName = "Player";
    [SerializeField] private string enemyLayerName = "Enemy";

    [Header("UI & Damage Popup Settings (Interactive)")]
    [Tooltip("Tarik Text TMP darah pemain (UI Canvas) ke sini")]
    public TMPro.TextMeshProUGUI playerHealthText;
    [Tooltip("Tarik prefab DamagePopupPrefab dari Project ke sini")]
    public GameObject damagePopupPrefab;

    private bool isDashing = false;
    private bool canDash = true;
    private bool hasAirDashed = false; // Penanda apakah pemain sudah dash di udara
    // --------------------------

    private float horizontalInput;
    private bool jumpRequest = false;
    private bool isFacingRight = false;

    // Variabel logika deteksi jatuh (fall damage)
    private float lastFallY = 0f;
    private bool isFalling = false;

    private void Awake()
    {
        Application.targetFrameRate = 120;
        playerRigidBody2D = GetComponent<Rigidbody2D>();

        Instance = this;
    }

    private void Start()
    {
        UpdateHealthUI();
    }

    private void Update()
    {
        if (playerHealth <= 0f)
        {
            transform.position = spawnPos.position;
            playerHealth = playerHealthMax;
            UpdateHealthUI();

            // Reset status jatuh saat respawn
            isFalling = false;
            lastFallY = transform.position.y;
        }

        // Pengecekan Grounded
        bool isGrounded = Physics2D.OverlapCircle(feetPos.position, checkRadius, groundLayer);

        if (isGrounded)
        {
            hasAirDashed = false;

            // --- JALANKAN LOGIKA KALKULASI FALL DAMAGE SAAT MENDARAT ---
            if (isFalling)
            {
                float fallDistance = lastFallY - transform.position.y;

                if (fallDistance >= 30f)
                {
                    // Base damage: 10 HP untuk ketinggian 30 unit pertama
                    float excessDistance = fallDistance - 30f;

                    // Tambahan 4 HP untuk setiap kelipatan kelebihan 7.5 unit
                    int extraTicks = Mathf.FloorToInt(excessDistance / 7.5f);
                    float totalFallDamage = 10f + (extraTicks * 4f);

                    TakeDamage(totalFallDamage);
                    Debug.Log($"Pemain menerima {totalFallDamage} Fall Damage (Jarak jatuh: {fallDistance}m, Ekstra Ticks: {extraTicks})");
                }
                isFalling = false;
            }

            // Set Y baseline saat menapak di tanah
            lastFallY = transform.position.y;
        }
        else
        {
            // Merekam titik Y tertinggi selama melayang di udara
            if (transform.position.y > lastFallY)
            {
                lastFallY = transform.position.y;
            }

            // Mulai mengaktifkan status mendeteksi jatuh jika kecepatan Y negatif (bergerak turun)
            if (playerRigidBody2D.linearVelocity.y < -0.1f)
            {
                isFalling = true;
            }
        }

        if (isDashing)
        {
            // Hentikan suara berjalan saat melesat/dash
            if (AudioManager.Instance != null) AudioManager.Instance.StopWalkSound();
            return;
        }

        bool dashInput = Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame;

        if (dashInput && canDash && !hasAirDashed)
        {
            if (!isGrounded)
            {
                hasAirDashed = true;
            }

            StartCoroutine(DashRoutine());
            return;
        }

        horizontalInput = 0f;

        if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed)
        {
            horizontalInput = 1f;
        }
        else if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
        {
            horizontalInput = -1f;
        }

        Flip();

        bool jumpInput = Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame;

        if (isGrounded && jumpInput)
        {
            jumpRequest = true;
            // Pemicu Suara Melompat
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.playerJumpClip);
        }

        // --- BARU: MEKANIK SUARA LANGKAH KAKI/BERJALAN OTOMATIS ---
        // Bersuara jika: menapak di tanah DAN ada input tombol jalan DAN tidak sedang dash
        if (isGrounded && horizontalInput != 0f && !isDashing)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayWalkSound();
        }
        else
        {
            // Hentikan suara jika diam atau sedang melayang di udara
            if (AudioManager.Instance != null) AudioManager.Instance.StopWalkSound();
        }
    }

    private void FixedUpdate()
    {
        if (isDashing)
        {
            CheckEnemyDashCounter();
            return;
        }

        playerRigidBody2D.linearVelocity = new Vector2(horizontalInput * movementSpeed, playerRigidBody2D.linearVelocity.y);

        if (jumpRequest)
        {
            playerRigidBody2D.AddForce(new Vector2(0, jumpStrength), ForceMode2D.Impulse);
            jumpRequest = false;
        }
    }

    private void CheckEnemyDashCounter()
    {
        int enemyLayer = LayerMask.NameToLayer(enemyLayerName);
        if (enemyLayer == -1) return;

        int enemyLayerMask = 1 << enemyLayer;
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, 1.2f, enemyLayerMask);

        foreach (Collider2D enemyCollider in hitEnemies)
        {
            if (enemyCollider.TryGetComponent(out EnemySlimeAI enemySlime))
            {
                if (enemySlime.IsPreparingRedAttack())
                {
                    enemySlime.InterruptAndDamage(dashDamageToSlime);
                    Debug.Log("Sukses melakukan Counter-Dash pada Slime! Damage: " + dashDamageToSlime);
                }
            }
            else if (enemyCollider.TryGetComponent(out BossAI boss))
            {
                if (boss.IsPreparingRedAttack())
                {
                    boss.TakeDamageFromDash(dashDamageToBoss);
                    Debug.Log("Sukses melakukan Counter-Dash pada Boss! Damage: " + dashDamageToBoss);
                }
            }
        }
    }

    private void Flip()
    {
        if (isFacingRight && horizontalInput < 0f || !isFacingRight && horizontalInput > 0f)
        {
            isFacingRight = !isFacingRight;

            Vector3 localScale = transform.localScale;
            localScale.x *= -1f;
            transform.localScale = localScale;
        }
    }

    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;

        float originalGravity = playerRigidBody2D.gravityScale;
        playerRigidBody2D.gravityScale = 0f;

        int playerLayer = LayerMask.NameToLayer(playerLayerName);
        int enemyLayer = LayerMask.NameToLayer(enemyLayerName);
        if (playerLayer != -1 && enemyLayer != -1)
        {
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
        }

        // Pemicu Suara Dash
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.playerDashClip);

        float dashDirection = isFacingRight ? 1f : -1f;
        playerRigidBody2D.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        playerRigidBody2D.gravityScale = originalGravity;
        isDashing = false;

        if (playerLayer != -1 && enemyLayer != -1)
        {
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, false);
        }

        yield return new WaitForSeconds(dashCooldown);
        canDash = true;
    }

    private void OnTriggerEnter2D(Collider2D collider2D)
    {
        if (collider2D.gameObject.TryGetComponent(out Hazard hazard))
        {
            Debug.Log("hit hazard");
            float healthSubtract = 100f;
            playerHealth -= healthSubtract;
            Debug.Log(playerHealth);
            UpdateHealthUI();
        }
    }

    private void OnTriggerStay2D(Collider2D collider2D)
    {
        if (collider2D.TryGetComponent(out WindDraft wind))
        {
            playerRigidBody2D.AddForce(wind.GetDirection() * wind.GetForce(), ForceMode2D.Force);
        }
    }

    public void Heal(float amount)
    {
        playerHealth = Mathf.Min(playerHealth + amount, playerHealthMax);
        UpdateHealthUI();

        SpawnDamagePopup("+" + amount, Color.green);

        // Pemicu Suara Heal
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.playerHealClip);
    }

    public void TakeDamage(float damageAmount)
    {
        playerHealth -= damageAmount;
        UpdateHealthUI();

        SpawnDamagePopup("-" + damageAmount, Color.red);

        // Pemicu Suara Hurt
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.playerHurtClip);

        Debug.Log("Player terkena serangan! Sisa HP: " + playerHealth);
    }

    private void UpdateHealthUI()
    {
        if (playerHealthText != null)
        {
            playerHealthText.text = playerHealth.ToString();
        }
    }

    private void SpawnDamagePopup(string text, Color color)
    {
        if (damagePopupPrefab != null)
        {
            float randomX = UnityEngine.Random.Range(-0.6f, 0.6f);
            float randomY = UnityEngine.Random.Range(1.2f, 1.8f);
            Vector3 spawnPosWithOffset = transform.position + new Vector3(randomX, randomY, 0f);

            GameObject popup = Instantiate(damagePopupPrefab, spawnPosWithOffset, Quaternion.identity);
            DamagePopup popupScript = popup.GetComponent<DamagePopup>();
            if (popupScript != null)
            {
                popupScript.Setup(text, color);
            }
        }
    }

    public float GetHealthNormalized()
    {
        return playerHealth / playerHealthMax;
    }
}