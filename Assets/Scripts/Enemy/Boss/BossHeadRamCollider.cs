using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossHeadRamCollider : MonoBehaviour
{
    public Collider headRamCollider;
    public BossController boss;

    private void Awake()
    {
        headRamCollider = GetComponent<Collider>();
        boss = GetComponent<BossController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            FirstPersonController player = other.GetComponent<FirstPersonController>();

            if(player != null)
            {
                player.TakeDamage(100);
            }
        }
    }
}
