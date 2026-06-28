using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// --- SOLUSI ERROR AMBIGUOUS REFERENCE ---
using Random = UnityEngine.Random;
using Image = UnityEngine.UI.Image;
using Debug = UnityEngine.Debug; // Ditambahkan untuk menyelesaikan konflik referensi ambigu Debug
// ----------------------------------------

public class BossAI : MonoBehaviour
{
    [Header("Target Settings")]
    public Transform playerTarget;

    [Header("Movement & AI Settings")]
    public float moveSpeed = 2.5f;
    public float detectRange = 35f;
    public float attackRange = 12f;

    [Header("Attack Settings (Standard)")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float projectileSpeed = 8f;
    public float projectileMaxDistance = 15f;
    public float attackCooldown = 2.5f;

    [Header("Skill 2 Settings (Laser Damage Over Time)")]
    public GameObject laserPrefab;
    public float laserDuration = 4f;
    [Range(0f, 1f)]
    public float skill2LaserChance = 0.3f;

    [Header("Skill 3 Settings (Homing Projectile Burst)")]
    public GameObject homingProjectilePrefab;
    [Tooltip("Kecepatan meluncur peluru pelacak Skill 3")]
    public float homingProjectileSpeed = 5.5f;
    [Range(0f, 1f)]
    [Tooltip("Peluang Bos memilih mengeluarkan serangan peluru meluncur Skill 3 (0.05 berarti 5% peluang)")]
    public float skill3HomingChance = 0.05f;

    [Header("HP & UI Settings (Prefab Dynamic)")]
    public int maxHealth = 100;
    private int currentHealth;

    [Tooltip("Tarik PREFAB Canvas HP khusus Bos dari folder Project ke sini")]
    public GameObject hpCanvasPrefab;
    public Vector3 hpOffset = new Vector3(0f, 2.2f, 0f);

    private GameObject spawnedCanvas;
    private Image hpBarFill;

    [Header("Counter Settings (Only for Red Projectile)")]
    [Range(0f, 1f)]
    public float redProjectileChance = 0.4f;

    [Header("Damage Popup")]
    public GameObject damagePopupPrefab;

    // --- INTEGRASI COUNTER STATE ROTASI SKILL ---
    private int basicAttackCounter = 0; // Menghitung serangan biasa
    private int laserAttackCounter = 0; // Menghitung berapa kali mengeluarkan laser

    private bool isPreparingAttack = false;
    private bool isLockedDuringLaser = false;
    private bool nextAttackIsRed = false;
    private bool isExecutingLaser = false;
    private bool isExecutingHomingBurst = false;

    private Color originalSpriteColor = Color.white;
    private SpriteRenderer spriteRenderer;

    private Animator animator;
    private Rigidbody2D rb;
    private float lastAttackTime;
    private bool isFacingLeft = true;

    private void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            originalSpriteColor = spriteRenderer.color;
        }

        currentHealth = maxHealth;

        if (hpCanvasPrefab != null)
        {
            spawnedCanvas = Instantiate(hpCanvasPrefab);

            Transform hpBarTransform = spawnedCanvas.transform.Find("Enemy/PlayerHPBar");
            if (hpBarTransform != null)
            {
                hpBarFill = hpBarTransform.GetComponent<Image>();
            }
            else
            {
                hpBarFill = spawnedCanvas.GetComponentInChildren<Image>();
            }
        }

        UpdateHPBar();

        if (playerTarget == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                playerTarget = player.transform;
            }
        }
    }

    private void Update()
    {
        if (playerTarget == null) return;

        if (isPreparingAttack || isLockedDuringLaser)
        {
            StopMovement();
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTarget.position);

        if (distanceToPlayer <= attackRange)
        {
            StopMovement();
            TryAttack();
        }
        else if (distanceToPlayer <= detectRange)
        {
            MoveTowardsPlayer();
        }
        else
        {
            StopMovement();
        }
    }

    private void LateUpdate()
    {
        if (spawnedCanvas != null)
        {
            spawnedCanvas.transform.position = transform.position + hpOffset;
        }
    }

    private void MoveTowardsPlayer()
    {
        float directionX = playerTarget.position.x - transform.position.x;
        Vector2 targetVelocity = new Vector2(Mathf.Sign(directionX) * moveSpeed, rb.linearVelocity.y);
        rb.linearVelocity = targetVelocity;

        animator.SetBool("isWalking", true);

        if (directionX > 0 && isFacingLeft)
        {
            Flip(false);
        }
        else if (directionX < 0 && !isFacingLeft)
        {
            Flip(true);
        }
    }

    private void StopMovement()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        animator.SetBool("isWalking", false);
    }

    private void TryAttack()
    {
        if (isPreparingAttack || isLockedDuringLaser) return;

        float directionX = playerTarget.position.x - transform.position.x;
        if (directionX > 0 && isFacingLeft) Flip(false);
        else if (directionX < 0 && !isFacingLeft) Flip(true);

        if (Time.time >= lastAttackTime + attackCooldown)
        {
            // PRIORITAS 1: JALANKAN SKILL 3 (Aktif setelah berhasil menembakkan 3 kali laser)
            if (laserAttackCounter >= 3)
            {
                StartCoroutine(PrepareHomingBurstRoutine());
                laserAttackCounter = 0;
                basicAttackCounter = 0;
            }
            // PRIORITAS 2: JALANKAN SKILL 2 LASER (Aktif setelah 3 kali serangan basic)
            else if (basicAttackCounter >= 3)
            {
                StartCoroutine(PrepareLaserAttackRoutine());
                basicAttackCounter = 0;
            }
            // SERANGAN BIASA
            else
            {
                nextAttackIsRed = Random.value < redProjectileChance;

                if (nextAttackIsRed)
                {
                    StartCoroutine(PrepareRedAttackRoutine());
                }
                else
                {
                    TriggerNormalAttack();
                }
            }
        }
    }

    private IEnumerator PrepareHomingBurstRoutine()
    {
        isPreparingAttack = true;
        isExecutingHomingBurst = true;
        StopMovement();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 0.92f, 0.016f); // Kuning emas cerah
        }

        yield return new WaitForSeconds(0.7f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        animator.SetTrigger("attackTrigger");

        lastAttackTime = Time.time;
        isPreparingAttack = false;
    }

    private IEnumerator PrepareLaserAttackRoutine()
    {
        isPreparingAttack = true;
        isExecutingLaser = true;
        StopMovement();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.magenta;
        }

        yield return new WaitForSeconds(0.7f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        animator.SetTrigger("attackTrigger");

        lastAttackTime = Time.time;
        isPreparingAttack = false;
    }

    private IEnumerator PrepareRedAttackRoutine()
    {
        isPreparingAttack = true;
        StopMovement();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.red;
        }

        yield return new WaitForSeconds(0.7f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        animator.SetTrigger("attackTrigger");

        lastAttackTime = Time.time;
        isPreparingAttack = false;
    }

    private void TriggerNormalAttack()
    {
        animator.SetTrigger("attackTrigger");
        lastAttackTime = Time.time;
    }

    public void LaunchProjectile()
    {
        if (firePoint == null || playerTarget == null) return;

        // JIKA SKILL 3 HOMING BURST AKTIF
        if (isExecutingHomingBurst)
        {
            StartCoroutine(HomingBurstRoutine());
            isExecutingHomingBurst = false;
        }
        // JIKA SKILL 2 LASER AKTIF
        else if (isExecutingLaser)
        {
            if (laserPrefab != null)
            {
                GameObject laserObj = Instantiate(laserPrefab, firePoint.position, Quaternion.identity);
                BossLaser laserScript = laserObj.GetComponent<BossLaser>();

                if (laserScript != null)
                {
                    laserScript.Initialize(playerTarget, firePoint, laserDuration);
                }

                StartCoroutine(FreezeBossDuringLaserRoutine(laserDuration));

                // --- SINKRONISASI SUARA: Memutar SFX laser membakar ---
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX(AudioManager.Instance.laserBurnClip);
                }
            }
            isExecutingLaser = false;

            // Tambahkan hitungan serangan laser
            laserAttackCounter++;
        }
        else
        {
            // TEMBAKAN STANDAR TUNGGAL (BIASA / MERAH)
            if (projectilePrefab != null)
            {
                GameObject projectileObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                BossProjectile projectileScript = projectileObj.GetComponent<BossProjectile>();

                if (projectileScript != null)
                {
                    projectileScript.Initialize(playerTarget, transform, projectileSpeed, projectileMaxDistance, nextAttackIsRed);
                }

                // --- SINKRONISASI SUARA: Memutar SFX tembakan dasar ---
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX(AudioManager.Instance.projectileShootClip);
                }
            }

            // Tambahkan hitungan serangan dasar
            basicAttackCounter++;
        }
    }

    // Coroutine tembakan beruntun 15 peluru pelacak berturut-turut (Skill 3)
    private IEnumerator HomingBurstRoutine()
    {
        isLockedDuringLaser = true;

        if (animator != null)
        {
            animator.speed = 0f;
        }

        for (int i = 0; i < 15; i++)
        {
            if (playerTarget == null) break;

            if (homingProjectilePrefab != null)
            {
                GameObject proj = Instantiate(homingProjectilePrefab, firePoint.position, Quaternion.identity);
                BossHomingProjectile script = proj.GetComponent<BossHomingProjectile>();
                if (script != null)
                {
                    // Mengacak kecepatan minimal 6f sampai kecepatan tinggi 14f
                    float randomizedSpeed = UnityEngine.Random.Range(6.0f, 14.0f);
                    script.Initialize(playerTarget, transform, randomizedSpeed);
                }

                // --- SINKRONISASI SUARA: Memutar SFX tembakan peluru pelacak per-frame ---
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX(AudioManager.Instance.projectileShootClip);
                }
            }

            yield return new WaitForSeconds(0.22f);
        }

        if (animator != null)
        {
            animator.speed = 1f;
        }

        isLockedDuringLaser = false;
    }

    private IEnumerator FreezeBossDuringLaserRoutine(float duration)
    {
        isLockedDuringLaser = true;

        if (animator != null)
        {
            animator.speed = 0f;
        }

        StopMovement();

        yield return new WaitForSeconds(duration);

        if (animator != null)
        {
            animator.speed = 1f;
        }

        isLockedDuringLaser = false;
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        UpdateHPBar();

        // --- SINKRONISASI SUARA: Memutar SFX terluka Bos ---
        if (AudioManager.Instance != null && currentHealth > 0)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyHurtClip);
        }

        if (damagePopupPrefab != null)
        {
            float randomX = UnityEngine.Random.Range(-0.8f, 0.8f);
            float randomY = UnityEngine.Random.Range(1.8f, 2.4f);
            Vector3 spawnPosWithOffset = transform.position + new Vector3(randomX, randomY, 0f);

            GameObject popup = Instantiate(damagePopupPrefab, spawnPosWithOffset, Quaternion.identity);
            DamagePopup popupScript = popup.GetComponent<DamagePopup>();
            if (popupScript != null)
            {
                popupScript.Setup("-" + damage, new Color(1f, 0.6f, 0f));
            }
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateHPBar()
    {
        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = (float)currentHealth / maxHealth;
        }
    }

    private void Die()
    {
        if (spawnedCanvas != null)
        {
            Destroy(spawnedCanvas);
        }

        // --- SINKRONISASI SUARA: Memutar SFX mati Bos ---
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyDieClip);
        }

        // --- MEKANIK: Pemicu UI Kemenangan saat Bos mati ---
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory();
        }
        else
        {
            Debug.LogWarning("Peringatan: Objek GameManager.Instance tidak ditemukan di Scene! " +
                             "Pastikan Anda sudah menaruh skrip GameManager pada objek di Hierarchy.");
        }

        Destroy(gameObject);
    }

    private void Flip(bool faceLeft)
    {
        isFacingLeft = faceLeft;
        Vector3 localScale = transform.localScale;
        localScale.x = faceLeft ? Mathf.Abs(localScale.x) : -Mathf.Abs(localScale.x);
        transform.localScale = localScale;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }

    public bool IsPreparingRedAttack()
    {
        return isPreparingAttack && nextAttackIsRed;
    }

    public void TakeDamageFromDash(int damage)
    {
        StopAllCoroutines();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        isPreparingAttack = false;
        isExecutingLaser = false;
        isExecutingHomingBurst = false;

        TakeDamage(damage);

        lastAttackTime = Time.time;
    }
}