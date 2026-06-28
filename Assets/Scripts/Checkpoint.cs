using TMPro;
using UnityEngine;
using System.Collections;

// --- SOLUSI ERROR AMBIGUOUS REFERENCE ---
// Menegaskan kepada compiler untuk menggunakan kelas Debug milik UnityEngine
using Debug = UnityEngine.Debug;
// ----------------------------------------

public class Checkpoint : MonoBehaviour
{
    [SerializeField] private TextMeshPro CheckpointSetMsg;
    [SerializeField] private float CheckpointMsgTime = 5f;

    [Header("Spawn Settings")]
    [Tooltip("Masukkan object PlayerSpawn dari Hierarchy ke sini")]
    [SerializeField] private Transform playerSpawn;

    private bool isCheckpointUsed = false;

    private void Awake()
    {
        if (CheckpointSetMsg != null)
        {
            CheckpointSetMsg.enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (!isCheckpointUsed)
            {
                isCheckpointUsed = true;

                // Memulihkan darah pemain sebanyak 50
                Player player = collision.GetComponent<Player>();
                if (player != null)
                {
                    player.Heal(50f);
                }

                if (playerSpawn != null)
                {
                    playerSpawn.position = transform.position;
                    Debug.Log("Spawnpoint diperbarui ke posisi Checkpoint!");
                }
                else
                {
                    Debug.LogWarning("PlayerSpawn belum dimasukkan!");
                }

                if (CheckpointSetMsg != null)
                {
                    CheckpointSetMsg.enabled = true;
                    StartCoroutine(DestroyTextAfterTime());
                }
            }
        }
    }

    private IEnumerator DestroyTextAfterTime()
    {
        yield return new WaitForSeconds(CheckpointMsgTime);

        if (CheckpointSetMsg != null)
        {
            Destroy(CheckpointSetMsg.gameObject);
        }
    }
}