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
    public float mWalkSpeed = 0.6f;
    public float rotationSpeed = 2f;
    public float inputDeadzone = 0.15f;

    [Header("Jump Settings")]
    public float mJumpHeight = 1f;
    public float jumpCooldown = 1.5f;

    private bool canJump = true;

    private float hInput;
    private float vInput;

    //Set up the rigidbody when the player is created as it was not working properly i double confirm it
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = true;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        //Prevent the player from falling over sideways
        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;
    }

    //Find the Animator,joystick and AR camera
    private void Start()
    {
        if (mAnimator == null)
            mAnimator = GetComponentInChildren<Animator>(true);

        if (mJoystick == null)
            mJoystick = FindFirstObjectByType<FixedJoystick>();

        if (Camera.main != null)
            arCamera = Camera.main.transform;
    }

    //Read joystick input and update the animation parameters
    private void Update()
    {
        HandleInputs();

        if (mAnimator != null)
        {
            mAnimator.SetFloat("PosX", hInput);
            mAnimator.SetFloat("PosZ", vInput);
        }
    }

    //Handle rigidbody movement during the physics update
    private void FixedUpdate()
    {
        Move();
    }

    //Get the horizontal and vertical joystick values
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

        //Ignore very small joystick movements to prevent unwanted movement
        if (Mathf.Abs(hInput) < inputDeadzone)
            hInput = 0f;

        if (Mathf.Abs(vInput) < inputDeadzone)
            vInput = 0f;
    }

    //Move the player based on the phone camera's direction
    private void Move()
    {
        if (arCamera == null)
            return;

        //Get the forward and right directions of the AR camera
        Vector3 cameraForward = arCamera.forward;
        Vector3 cameraRight = arCamera.right;

        //Remove the cameras vertical tilt
        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        //Convert joystick input into camera relative movement
        Vector3 movement =
            cameraForward * vInput +
            cameraRight * hInput;

        //Prevent diagonal movement from being faster
        movement = Vector3.ClampMagnitude(movement, 1f);

        //Change horizontal velocity while preserving vertical velocity
        Vector3 velocity = rb.linearVelocity;

        velocity.x = movement.x * mWalkSpeed;
        velocity.z = movement.z * mWalkSpeed;

        rb.linearVelocity = velocity;

        //Rotate the player towards the movement direction
        if (movement.sqrMagnitude > 0.04f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(movement);

            //Limit the turning speed to prevent sudden rotations
            Quaternion newRotation = Quaternion.RotateTowards(
                rb.rotation,
                targetRotation,
                rotationSpeed * 90f * Time.fixedDeltaTime
            );

            rb.MoveRotation(newRotation);
        }
    }

    //Called by the UI jump button
    public void Jump()
    {
        if (!canJump)
            return;

        PerformJump();

        //Start the jump cooldown
        canJump = false;

        CancelInvoke(nameof(ResetJump));
        Invoke(nameof(ResetJump), jumpCooldown);
    }

    //Calculate and apply the upward jump velocity
    private void PerformJump()
    {
        float jumpVelocity = Mathf.Sqrt(
            mJumpHeight * -2f * Physics.gravity.y
        );

        Vector3 velocity = rb.linearVelocity;
        velocity.y = jumpVelocity;

        rb.linearVelocity = velocity;

        //Play the jump animation
        if (mAnimator != null)
            mAnimator.SetTrigger("Jump");
    }

    //Allow the player to jump again after the cooldown
    private void ResetJump()
    {
        canJump = true;
    }
}
