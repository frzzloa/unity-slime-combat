using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 10f;
    [SerializeField] private float rotationSpeed = 15f;

    [Header("Combat")]
    [SerializeField] private float attackLookAtRange = 5f;
    [SerializeField] private float attackDuration = 1.2f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 10f;

    [Header("Ground Check")]
    [SerializeField] private float groundCheckOffset = 0.05f;
    [SerializeField] private float groundCheckRadius = 0.4f;
    [SerializeField] private LayerMask groundLayer = 1;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private float animDamp = 10f;

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;
    private Vector2 moveInput;
    private bool jumpQueued;
    private bool runPressed;
    private bool isGrounded;
    private float currentSpeed;
    private float animVelX, animVelY, animSpeed;
    private InputAction moveAction, jumpAction, sprintAction, attackAction;
    private Transform mainCameraTransform;
    private Transform enemyTarget;

    [Header("Form Switching")]
    [SerializeField] private GameObject mannequin;
    [SerializeField] private GameObject slimeVisual;
    [SerializeField] private GameObject slimeBlob;
    [SerializeField] private GameObject slimeSphere;
    [SerializeField] private KeyCode toggleKey = KeyCode.E;
    [SerializeField] private float humanHeight = 2f;
    [SerializeField] private float slimeHeight = 1f;
    [SerializeField] private DualFormController dualFormController;
    public bool IsSlimeForm { get; private set; }
    [SerializeField] private float slimeSpeedMul = 0.75f;

    [Header("Slime Ability")]
    [SerializeField] private float trapCooldown = 2f;
    [SerializeField] private Material slimeTrapMaterial;
    [SerializeField] private GameObject slimeBurstPrefab;
    private float lastTrapTime = -999f;

    private float attackEndTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var pi = GetComponent<UnityEngine.InputSystem.PlayerInput>();
        if (pi != null) Destroy(pi);
    }

    private void Start()
    {
        var lookTarget = GameObject.Find("CameraLookTarget");
        mainCameraTransform = lookTarget != null ? lookTarget.transform : Camera.main?.transform;

        var enemy = GameObject.Find("Enemy_00");
        if (enemy != null) enemyTarget = enemy.transform;

        if (animator == null) animator = GetComponent<Animator>();
        if (dualFormController == null) dualFormController = GetComponent<DualFormController>();

        if (inputActions != null)
        {
            var map = inputActions.FindActionMap("Player");
            if (map != null)
            {
                moveAction = map.FindAction("Move");
                jumpAction = map.FindAction("Jump");
                sprintAction = map.FindAction("Sprint");
                attackAction = map.FindAction("Attack");
            }
        }

        animator.SetFloat("IsCombat", 1f);
        AttachWeaponToRightHand();
    }

    private void AttachWeaponToRightHand()
    {
        Transform sword = null, rightHand = null;
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Katana_sword") sword = t;
            if (t.name == "DEF-hand.R") rightHand = t;
        }
        if (sword == null || rightHand == null) return;
        sword.SetParent(rightHand);
        sword.localPosition = new Vector3(0.033f, -0.034f, -0.08f);
        sword.localRotation = Quaternion.Euler(-128.575f, -14.291f, -99.186f);
    }

    private void OnEnable() { if (inputActions != null) inputActions.Enable(); }
    private void OnDisable() { if (inputActions != null) inputActions.Disable(); }

    private void Update()
    {
        ReadInput();
        GroundedCheck();
        if (!isGrounded) jumpQueued = false;
        else if (jumpQueued && animator != null) animator.SetTrigger("Jump");
        DriveAnimator();
    }

    private void ReadInput()
    {
        if (moveAction != null) moveInput = moveAction.ReadValue<Vector2>();
        if (sprintAction != null) runPressed = sprintAction.ReadValue<float>() > 0.5f;
        if (jumpAction != null && jumpAction.WasPressedThisFrame()) jumpQueued = true;

        if (attackAction != null && attackAction.WasPressedThisFrame())
        {
            if (IsSlimeForm)
            {
                if (Time.time - lastTrapTime >= trapCooldown) { SpawnSlowTrap(); lastTrapTime = Time.time; }
            }
            else
            {
                AttackPressedTime = Time.time;
                attackEndTime = Time.time + attackDuration;
                IsAttacking = true;
                AudioSource.PlayClipAtPoint(Resources.Load<AudioClip>("Audio/Attack_Swing"), transform.position);
                if (animator != null) animator.SetTrigger("MeleeAttackA");
            }
        }

        if (Input.GetKeyDown(toggleKey) && dualFormController != null && dualFormController.CanManualToggle())
            dualFormController.SwitchToSlime();
    }

    private void GroundedCheck()
    {
        float feetY = transform.position.y + capsuleCollider.center.y - capsuleCollider.height * 0.5f;
        Vector3 c = new Vector3(transform.position.x, feetY - groundCheckOffset, transform.position.z);
        bool wasGrounded = isGrounded;
        isGrounded = Physics.CheckSphere(c, groundCheckRadius, groundLayer, QueryTriggerInteraction.Ignore);
        if (IsSlimeForm)
        {
            if (!wasGrounded && isGrounded) SwitchToBlob();
            else if (wasGrounded && !isGrounded) SwitchToSphere();
        }
    }

    private void DriveAnimator()
    {
        if (animator == null) return;
        animator.SetBool("IsGrounded", isGrounded);
        float mag = moveInput.magnitude;
        Vector2 target = mag < 0.01f ? Vector2.zero : moveInput / Mathf.Max(mag, 1f);
        float k = 1f - Mathf.Exp(-animDamp * Time.deltaTime);
        animVelX = Mathf.Lerp(animVelX, target.x, k);
        animVelY = Mathf.Lerp(animVelY, target.y, k);
        float ts = mag < 0.01f ? 0f : (runPressed ? 1.5f : 4f);
        animSpeed = Mathf.Lerp(animSpeed, ts, k);
        animator.SetFloat("VelocityX", animVelX);
        animator.SetFloat("VelocityY", animVelY);
        animator.SetFloat("Speed", animSpeed);
    }

    private void FixedUpdate()
    {
        if (IsAttacking && Time.time >= attackEndTime) IsAttacking = false;
        HandleJump();
        if (!IsAttacking) { HandleMovement(); HandleRotation(); }
        else HandleAttackRotation();
    }

    private void SwitchToBlob() { slimeBlob.SetActive(true); slimeSphere.SetActive(false); AlignSlimeToCapsule(); }
    private void SwitchToSphere() { slimeBlob.SetActive(false); slimeSphere.SetActive(true); AlignSlimeToCapsule(); }

    private void AlignSlimeToCapsule()
    {
        float y = capsuleCollider.center.y - capsuleCollider.height * 0.5f;
        slimeVisual.transform.localPosition = new Vector3(0, y, 0);
    }

    public float AttackPressedTime { get; set; } = float.NegativeInfinity;
    public bool IsAttacking { get; set; }
    public void EnableAttackHitbox() { var hb = GetComponentInChildren<MeleeHitbox>(); if (hb != null) hb.EnableHitbox(); }
    public void DisableAttackHitbox() { var hb = GetComponentInChildren<MeleeHitbox>(); if (hb != null) hb.DisableHitbox(); }
    public void SwitchToSlimeForm() { IsSlimeForm = true; ApplyFormVisual(true); }
    public void SwitchToHumanForm() { IsSlimeForm = false; ApplyFormVisual(false); }

    private void ApplyFormVisual(bool toSlime)
    {
        mannequin.SetActive(!toSlime);
        slimeVisual.SetActive(toSlime);
        if (animator != null) animator.SetBool("IsSlime", toSlime);
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Katana_sword" || t.name == "Katana_sheath")
                t.gameObject.SetActive(!toSlime);
        }
        float oldFeetY = transform.position.y + capsuleCollider.center.y - capsuleCollider.height * 0.5f;
        capsuleCollider.height = toSlime ? slimeHeight : humanHeight;
        capsuleCollider.center = new Vector3(0, 1, 0);
        float newFeetY = transform.position.y + capsuleCollider.center.y - capsuleCollider.height * 0.5f;
        transform.position += Vector3.up * (oldFeetY - newFeetY);
    }

    private void SpawnSlowTrap()
    {
        var trapGo = new GameObject("SlowTrap", typeof(SlowTrap));
        float feetY = transform.position.y + capsuleCollider.center.y - capsuleCollider.height * 0.5f;
        trapGo.transform.position = new Vector3(transform.position.x, feetY + 0.06f, transform.position.z);
        var trap = trapGo.GetComponent<SlowTrap>();
        if (slimeTrapMaterial != null) trap.SetMaterial(slimeTrapMaterial);
        if (slimeBurstPrefab != null) trap.SetBurstPrefab(slimeBurstPrefab);
    }

    private void HandleJump()
    {
        if (jumpQueued && isGrounded)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
            jumpQueued = false;
        }
        if (isGrounded) jumpQueued = false;
    }

    private void HandleMovement()
    {
        float baseSpeed = runPressed ? walkSpeed : runSpeed;
        currentSpeed = IsSlimeForm ? baseSpeed * slimeSpeedMul : baseSpeed;
        Vector3 dir = GetCameraRelativeMoveDirection();
        rb.linearVelocity = new Vector3(dir.x * currentSpeed, rb.linearVelocity.y, dir.z * currentSpeed);
    }

    private Vector3 GetCameraRelativeMoveDirection()
    {
        if (mainCameraTransform == null) return new Vector3(moveInput.x, 0f, moveInput.y).normalized;
        Vector3 fwd = mainCameraTransform.forward; fwd.y = 0f;
        Vector3 rgt = mainCameraTransform.right; rgt.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        if (rgt.sqrMagnitude < 0.001f) rgt = Vector3.right;
        fwd.Normalize(); rgt.Normalize();
        return (fwd * moveInput.y + rgt * moveInput.x).normalized;
    }

    private void HandleRotation()
    {
        if (mainCameraTransform == null) return;
        Vector3 fwd = mainCameraTransform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) return;
        fwd.Normalize();
        Quaternion target = Quaternion.LookRotation(fwd);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.fixedDeltaTime);
    }

    private void HandleAttackRotation()
    {
        if (enemyTarget == null) return;
        Vector3 dir = enemyTarget.position - transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;
        if (dist > attackLookAtRange || dist < 0.001f) return;

        Quaternion target = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.fixedDeltaTime);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        var cap = GetComponent<CapsuleCollider>();
        if (cap == null) return;
        float feetY = transform.position.y + cap.center.y - cap.height * 0.5f;
        Vector3 c = new Vector3(transform.position.x, feetY - groundCheckOffset, transform.position.z);
        Gizmos.color = Application.isPlaying && isGrounded ? new Color(0f, 1f, 0f, 0.35f) : new Color(1f, 0f, 0f, 0.35f);
        Gizmos.DrawSphere(c, groundCheckRadius);
    }
#endif
}
