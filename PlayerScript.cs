using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class Playermovement : MonoBehaviour
{
    [Header("Components")]
    public Animator mAnimator;
    public FixedJoystick mJoystick;

    private Rigidbody rb;
    private Transform arCamera;

    [Header("Movement Settings")]
    public float mWalkSpeed = 3f;
    public float rotationSpeed = 12f;

    [Header("Jump Settings")]
    public float mJumpHeight = 1.5f;
    public float jumpCooldown = 0.8f;

    private bool canJump = true;

    private float hInput;
    private float vInput;

    private Vector3 cameraForward;
    private Vector3 cameraRight;

    //For the rigidbody as something the player glicth through the map
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = true;
        rb.isKinematic = false;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;
    }

    private void Start()
    {
        if (mAnimator == null)
            mAnimator = GetComponentInChildren<Animator>();

        if (mJoystick == null)
            mJoystick = FindFirstObjectByType<FixedJoystick>();

        //Automatically get the AR Camera
        if (Camera.main != null)
        {
            arCamera = Camera.main.transform;
        }
    }

    private void Update()
    {
        HandleInputs();

        if (mAnimator != null)
        {
            mAnimator.SetFloat("PosX", hInput);
            mAnimator.SetFloat("PosZ", vInput);
        }
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void HandleInputs()
    {
        if (mJoystick == null)
        {
            hInput = 0f;
            vInput = 0f;
            return;
        }

        hInput = mJoystick.Horizontal;
        vInput = mJoystick.Vertical;
    }

    private void Move()
    {
        if (arCamera == null)
            return;

        //Get the phone camera's forward and right directions
        cameraForward = arCamera.forward;
        cameraRight = arCamera.right;

        //Ignore camera tilt
        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        //Camera-relative joystick movement
        Vector3 movement =
            cameraForward * vInput +
            cameraRight * hInput;

        movement = Vector3.ClampMagnitude(movement, 1f);

        //Preserve vertical velocity
        Vector3 velocity = rb.linearVelocity;

        velocity.x = movement.x * mWalkSpeed;
        velocity.z = movement.z * mWalkSpeed;

        rb.linearVelocity = velocity;

        //Rotate player towards movement direction
        if (movement.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(movement);

            Quaternion newRotation = Quaternion.Slerp(
                rb.rotation,
                targetRotation,
                rotationSpeed * Time.fixedDeltaTime
            );

            rb.MoveRotation(newRotation);
        }
    }

    public void Jump()
    {
        if (!canJump)
        {
            return;
        }

        PerformJump();

        canJump = false;

        CancelInvoke(nameof(ResetJump));
        Invoke(nameof(ResetJump), jumpCooldown);
    }

    private void PerformJump()
    {
        float jumpVelocity = Mathf.Sqrt(
            mJumpHeight * -2f * Physics.gravity.y
        );

        Vector3 velocity = rb.linearVelocity;
        velocity.y = jumpVelocity;

        rb.linearVelocity = velocity;

        if (mAnimator != null)
            mAnimator.SetTrigger("Jump");
    }

    private void ResetJump()
    {
        canJump = true;
    }
}



