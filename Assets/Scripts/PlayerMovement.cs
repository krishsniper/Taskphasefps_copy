using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float jumpForce = 50f;

    public LayerMask groundMask;
    public AudioClip footStepSFX;

    public Transform groundCheck;
    public float groundDistance = 0.4f;

    private Rigidbody rb;
    private Vector2 moveInput;
    private bool isGrounded;
    private PlayerInput playerInput;

    [SerializeField] private float speedBoostUntil;
    [SerializeField] private float speedBoostMultiplier = 1.25f;
    void Start()

    {
        rb = GetComponent<Rigidbody>();
        playerInput = new PlayerInput();
        StartCoroutine(PlayFootSteps());


    }
    void Update()
    {
        CheckGround();
    }
    private void FixedUpdate()
    {
        MovePlayer();

    }

    void OnJump()
    {
        if (isGrounded)
        {
            rb.AddForce(new Vector3 (0, jumpForce, 0), ForceMode.Impulse);
        }
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        speedBoostMultiplier = multiplier;
        speedBoostUntil = Time.time + duration;
    }

    void CheckGround()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance,groundMask);
    }

    void OnMovement(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }
    void MovePlayer()
    {
        Vector3 direction = transform.right * moveInput.x + transform.forward * moveInput.y;
        direction.Normalize();
        float currentSpeed = Time.time < speedBoostUntil ? moveSpeed * speedBoostMultiplier : moveSpeed;
        rb.linearVelocity = new Vector3(direction.x * currentSpeed, rb.linearVelocity.y, direction.z * currentSpeed);
    }

    IEnumerator PlayFootSteps()
    {
        while (true)
        {
            if (isGrounded && rb.linearVelocity.magnitude > 0.1f)
            {
                AudioManager.instance.playSFX(footStepSFX);
                yield return new WaitForSeconds(0.5f);
            }
            else
            {
                yield return null;
            }
        }
    }
}
