using UnityEngine;
using UnityEngine.InputSystem;

public class BossProjectile : MonoBehaviour
{
    private Vector2 moveDirection;
    private float speed;
    private float maxDistance;
    private Vector3 spawnPosition;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private Transform target;           // Player
    private Transform enemySource;      // Boss AI
    private bool isCounterable = false; // Jika peluru merah
    private bool isCountered = false;   // Jika sukses ditangkis

    [Header("Damage Settings")]
    [Tooltip("Jumlah pengurangan HP pemain jika terkena peluru Bos ini")]
    public float damageToPlayer = 20f; // Bos memberikan damage lebih besar (Default: 20 HP)
    [Tooltip("Jumlah pengurangan nyawa Bos jika peluru ini berhasil dipantulkan")]
    public int damageToBoss = 15;     // Pembalasan damage ke Bos (Default: 15 HP)

    public void Initialize(Transform playerTarget, Transform enemySourceTransform, float projSpeed, float maxDist, bool isRed)
    {
        target = playerTarget;
        enemySource = enemySourceTransform;
        speed = projSpeed;
        maxDistance = maxDist;
        spawnPosition = transform.position;
        isCounterable = isRed;

        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = isRed ? Color.red : Color.green;
        }

        // Tentukan arah lurus awal menuju player
        if (playerTarget != null)
        {
            moveDirection = ((Vector2)playerTarget.position - (Vector2)transform.position).normalized;
        }
        else
        {
            moveDirection = Vector2.left;
        }

        float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.gravityScale = 0f;
        }
    }

    private void Update()
    {
        // Deteksi tangkisan (tombol E dalam radius 3 unit)
        if (isCounterable && !isCountered && target != null)
        {
            float distanceToPlayer = Vector2.Distance(transform.position, target.position);

            if (distanceToPlayer <= 3f)
            {
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    CounterProjectile();
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (isCountered)
        {
            // Peluru dipantulkan dan berbalik mengejar Bos (homing)
            if (enemySource != null)
            {
                Vector2 directionToBoss = ((Vector2)enemySource.position - (Vector2)transform.position).normalized;
                if (rb != null)
                {
                    rb.linearVelocity = directionToBoss * (speed * 1.5f);

                    float angle = Mathf.Atan2(directionToBoss.y, directionToBoss.x) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(0, 0, angle);
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }
        else
        {
            if (rb != null)
            {
                rb.linearVelocity = moveDirection * speed;
            }
        }

        if (!isCountered)
        {
            float distanceTraveled = Vector3.Distance(spawnPosition, transform.position);
            if (distanceTraveled >= maxDistance)
            {
                Destroy(gameObject);
            }
        }
    }

    private void CounterProjectile()
    {
        isCountered = true;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.cyan; // Warna berubah biru muda saat berhasil ditangkis
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCountered)
        {
            // Jika sukses ditangkis, hantam objek Bos
            if (collision.transform == enemySource)
            {
                BossAI boss = collision.GetComponent<BossAI>();
                if (boss != null)
                {
                    boss.TakeDamage(damageToBoss);
                }
                Destroy(gameObject);
            }
        }
        else
        {
            // Jika belum ditangkis, lukai Player
            if (collision.CompareTag("Player"))
            {
                Player player = collision.GetComponent<Player>();
                if (player != null)
                {
                    player.TakeDamage(damageToPlayer);
                }
                Destroy(gameObject);
            }
        }
    }

    private void OnDrawGizmos()
    {
        if (isCounterable && !isCountered)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 3f);
        }
    }
}