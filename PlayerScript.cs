using UnityEngine;

public class Playermovement : MonoBehaviour
{
    [Header("Components")]
    [HideInInspector]
    public CharacterController mCharacterController;

    public Animator mAnimator;

    [Header("Movement Settings")]
    public float mWalkSpeed = 0.5f;
    public float mRotationSpeed = 12.0f;

    [Header("Jump Settings")]
    public float mGravity = -20.0f;
    public float mJumpHeight = 1.0f;

    [Header("Ground Detection")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.2f;
    private bool isGrounded;

    [Header("Joystick")]
    
    public FixedJoystick mJoystick;

    private float hInput;
    private float vInput;

    private Vector3 mVelocity;

    private void Start()
    {
        mCharacterController =
            GetComponent<CharacterController>();

        if (mCharacterController == null)
        {
            Debug.LogError(
                "CharacterController is missing!"
            );
        }
    }

    private void Update()
    {
        HandleInputs();
        Move();
        ApplyGravity();
    }

    public void HandleInputs()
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

    
    public void Move()
    {
        if (mCharacterController == null)
            return;

        Vector3 movement = new Vector3(
            hInput,
            0f,
            vInput
        );

        movement = Vector3.ClampMagnitude(movement, 1f);

        mCharacterController.Move(
            movement * mWalkSpeed * Time.deltaTime
        );

        if (movement.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(movement);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                mRotationSpeed * Time.deltaTime
            );
        }

        if (mAnimator != null)
        {
            mAnimator.SetFloat("PosX", hInput);
            mAnimator.SetFloat("PosZ", vInput);
        }
    }

    private void ApplyGravity()
    {
        if (mCharacterController == null)
            return;

        CheckGround();

        if (isGrounded && mVelocity.y < 0f)
        {
            mVelocity.y = -2f;
        }

        mVelocity.y += mGravity * Time.deltaTime;

        mCharacterController.Move(
            mVelocity * Time.deltaTime
        );
    }

    public void Jump()
    {
        if (mCharacterController == null)
            return;

        CheckGround();

        if (!isGrounded)
            return;

        mVelocity.y = Mathf.Sqrt(
            mJumpHeight * -2f * mGravity
        );

        if (mAnimator != null)
        {
            mAnimator.SetTrigger("Jump");
        }
    }

    private void CheckGround()
    {
        if (mCharacterController == null)
            return;

        Vector3 origin =
            transform.position +
            mCharacterController.center;

        float halfHeight =
            mCharacterController.height * 0.5f;

        origin.y -= halfHeight;

        isGrounded = Physics.SphereCast(
            origin + Vector3.up * 0.05f,
            mCharacterController.radius * 0.8f,
            Vector3.down,
            out RaycastHit hit,
            groundCheckDistance + 0.05f,
            groundLayer,QueryTriggerInteraction.Ignore
        );
    }
}
