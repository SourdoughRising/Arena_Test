using UnityEngine;

[RequireComponent(typeof(LaunchableEntity))]
[RequireComponent(typeof(Rigidbody))]
public class DragLaunchController : MonoBehaviour
{
    [Header("Launch Settings")]
    [Tooltip("Minimum screen-space drag before we consider it a launch (pixels).")]
    public float minDragDistance = 10f;   // pixels

    [Tooltip("Maximum screen-space drag that counts toward speed (pixels).")]
    public float maxDragDistance = 300f;  // pixels

    [Tooltip("Base launch speed before drag is applied.")]
    public float baseSpeed = 5f;

    [Tooltip("How much additional speed per pixel of drag.")]
    public float dragSpeedScale = 0.05f;

    private Vector3 dragStartWorld;

    [Header("Jump Settings")]
    [Tooltip("Upward velocity applied on jump.")]
    public float jumpForce = 10f;

    [Header("Air Mass Settings")]
    public float baseMass = 1f;
    public float maxMass = 10f;
    public float massGainPerSecond = 2f;
    public float massLosePerSecond = 3f;

    [Header("Custom Gravity Settings")]
    [Tooltip("Extra gravity multiplier while in the air, scaled by mass.")]
    public float gravityMultiplier = 20f;

    [Header("Aim Preview")]
    [Tooltip("Optional LineRenderer to show drag/aim line.")]
    public LineRenderer aimLine;
    public float previewLengthScale = 0.2f; // (kept from original in case you want it later)

    private LaunchableEntity launchEntity;
    private Rigidbody rb;
    private Camera mainCam;

    private bool isDragging = false;
    private Vector2 dragStart;
    private Vector2 dragEnd;

    // Exposed for HUD
    public Vector3 PredictedLaunchVelocity { get; private set; }
    public float PredictedAngleDegrees { get; private set; }

    private void Awake()
    {
        launchEntity = GetComponent<LaunchableEntity>();
        rb = GetComponent<Rigidbody>();
        mainCam = Camera.main;

        baseMass = rb.mass;

        if (aimLine != null)
        {
            aimLine.positionCount = 2;
            aimLine.enabled = false;
        }
    }

    private void Update()
    {
        HandleLaunchInput();
        HandleJumpInput();

        if (isDragging)
            UpdateDragPreview(Pointer.Position);   // uses your existing Pointer helper
    }

    private void FixedUpdate()
    {
        UpdateAirMass();
        ApplyMassBasedGravity();
    }

    // ---- MASS & GRAVITY ----

    private void UpdateAirMass()
    {
        if (!launchEntity.IsGrounded)
        {
            rb.mass += massGainPerSecond * Time.fixedDeltaTime;
            rb.mass = Mathf.Min(rb.mass, maxMass);
        }
        else
        {
            if (rb.mass > baseMass)
            {
                rb.mass -= massLosePerSecond * Time.fixedDeltaTime;
                rb.mass = Mathf.Max(rb.mass, baseMass);
            }
        }
    }

    private void ApplyMassBasedGravity()
    {
        if (!launchEntity.IsGrounded)
        {
            float extraForce = rb.mass * gravityMultiplier;
            rb.AddForce(Vector3.down * extraForce, ForceMode.Acceleration);
        }
    }

    // ---- INPUT: LAUNCH + JUMP ----

    private void HandleLaunchInput()
    {
        if (Pointer.DownThisFrame)
        {
            isDragging = true;
            dragStart = Pointer.Position;

            float depth = mainCam.WorldToScreenPoint(transform.position).z;
            dragStartWorld = mainCam.ScreenToWorldPoint(
                new Vector3(dragStart.x, dragStart.y, depth));
        }
        else if (Pointer.UpThisFrame && isDragging)
        {
            isDragging = false;
            dragEnd = Pointer.Position;

            UpdateDragPreview(dragEnd);
            TryLaunch();

            PredictedLaunchVelocity = Vector3.zero;
            PredictedAngleDegrees = 0f;
            if (aimLine != null) aimLine.enabled = false;
        }
    }

    private void HandleJumpInput()
    {
        if (!Pointer.JumpDownThisFrame)
            return;

        // Simple jump here so we don't depend on a TryJump() on LaunchableEntity.
        if (!launchEntity.IsGrounded)
            return;

        Vector3 vel = rb.linearVelocity;
        vel.y = jumpForce;
        rb.linearVelocity = vel;
    }

    // ---- SLINGSHOT PREVIEW ----

    private void UpdateDragPreview(Vector2 currentPointerPos)
    {
        Vector2 dragVectorScreen = currentPointerPos - dragStart;
        float dragMagnitude = dragVectorScreen.magnitude;

        if (dragMagnitude < minDragDistance)
        {
            PredictedLaunchVelocity = Vector3.zero;
            PredictedAngleDegrees = 0f;
            if (aimLine != null) aimLine.enabled = false;
            return;
        }

        float clampedMag = Mathf.Clamp(dragMagnitude, minDragDistance, maxDragDistance);

        float depth = mainCam.WorldToScreenPoint(transform.position).z;

        Vector3 pointerWorld = mainCam.ScreenToWorldPoint(
            new Vector3(currentPointerPos.x, currentPointerPos.y, depth));

        Vector3 lineWorld = pointerWorld - dragStartWorld;

        if (lineWorld.sqrMagnitude < 0.0001f)
        {
            PredictedLaunchVelocity = Vector3.zero;
            PredictedAngleDegrees = 0f;
            if (aimLine != null) aimLine.enabled = false;
            return;
        }

        Vector3 lineDirWorld = lineWorld.normalized;

        // slingshot: force is opposite the pull direction
        Vector3 forceDirWorld = -lineDirWorld;

        float speed = baseSpeed + clampedMag * dragSpeedScale;
        PredictedLaunchVelocity = forceDirWorld * speed;

        Vector2 forceDir2D = new Vector2(forceDirWorld.x, forceDirWorld.y);
        PredictedAngleDegrees = Vector2.Angle(Vector2.up, forceDir2D);

        if (aimLine != null)
        {
            aimLine.enabled = true;
            aimLine.SetPosition(0, dragStartWorld);
            aimLine.SetPosition(1, pointerWorld);
        }
    }

    private void TryLaunch()
    {
        if (PredictedLaunchVelocity == Vector3.zero)
            return;

        // Actually launch � use Rigidbody velocity, same as your original intent.
        rb.linearVelocity = PredictedLaunchVelocity;
    }
}
