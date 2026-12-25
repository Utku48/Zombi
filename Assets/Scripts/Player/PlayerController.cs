using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Min(0f)] public float moveSpeed = 5f;
    [Min(0f)] public float rotationSpeed = 10f;
    [Min(1f)] public float acceleration = 52f;
    [Min(0.1f)] public float runClipSpeed = 5f;
    public Transform cameraTransform;
    public Animator animator;
    public MobileJoystick joystick;

    static readonly int RunningId = Animator.StringToHash("isRunning");
    static readonly int StrideId = Animator.StringToHash("Stride");
    Rigidbody body;
    PlayerCombat combat;
    Vector3 moveDirection;
    Vector3 lastPosition;
    bool isRunning;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        combat = GetComponent<PlayerCombat>();
        animator.applyRootMotion = false;
        lastPosition = body.position;
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.targetFrameRate = 60;
#endif
    }

    void Update()
    {
        Vector2 input = ReadInput();
        // Kameranın eğimi hızı değiştirmesin.
        Quaternion yaw = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
        moveDirection = yaw * new Vector3(input.x, 0f, input.y);
    }

    Vector2 ReadInput()
    {
        if (joystick && joystick.IsHeld) return joystick.InputVector;
#if UNITY_EDITOR || UNITY_STANDALONE
        Vector2 keys = Vector2.zero;
        if (Input.GetKey(KeyCode.W)) keys.y++;
        if (Input.GetKey(KeyCode.S)) keys.y--;
        if (Input.GetKey(KeyCode.D)) keys.x++;
        if (Input.GetKey(KeyCode.A)) keys.x--;
        return Vector2.ClampMagnitude(keys, 1f);
#else
        return Vector2.zero;
#endif
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        // Son fizik adımında gerçekten gidilen mesafe, duvar önünde koşmayı da önler.
        Vector3 travel = body.position - lastPosition;
        lastPosition = body.position;
        travel.y = 0f;
        UpdateGait(travel.magnitude / dt, dt);

        float speed = moveSpeed * (combat && combat.IsBlocking ? combat.blockSpeedFactor : 1f);
        Vector3 velocity = body.velocity;
        Vector3 target = moveDirection * speed;
        // Kapsülün yuvarlak tabanı kaldırım kenarında yatay hızı yukarı itişe çevirir.
        // Sadece zemine yakınken bu itişi sınırla, düşüş hızını koru.
        if (velocity.y > 0.5f && Physics.Raycast(body.position + Vector3.up * 0.12f,
                Vector3.down, 0.24f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            velocity.y = 0.5f;

        target.y = velocity.y;
        body.velocity = Vector3.MoveTowards(velocity, target, acceleration * dt);

        if (moveDirection.sqrMagnitude < 0.0001f) return;
        Quaternion facing = Quaternion.LookRotation(moveDirection);
        float turn = 1f - Mathf.Exp(-rotationSpeed * dt);
        body.MoveRotation(Quaternion.Slerp(body.rotation, facing, turn));
    }

    void UpdateGait(float speed, float dt)
    {
        bool moving = speed > (isRunning ? 0.065f : 0.15f);
        if (moving != isRunning)
        {
            isRunning = moving;
            animator.SetBool(RunningId, moving);
        }

        // Animasyonun adım sıklığı analog hızı izler.
        float rate = Mathf.Clamp(speed / runClipSpeed, 0.12f, 1.85f);
        animator.SetFloat(StrideId, rate, 0.04f, dt);
    }

    void OnDisable()
    {
        moveDirection = Vector3.zero;
        isRunning = false;
        if (body && !body.isKinematic)
            body.velocity = new Vector3(0f, body.velocity.y, 0f);
        if (animator && animator.isActiveAndEnabled) animator.SetBool(RunningId, false);
    }
}
