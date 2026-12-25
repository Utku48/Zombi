using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EquipmentController : MonoBehaviour
{
    public bool isEquipped;
    public Transform swordHolder;
    public Transform shieldHolder;
    public GameObject sword;
    public GameObject shield;
    public GameObject combatControls;

    static readonly int EquippedId = Animator.StringToHash("isEquipped");
    Animator animator;
    bool lastApplied;

    void Awake()
    {
        animator = GetComponent<Animator>();
        UnequipWeapons();
    }

    void Update()
    {
        // Play Mode sırasında Inspector üzerinden de denenebilir.
        if (isEquipped != lastApplied) ApplyEquipment();
    }

    public void EquipWeapons()
    {
        isEquipped = true;
        ApplyEquipment();
    }

    public void UnequipWeapons()
    {
        isEquipped = false;
        ApplyEquipment();
    }

    void ApplyEquipment()
    {
        // Modeller el kemiklerinin altındaki tutuculara bağlı. FBX değişse de tutuş kalır.
        if (sword) sword.SetActive(isEquipped);
        if (shield) shield.SetActive(isEquipped);
        if (combatControls) combatControls.SetActive(isEquipped);
        animator.SetBool(EquippedId, isEquipped);
        lastApplied = isEquipped;
    }
}
