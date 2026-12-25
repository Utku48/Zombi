using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class EquipmentPickup : MonoBehaviour
{
    public ParticleSystem pickupBurst;
    bool collected;

    void OnTriggerEnter(Collider other)
    {
        // Yalnızca ekipman sahibi olabilen oyuncu bu tetikleyiciyi kullanır.
        if (collected || !other.attachedRigidbody) return;
        if (!other.attachedRigidbody.TryGetComponent(out EquipmentController equipment)) return;
        if (equipment.isEquipped) return;

        collected = true;
        equipment.EquipWeapons();
        if (pickupBurst)
        {
            // Ana nesne kapanınca parıltı yarıda kesilmesin.
            pickupBurst.transform.SetParent(null, true);
            pickupBurst.gameObject.SetActive(true);
            pickupBurst.Play();
        }
        gameObject.SetActive(false);
    }
}
