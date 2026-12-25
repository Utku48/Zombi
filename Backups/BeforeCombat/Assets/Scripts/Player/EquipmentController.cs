using UnityEngine;

[RequireComponent(typeof(Animator))]
public class EquipmentController : MonoBehaviour
{
    [Tooltip("Play Mode sırasında silahlı duruşu denemek için değiştirin.")]
    public bool isEquipped;
    public Transform swordHolder;
    public Transform shieldHolder;
    public GameObject sword;
    public GameObject shield;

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
        // Inspector üzerinden yapılan değişikliği de uygula.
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
        // Modeller henüz eklenmemiş olsa da duruş değişebilir.
        if (sword) sword.SetActive(isEquipped);
        if (shield) shield.SetActive(isEquipped);
        animator.SetBool(EquippedId, isEquipped);
        lastApplied = isEquipped;
    }
}
