using UnityEngine;

public class BossLaser : MonoBehaviour
{
    [Header("Continuous Damage Settings")]
    [Tooltip("Jeda waktu antar-damage ketika bersentuhan dengan laser")]
    public float damageInterval = 0.1f;
    private float nextDamageTime = 0f;

    [Header("Position Offset Settings")]
    [Tooltip("Geser posisi laser agar ujungnya pas menempel di mulut/firePoint Bos. Contoh geser sumbu Y atau X di prefab Anda.")]
    public Vector3 laserOffset = Vector3.zero;

    private Transform playerTarget;
    private Transform firePoint;

    public void Initialize(Transform targetPlayer, Transform bossFirePoint, float duration)
    {
        playerTarget = targetPlayer;
        firePoint = bossFirePoint;

        // 1. Menempelkan laser sebagai anak (child) dari firePoint.
        transform.SetParent(firePoint);

        // Menggunakan offset kustom yang dapat diatur dari Inspector agar ujungnya pas di mulut
        transform.localPosition = laserOffset;

        // 2. Mengunci rotasi lokal ke 90 derajat (agar tetap memanjang horizontal)
        transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        // 3. Hancurkan objek laser otomatis setelah durasi habis
        Destroy(gameObject, duration);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            if (Time.time >= nextDamageTime)
            {
                Player player = collision.GetComponent<Player>();
                if (player != null)
                {
                    player.TakeDamage(1f); // Mengurangi HP pemain sebanyak 1
                }
                nextDamageTime = Time.time + damageInterval;
            }
        }
    }
}