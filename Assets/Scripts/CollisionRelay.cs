using UnityEngine;

public class CollisionRelay : MonoBehaviour
{
    private FragileGround parentScript;

    private void Start()
    {
        parentScript = GetComponentInParent<FragileGround>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (parentScript != null)
        {
            parentScript.TriggerBreak(collision.gameObject);
        }
    }
}
