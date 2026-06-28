using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// --- SOLUSI ERROR AMBIGUOUS REFERENCE ---
using Random = UnityEngine.Random;
using Image = UnityEngine.UI.Image;
// ----------------------------------------

public class EnemySlimeAI : MonoBehaviour
{
    [Header("Target & Ground Settings")]
    [Tooltip("Masukkan objek Player ke kolom ini")]
    public Transform playerTarget;
    [Tooltip("Pilih Layer tanah/ground yang sama seperti pada script Player")]
    public LayerMask groundLayer;

    [Header("Movement & AI Settings")]
    public float moveSpeed = 3f;
    public float detectRange = 30f;
    public float attackRange = 10f;

    [Header("Attack Settings")]
    public GameObject projectilePrefab;
    public Transform firePoint;
    public float projectileSpeed = 8f;
    public float projectileMaxDistance = 10f;
    public float attackCooldown = 2f;

    [Header("HP & UI Settings (Prefab Dynamic)")]
    public int maxHealth = 30;
    private int currentHealth;

    [Tooltip("Tarik PREFAB Canvas-hp-enemy dari folder Project ke sini")]
    public GameObject hpCanvasPrefab;
    public Vector3 hpOffset = new Vector3(0f, 1.8f, 0f);

    private GameObject spawnedCanvas;
    private Image hpBarFill;

    [Header("Counter Settings")]
    [Range(0f, 1f)]
    public float redProjectileChance = 0.5f;

    [Header("Damage Popup")]
    [Tooltip("Tarik prefab DamagePopupPrefab ke sini")]
    public GameObject damagePopupPrefab;

    // --- STATE MACHINE ROTASI SKILL ---
    private enum SkillState { ChargingSkill2, ChargingSkill3 }
    private SkillState currentSkillState = SkillState.ChargingSkill2;

    private int basicAttackCounter = 0;
    private bool isExecutingSkill2 = false;
    private bool isExecutingSkill3 = false;

    [Header("Skill Trigger Settings (Inspector Editable)")]
    [Tooltip("Jumlah serangan biasa (basic) yang harus dilepaskan untuk memicu Skill 2")]
    public int attacksRequiredForSkill2 = 5;
    [Tooltip("Jumlah serangan biasa (basic) yang harus dilepaskan (setelah Skill 2) untuk memicu Skill 3")]
    public int attacksRequiredForSkill3 = 2;

    // Logika state ancang-ancang
    private bool isPreparingAttack = false;
    private bool nextAttackIsRed = false;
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

        if (isPreparingAttack)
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
        if (isPreparingAttack) return;

        float directionX = playerTarget.position.x - transform.position.x;
        if (directionX > 0 && isFacingLeft) Flip(false);
        else if (directionX < 0 && !isFacingLeft) Flip(true);

        if (Time.time >= lastAttackTime + attackCooldown)
        {
            // Menggunakan nilai variabel publik yang bisa diatur di Unity Editor
            if (currentSkillState == SkillState.ChargingSkill3 && basicAttackCounter >= attacksRequiredForSkill3)
            {
                StartCoroutine(PrepareSkill3Routine());
                basicAttackCounter = 0;
                currentSkillState = SkillState.ChargingSkill2;
            }
            else if (currentSkillState == SkillState.ChargingSkill2 && basicAttackCounter >= attacksRequiredForSkill2)
            {
                StartCoroutine(PrepareSkill2Routine());
                basicAttackCounter = 0;
                currentSkillState = SkillState.ChargingSkill3;
            }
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

    // --- COROUTINE ANCANG-ANCANG SKILL 3 (TEMBAKAN BERTUBI-TUBI BERTURUT-TURUT) ---
    private IEnumerator PrepareSkill3Routine()
    {
        isPreparingAttack = true;
        isExecutingSkill3 = true; // Kunci status agar peluru dikeluarkan secara teratur oleh Event Animation
        StopMovement();

        if (spriteRenderer != null)
        {
            // Peringatan visual warna kuning/oranye sebelum meluncurkan tembakan beruntun
            spriteRenderer.color = new Color(1f, 0.92f, 0.016f);
        }

        yield return new WaitForSeconds(0.7f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        // --- TEMBAK BERTUBI-TUBI SEBANYAK 6 KALI ---
        for (int i = 0; i < 6; i++)
        {
            if (playerTarget == null) break;

            // 1. Selalu hadapkan tubuh musuh ke arah player sebelum meluncurkan tembakan
            float directionX = playerTarget.position.x - transform.position.x;
            if (directionX > 0 && isFacingLeft) Flip(false);
            else if (directionX < 0 && !isFacingLeft) Flip(true);

            // 2. Memicu animasi serang (Peluru dilepas oleh Event Animation LaunchProjectile)
            animator.SetTrigger("attackTrigger");

            // Jeda 0.35 detik antar-tembakan agar serangan bertubi-tubi mengalir lancar
            yield return new WaitForSeconds(0.35f);
        }

        isExecutingSkill3 = false;
        lastAttackTime = Time.time;
        isPreparingAttack = false;
    }

    private IEnumerator PrepareSkill2Routine()
    {
        isPreparingAttack = true;
        isExecutingSkill2 = true;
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
        if (projectilePrefab == null || firePoint == null || playerTarget == null) return;

        if (isExecutingSkill3)
        {
            GameObject projectileObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            SlimeProjectile projectileScript = projectileObj.GetComponent<SlimeProjectile>();

            if (projectileScript != null)
            {
                bool isRed = Random.value < redProjectileChance;
                projectileScript.Initialize(playerTarget, transform, projectileSpeed, projectileMaxDistance, isRed);
            }

            // --- SINKRONISASI SUARA: Memutar SFX tembak beruntun slime ---
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(AudioManager.Instance.projectileShootClip);
            }
        }
        else if (isExecutingSkill2)
        {
            Vector2 directionToPlayer = ((Vector2)playerTarget.position - (Vector2)firePoint.position).normalized;
            float baseAngle = Mathf.Atan2(directionToPlayer.y, directionToPlayer.x) * Mathf.Rad2Deg;

            int totalProjectiles = 10;
            float angleDifference = 360f / totalProjectiles;

            for (int i = 0; i < totalProjectiles; i++)
            {
                float currentAngle = baseAngle + (i * angleDifference);
                Vector2 projectileDir = new Vector2(Mathf.Cos(currentAngle * Mathf.Deg2Rad), Mathf.Sin(currentAngle * Mathf.Deg2Rad));

                GameObject projectileObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
                SlimeProjectile projectileScript = projectileObj.GetComponent<SlimeProjectile>();

                if (projectileScript != null)
                {
                    projectileScript.Initialize(playerTarget, transform, projectileSpeed, projectileMaxDistance, false, projectileDir);
                }
            }

            // --- SINKRONISASI SUARA: Memutar SFX tembak melingkar slime ---
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(AudioManager.Instance.projectileShootClip);
            }

            isExecutingSkill2 = false;
        }
        else
        {
            GameObject projectileObj = Instantiate(projectilePrefab, firePoint.position, Quaternion.identity);
            SlimeProjectile projectileScript = projectileObj.GetComponent<SlimeProjectile>();

            if (projectileScript != null)
            {
                projectileScript.Initialize(playerTarget, transform, projectileSpeed, projectileMaxDistance, nextAttackIsRed);
            }

            // --- SINKRONISASI SUARA: Memutar SFX tembak biasa slime ---
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(AudioManager.Instance.projectileShootClip);
            }

            basicAttackCounter++;
        }
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        UpdateHPBar();

        // --- SINKRONISASI SUARA: Memutar SFX terluka musuh Slime ---
        if (AudioManager.Instance != null && currentHealth > 0)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyHurtClip);
        }

        if (damagePopupPrefab != null)
        {
            float randomX = UnityEngine.Random.Range(-0.5f, 0.5f);
            float randomY = UnityEngine.Random.Range(1.2f, 1.6f);
            Vector3 spawnPosWithOffset = transform.position + new Vector3(randomX, randomY, 0f);

            GameObject popup = Instantiate(damagePopupPrefab, spawnPosWithOffset, Quaternion.identity);
            DamagePopup popupScript = popup.GetComponent<DamagePopup>();
            if (popupScript != null)
            {
                popupScript.Setup("-" + damage, Color.yellow);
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

        // --- SINKRONISASI SUARA: Memutar SFX hancur slime ---
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyDieClip);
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

    public void InterruptAndDamage(int damage)
    {
        StopAllCoroutines();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = originalSpriteColor;
        }

        isPreparingAttack = false;

        TakeDamage(damage);

        lastAttackTime = Time.time;
    }

    // --- MEKANIK BARU: INSTANT KILL JIKA MENYENTUH DURI/HAZARD ---
    private void OnTriggerEnter2D(Collider2D collider2D)
    {
        if (collider2D.gameObject.TryGetComponent(out Hazard hazard))
        {
            // Slime langsung hancur seketika saat menyentuh Hazard
            TakeDamage(maxHealth);
        }
    }
}