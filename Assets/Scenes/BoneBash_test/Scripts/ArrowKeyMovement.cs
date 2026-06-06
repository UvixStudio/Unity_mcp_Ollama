using UnityEngine;

[RequireComponent(typeof(Animator))]
public class ArrowKeyMovement : MonoBehaviour
{
    [Header("Movement Speeds (in animation units, multiplied by character scale)")]
    [Tooltip("Mixamo walk velocity ~1.4. Multiplied automatically by transform scale.")]
    public float walkSpeed   = 1.5f;
    public float sprintSpeed = 3.5f;
    public float rotateSpeed = 10f;

    [Tooltip("Scale movement speed by character scale to match animation foot motion")]
    public bool  scaleSpeedByTransform = true;

    [Header("Animator Speed Values (must match MoveBlend thresholds: 0=Idle, 0.5=Walk, 1=Run)")]
    public float walkBlend   = 0.5f;   // Blend tree value for walk (arrow keys)
    public float runBlend    = 1f;     // Blend tree value for run (Shift + arrows)

    Animator _anim;

    void Awake() => _anim = GetComponent<Animator>();

    void Update()
    {
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        bool  sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        Vector3 dir = new Vector3(h, 0f, v);
        float magnitude = dir.magnitude;

        float moveSpeed   = sprinting ? sprintSpeed   : walkSpeed;
        float animTarget  = magnitude < 0.1f ? 0f : (sprinting ? runBlend : walkBlend);

        // Scale movement speed by character scale so animation matches translation
        if (scaleSpeedByTransform)
            moveSpeed *= transform.localScale.x;

        // Move forward in direction of input
        if (magnitude > 0.1f)
        {
            transform.Translate(dir.normalized * moveSpeed * Time.deltaTime, Space.World);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(dir),
                rotateSpeed * Time.deltaTime);
        }

        // Character always rotates to face its movement direction,
        // so every move is a "forward" gait (no backward/run-back state).
        _anim.SetFloat("Speed", animTarget, 0.1f, Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.Space))
            _anim.SetTrigger("Attack");
    }
}
