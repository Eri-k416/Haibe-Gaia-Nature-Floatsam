using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
public class FragileGround : MonoBehaviour
{
    [SerializeField] private float breakDelay = 0.5f;

    [SerializeField] private float respawnDelay = 2.0f;

    [SerializeField] private float flashInterval = 0.1f;

    [SerializeField] private Color dimColor = new Color(0.5f, 0.5f, 0.5f, 1f);

    private TilemapRenderer tilemapRenderer;
    private Tilemap tilemap;
    [SerializeField] private BoxCollider2D groundCollider;
    private Color originalColor;

    // This prevents the coroutine from triggering multiple times if the player jumps on it repeatedly
    private bool isBreaking = false;

    private void Start()
    {
        // Grab the components attached to this GameObject
        tilemapRenderer = GetComponent<TilemapRenderer>();
        tilemap = GetComponent<Tilemap>();

        originalColor = tilemap.color;
    }

    public void TriggerBreak(GameObject touchObject)
    {
        if (touchObject.CompareTag("Player") && !isBreaking)
        {
            Debug.Log("Touched fragile ground!");
            StartCoroutine(BreakAndRespawn());
        }
    }

    private IEnumerator BreakAndRespawn()
    {
        isBreaking = true;

        yield return new WaitForSeconds(breakDelay);

        float timer = 0f;
        bool isDim = false;

        //flash
        while (timer < breakDelay)
        {
            // flash color telegraph
            tilemap.color = isDim ? originalColor : dimColor;
            isDim = !isDim;

            // wait for the flash interval, but don't wait longer than the remaining time
            float timeToWait = Mathf.Min(flashInterval, breakDelay - timer);
            yield return new WaitForSeconds(timeToWait);

            timer += timeToWait;
        }

        // reset
        tilemap.color = originalColor;

        // make invisible
        tilemapRenderer.enabled = false;
        groundCollider.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        // uninvisible
        tilemapRenderer.enabled = true;
        groundCollider.enabled = true;

        // reset state
        isBreaking = false;
    }
}