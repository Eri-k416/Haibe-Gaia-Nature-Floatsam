using UnityEngine;

public class MovingPlatformPlatform : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Drag your targetPos empty GameObject here in the Inspector")]
    [SerializeField] private Transform targetPos;

    [Header("Settings")]
    [SerializeField] private float speed = 3f;
    [SerializeField] private float waitTime = 0.5f; // pause after hitting target

    private Vector2 startPos;
    private Vector2 currentDestination;
    private float waitTimer;

    void Start()
    {
        // original starting position
        startPos = transform.position;

        // target position
        currentDestination = targetPos.position;
    }

    void Update()
    {
        // wait timer
        if (waitTimer > 0)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        // platform move
        transform.position = Vector2.MoveTowards(transform.position, currentDestination, speed * Time.deltaTime);

        if (Vector2.Distance(transform.position, currentDestination) < 0.01f)
        {
            // trigger wait time
            waitTimer = waitTime;

            // swap destination
            if (currentDestination == (Vector2)targetPos.position)
            {
                currentDestination = startPos;
            }
            else
            {
                currentDestination = targetPos.position;
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        Debug.Log("collided!");
        // When the player lands on the platform, make them a child so they move with it
        if (collision.gameObject.CompareTag("Player"))
        {
            collision.transform.SetParent(this.transform);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        // When the player jumps off, remove them as a child
        if (collision.gameObject.CompareTag("Player"))
        {
            collision.transform.SetParent(null);
        }
    }
}
