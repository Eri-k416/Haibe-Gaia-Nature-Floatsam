using UnityEngine;

public class WindDraft : MonoBehaviour
{
    [SerializeField] private float windForce = 15f;

    public Vector2 GetDirection()
    {
        return transform.right;
    }

    public float GetForce()
    {
        return windForce;
    }
}
