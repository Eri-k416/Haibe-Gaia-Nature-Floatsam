using UnityEngine;
using UnityEngine.InputSystem;

public class BossHomingProjectile : MonoBehaviour
{
    private float speed;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private Transform target;           // Player
    private Transform enemySource;      // Boss AI
    private bool isCountered = false;   // Status apakah peluru berhasil dipantulkan

    [Header("Damage Settings")]
    public float damageToPlayer = 5f;
    public int damageToBoss = 5;

    // Variabel kalkulasi gelombang meliuk (Wavy Motion)
    private float waveFrequency;
    private float waveAmplitude;

    public void Initialize(Transform playerTarget, Transform enemySourceTransform, float projSpeed)
    {
        target = playerTarget;
        enemySource = enemySourceTransform;
        speed = projSpeed;

        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.red;
        }

        // Mengacak frekuensi keliukan jalur peluru secara individual agar jalur 15 peluru berbeda satu sama lain
        waveFrequency = UnityEngine.Random.Range(4f, 8f);
        waveAmplitude = UnityEngine.Random.Range(2f, 4.5f);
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
        if (!isCountered && target != null)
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
            if (enemySource != null)
            {
                Vector2 directionToBoss = ((Vector2)enemySource.position - (Vector2)transform.position).normalized;
                if (rb != null)
                {
                    rb.linearVelocity = directionToBoss * (speed * 1.3f);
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
            if (target != null)
            {
                // 1. Dapatkan arah dasar menuju Player
                Vector2 directionToPlayer = ((Vector2)target.position - (Vector2)transform.position).normalized;

                // 2. Hitung vektor tegak lurus (perpendicular) untuk arah belokan gelombang
                Vector2 perpendicular = new Vector2(-directionToPlayer.y, directionToPlayer.x);

                // 3. Gunakan rumus Sinusoidal untuk menghasilkan efek meliuk/berbelok acak seiring waktu
                Vector2 waveOffset = perpendicular * Mathf.Sin(Time.time * waveFrequency) * waveAmplitude;

                // 4. Gabungkan arah lurus homing dengan liukan gelombang
                Vector2 finalDirection = (directionToPlayer * speed + waveOffset).normalized;

                if (rb != null)
                {
                    rb.linearVelocity = finalDirection * speed;
                    float angle = Mathf.Atan2(finalDirection.y, finalDirection.x) * Mathf.Rad2Deg;
                    transform.rotation = Quaternion.Euler(0, 0, angle);
                }
            }
        }
    }

    private void CounterProjectile()
    {
        isCountered = true;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.cyan;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCountered)
        {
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
}