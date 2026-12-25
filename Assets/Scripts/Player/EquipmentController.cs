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
    Transform shieldArm;
    Transform swordForearm;
    int combatLayer;
    float wallBlend;

    void Awake()
    {
        animator = GetComponent<Animator>();
        shieldArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        swordForearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        combatLayer = animator.GetLayerIndex("Combat");
        UnequipWeapons();
    }

    void Update()
    {
        // Play Mode sırasında Inspector üzerinden de denenebilir.
        if (isEquipped != lastApplied) ApplyEquipment();
    }

    void LateUpdate()
    {
        if (!isEquipped || !shieldArm || !swordForearm || !animator.isActiveAndEnabled) return;

        // Duvara yaklaşırken kılıcı dik tut, kalkanı yana al. Fizik ve tutuş noktaları değişmez.
        Vector3 chest = transform.position + Vector3.up * 1.16f;
        float target = 0f;
        if (Physics.SphereCast(chest, 0.17f, transform.forward, out RaycastHit hit,
                1.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && Vector3.Dot(hit.normal, transform.forward) < -0.6f)
        {
            target = Mathf.InverseLerp(1.05f, 0.32f, hit.distance);
        }

        wallBlend = Mathf.MoveTowards(wallBlend, target, 10f * Time.deltaTime);
        // Saldırı ve savunma sırasında üst gövdeyi Combat katmanına bırak.
        float weight = wallBlend * (1f - animator.GetLayerWeight(combatLayer));
        if (weight <= 0f) return;

        shieldArm.rotation = Quaternion.AngleAxis(-76f * weight, transform.up) * shieldArm.rotation;
        swordForearm.rotation = Quaternion.AngleAxis(-55f * weight, transform.right) * swordForearm.rotation;
    }

    public void EquipWeapons()
    {
        isEquipped = true;
        ApplyEquipment();
    }

    public void UnequipWeapons()
    {
        isEquipped = false;
        wallBlend = 0f;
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
