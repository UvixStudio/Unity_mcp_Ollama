using UnityEngine;

public class BasketballBounce : MonoBehaviour
{
    [Header("Bounce Settings")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float bounciness = 0.8f; // Elasticity factor (0-1)
    [SerializeField] private float groundLevel = 0.5f; // Height of the floor
    
    private Vector3 velocity;
    private bool isGrounded = false;

    void Start()
    {
        // Start with zero velocity
        velocity = Vector3.zero;
    }

    void Update()
    {
        // Apply gravity
        velocity.y += gravity * Time.deltaTime;
        
        // Move the ball
        transform.position += velocity * Time.deltaTime;
        
        // Check if ball hit the ground
        if (transform.position.y <= groundLevel)
        {
            // Position ball exactly on ground
            Vector3 pos = transform.position;
            pos.y = groundLevel;
            transform.position = pos;
            
            // Bounce with elasticity
            velocity.y = -velocity.y * bounciness;
            
            // Stop bouncing if velocity is too small
            if (Mathf.Abs(velocity.y) < 0.1f)
            {
                velocity.y = 0;
                isGrounded = true;
            }
        }
    }
}
