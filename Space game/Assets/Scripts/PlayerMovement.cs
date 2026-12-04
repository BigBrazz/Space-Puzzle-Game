using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMoverment : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float crouchSpeed = 2.5f;
    [SerializeField] private float jumpForce = 6f;

    [Header("Crouch")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private float standingCameraHeight = 0.8f;
    [SerializeField] private float crouchingCameraHeight = 0.4f;

    [Header("Ground check")]
    [Tooltip("Layers that count as floor for jumping.")]
    [SerializeField] private LayerMask groundMask = ~0;
    [Tooltip("How far below the feet to look for floor.")]
    [SerializeField] private float groundCheckDistance = 0.12f;
    [Tooltip("Surfaces steeper than this (walls, cliffs) do not count as ground.")]
    [SerializeField] private float maxSlopeAngle = 50f;

    private Rigidbody rb;
    private CapsuleCollider capsule;
    private Vector3 moveDirection;
    private bool isGrounded;
    private bool isCrouching;
    private bool jumpQueued;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
    }

    private void Update()
    {
        if (!GameUI.IsPlaying)
        {
            moveDirection = Vector3.zero;
            jumpQueued = false;
            return;
        }

        // Only a real floor under the feet counts - touching a wall or any other object does not.
        isGrounded = CheckGrounded();

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;

        moveDirection = (horizontal * right + vertical * forward).normalized;

        isCrouching = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        if (cameraHolder != null)
        {
            Vector3 camPos = cameraHolder.localPosition;
            float targetHeight = isCrouching ? crouchingCameraHeight : standingCameraHeight;
            camPos.y = Mathf.Lerp(camPos.y, targetHeight, Time.deltaTime * 10f);
            cameraHolder.localPosition = camPos;
        }

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            jumpQueued = true;
        }
    }

    private bool CheckGrounded()
    {
        if (capsule == null)
            return false;

        float r = capsule.radius * 0.9f;
        Vector3 feet = transform.TransformPoint(capsule.center)
                       + Vector3.down * (capsule.height * 0.5f - capsule.radius);

        if (Physics.SphereCast(feet, r, Vector3.down, out RaycastHit hit,
                               groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            return Vector3.Angle(hit.normal, Vector3.up) <= maxSlopeAngle;
        }

        return false;
    }

    private void FixedUpdate()
    {
        float currentSpeed = isCrouching ? crouchSpeed : moveSpeed;
        rb.MovePosition(rb.position + moveDirection * currentSpeed * Time.fixedDeltaTime);

        if (jumpQueued)
        {
            jumpQueued = false;

            // Re-check at the moment of the jump so a queued jump can never fire in mid-air.
            if (!CheckGrounded())
                return;

            Vector3 velocity = rb.velocity;
            velocity.y = jumpForce;
            rb.velocity = velocity;
        }
    }
}
