using UnityEngine;

/// <summary>
/// Trung gian Animation Event.
///
/// Boss thật và Clone có thể dùng chung Animation Clip.
/// </summary>
public class UndeadAnimationEvents : MonoBehaviour
{
    private UndeadBossController boss;

    private UndeadBossClone clone;


    private void Awake()
    {
        boss =
            GetComponent<UndeadBossController>();


        clone =
            GetComponent<UndeadBossClone>();
    }


    // =========================================================
    // ATTACK
    // =========================================================

    public void AE_AttackHit()
    {
        if (boss != null)
        {
            boss.HandleAttackHit();


            return;
        }


        if (clone != null)
        {
            clone.HandleAttackHit();
        }
    }


    // =========================================================
    // TELEPORT
    // =========================================================

    public void AE_TeleportNow()
    {
        if (boss != null)
        {
            boss.HandleTeleportNow();


            return;
        }


        if (clone != null)
        {
            clone.HandleTeleportNow();
        }
    }


    // =========================================================
    // SUMMON
    // =========================================================

    public void AE_SummonCast()
    {
        if (boss != null)
        {
            boss.HandleSummonCast();


            return;
        }


        if (clone != null)
        {
            clone.HandleSummonCast();
        }
    }


    // =========================================================
    // ACTION END
    // =========================================================

    public void AE_ActionEnd()
    {
        if (boss != null)
        {
            boss.HandleActionEnd();


            return;
        }


        if (clone != null)
        {
            clone.HandleActionEnd();
        }
    }
}