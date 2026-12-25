using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(EquipmentController), typeof(Animator))]
public class PlayerCombat : MonoBehaviour
{
    [Range(0.1f, 1f)] public float blockSpeedFactor = 0.4f;
    [Min(0f)] public float attackCooldown = 0.18f;
    public bool IsBlocking { get; private set; }
    public bool IsAttacking { get; private set; }

    static readonly int Slash = Animator.StringToHash("Combat.Sword Attack");
    static readonly int Guard = Animator.StringToHash("Combat.Shield Block");
    Animator animator;
    EquipmentController equipment;
    int combatLayer;
    float nextAttack;
    bool touchBlock;
    bool keyboardBlock;
    bool fadingOut;

    void Awake()
    {
        animator = GetComponent<Animator>();
        equipment = GetComponent<EquipmentController>();
        combatLayer = animator.GetLayerIndex("Combat");
    }

    void LateUpdate()
    {
        if (!equipment.isEquipped)
        {
            if (IsAttacking || IsBlocking || fadingOut || touchBlock) ResetCombat();
            return;
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        keyboardBlock = Input.GetKey(KeyCode.LeftShift) && Application.isFocused;
#endif
        UpdateBlock();

#if UNITY_EDITOR || UNITY_STANDALONE
        // Joystick ve diğer UI tıklamalarını saldırı olarak işleme.
        if (Input.touchCount == 0 && Input.GetMouseButtonDown(0) &&
            (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject()))
            TryAttack();
#endif
        // Üst gövde ağırlığını değiştirirken bacaklar koşmaya devam eder.
        bool active = IsBlocking || (IsAttacking && !fadingOut);
        float weight = animator.GetLayerWeight(combatLayer);
        float targetWeight = active ? 1f : 0f;
        if (weight != targetWeight)
        {
            float duration = IsAttacking && active ? 0.055f : 0.1f;
            animator.SetLayerWeight(combatLayer,
                Mathf.MoveTowards(weight, targetWeight, Time.deltaTime / duration));
        }
    }

    public void SetDefenseHeld(bool held)
    {
        touchBlock = held && equipment.isEquipped;
        UpdateBlock();
    }

    void UpdateBlock()
    {
        // Savunma tuş bırakılana kadar sürer, saldırıyı yarıda kesmez.
        bool block = equipment.isEquipped && !IsAttacking && (touchBlock || keyboardBlock);
        if (IsBlocking == block) return;
        IsBlocking = block;
        if (block) animator.Play(Guard, combatLayer, 0f);
    }

    public void TryAttack()
    {
        if (!equipment.isEquipped || IsAttacking || IsBlocking || Time.time < nextAttack) return;
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKey(KeyCode.LeftShift)) return;
#endif
        StartCoroutine(Attack());
    }

    IEnumerator Attack()
    {
        IsAttacking = true;
        fadingOut = false;
        animator.Play(Slash, combatLayer, 0f);
        // Coroutine ana döngüyü durdurmadan animasyonun ilerlemesini bekler.
        bool hitPassed = false;
        int pendingFrames = 0;
        bool started = false;
        while (equipment.isEquipped)
        {
            yield return null;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(combatLayer);
            // LateUpdate'ten gelen komutu Animator bir sonraki karede işleyebilir.
            if (!started && (state.fullPathHash != Slash || state.normalizedTime >= 1f))
            {
                if (++pendingFrames < 4) continue;
                break;
            }
            started = true;
            if (state.fullPathHash != Slash || state.normalizedTime >= 1f) break;
            if (!hitPassed && state.normalizedTime >= 0.4f)
            {
                hitPassed = true;
                OnStrike();
            }
            fadingOut = state.normalizedTime >= 0.85f;
        }
        // Bekleme süresi vuruş animasyonu bittikten sonra başlar.
        nextAttack = Time.time + attackCooldown;
        IsAttacking = false;
        fadingOut = false;
        UpdateBlock();
    }

    void OnStrike()
    {
        // İleride hasar kontrolü burada yapılabilir.
    }

    void ResetCombat()
    {
        StopAllCoroutines();
        touchBlock = keyboardBlock = false;
        IsAttacking = IsBlocking = fadingOut = false;
        if (animator && combatLayer >= 0) animator.SetLayerWeight(combatLayer, 0f);
    }

    void OnDisable() => ResetCombat();

    void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelDefense();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) CancelDefense();
    }

    void CancelDefense()
    {
        keyboardBlock = false;
        SetDefenseHeld(false);
    }
}
