using UnityEngine;

public class ParallaxBackground : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float parallaxMultiplier;

    private Vector3 lastCameraPosition;
    private float initialYPosition;

    private void Start()
    {
        lastCameraPosition = cameraTransform.position;
        initialYPosition = transform.position.y; // Catat posisi Y awal di sini
    }

    private void LateUpdate()
    {
        Vector3 deltaMovement = cameraTransform.position - lastCameraPosition;

        // Gerakkan X berdasarkan pergerakan kamera
        float newXPosition = transform.position.x + (deltaMovement.x * parallaxMultiplier);

        // Setel posisi baru: X berubah, Y dikunci ke posisi awal, Z tetap sama
        transform.position = new Vector3(newXPosition, initialYPosition, transform.position.z);

        lastCameraPosition = cameraTransform.position;
    }
}
