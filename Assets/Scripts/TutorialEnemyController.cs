using UnityEngine;

public class TutorialEnemyController : EnemyController
{
    protected override void Start()
    {
        // No XP for tutorial dummy
        xpDropCount = 0;
        
        // Hide health bar for cleaner look
        showHealthBar = false;

        // FORCE AGGRO: Set ranges to infinity so it always detects/chases player
        wakeRange = 9999f;
        chaseRange = 9999f;
        useCadencePacing = false;

        base.Start();
    }

    public override void DealDamage()
    {
        // 1. Actually deal damage (so shield logic triggers)
        base.DealDamage();

        // 2. Despawn immediately after hitting
        // We assume if DealDamage is called, the attack frame connected
        Debug.Log("[TutorialEnemy] Hit player! Despawning.");
        Destroy(gameObject);
    }

    public override void TakeDamage(int dmg)
    {
        // Optional: Make it unkillable by player attacks? 
        // For now, let it die normally if player chooses to attack it instead of blocking
        base.TakeDamage(dmg);
    }


}
