using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Damage của Undead Boss.
/// </summary>
public class UndeadBossCombat : MonoBehaviour
{
    [Header("===== ATTACK POINT =====")]

    [SerializeField]
    private Transform attackPoint;

    [SerializeField]
    private float attackRadius = 1.25f;


    [Header("===== BASE DAMAGE =====")]

    [SerializeField]
    private int normalAttackDamage = 15;

    [SerializeField]
    private int teleportSlashDamage = 20;


    [Header("===== TELEPORT DAMAGE NERF =====")]

    [Tooltip(
        "0.6 = Teleport Slash chỉ còn 60% damage."
    )]
    [SerializeField, Range(0f, 1f)]
    private float teleportDamageScale = 0.6f;


    private float damageMultiplier = 1f;


    public void SetDamageMultiplier(
        float multiplier)
    {
        damageMultiplier =
            Mathf.Max(
                0f,
                multiplier
            );
    }


    public void NormalAttackDamage()
    {
        int damage =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    normalAttackDamage *
                    damageMultiplier
                )
            );


        DealDamage(
            damage
        );
    }


    public void TeleportSlashDamage()
    {
        int damage =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    teleportSlashDamage *
                    damageMultiplier *
                    teleportDamageScale
                )
            );


        DealDamage(
            damage
        );
    }


    private void DealDamage(
        int damage)
    {
        if (attackPoint == null)
        {
            Debug.LogWarning(
                "UndeadBossCombat chưa gán AttackPoint."
            );


            return;
        }


        Collider2D[] hits =
            Physics2D.OverlapCircleAll(
                attackPoint.position,
                attackRadius
            );


        HashSet<PlayerHealth> players =
            new HashSet<PlayerHealth>();


        foreach (Collider2D hit in hits)
        {
            if (hit == null)
            {
                continue;
            }


            PlayerHealth playerHealth =
                hit.GetComponentInParent<
                    PlayerHealth
                >();


            if (playerHealth == null ||
                playerHealth.IsDead)
            {
                continue;
            }


            if (!players.Add(
                    playerHealth))
            {
                continue;
            }


            playerHealth.TakeDamage(
                damage,
                transform.position
            );
        }
    }


    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
        {
            return;
        }


        Gizmos.color =
            Color.red;


        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRadius
        );
    }
}