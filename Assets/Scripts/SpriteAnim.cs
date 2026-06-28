using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAnimationController : MonoBehaviour
{
    private Animator anim;

    void Start()
    {
        // Get the Animator component attached to this GameObject
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        // Option A: Continuous State (e.g., Holding 'D' or Right Arrow to Run)
        if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed ||
        Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed)
        {
            anim.SetBool("IsRunning", true);
        }
        else
        {
            anim.SetBool("IsRunning", false);
        }

    }
}