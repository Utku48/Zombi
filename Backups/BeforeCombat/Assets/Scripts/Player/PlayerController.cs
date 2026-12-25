using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Min(0f)] public float moveSpeed = 5f;
    [Min(0f)] public float rotationSpeed = 10f;
    public Transform cameraTransform;
    public Animator animator;
    public MobileJoystick joystick;

    static readonly int RunningId = Animator.StringToHash("isRunning");
    Rigidbody body;
    Vector3 moveDirection;
    bool isRunning;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        animator.applyRootMotion = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.targetFrameRate = 60;
#endif
    }

    void Update()
    {
        Vector2 input = ReadInput();

        // Sadece kameranın yatay açısını kullan. Yukarı bakmak hızı değiştirmez.
        Quaternion yaw = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
        moveDirection = yaw * new Vector3(input.x, 0f, input.y);

        // İki eşik sınırda beklerken animasyonun titremesini önler.
        float threshold = isRunning ? 0.01f : 0.035f;
        isRunning = input.sqrMagnitude > threshold * threshold;
        animator.SetBool(RunningId, isRunning);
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
        if (moveDirection.sqrMagnitude < 0.000001f) return;

        // Y konumunu değiştirmeden hareket et, yerçekimini fiziğe bırak.
        Vector3 step = moveDirection * (moveSpeed * Time.fixedDeltaTime);
        body.MovePosition(body.position + step);

        Quaternion facing = Quaternion.LookRotation(moveDirection);
        float turn = 1f - Mathf.Exp(-rotationSpeed * Time.fixedDeltaTime);
        body.MoveRotation(Quaternion.Slerp(body.rotation, facing, turn));
    }

    void OnDisable()
    {
        moveDirection = Vector3.zero;
        isRunning = false;
        if (animator && animator.isActiveAndEnabled) animator.SetBool(RunningId, false);
    }
}
