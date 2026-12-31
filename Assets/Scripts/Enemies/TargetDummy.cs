using UnityEngine;

namespace Adventurer2D
{
    public class TargetDummy : EnemyBase
    {
        protected override void Awake()
        {
            base.Awake();
            canBeKnockedBack = false;
            Rb.bodyType = RigidbodyType2D.Kinematic;
        }

        protected override void Die()
        {
            TutorialManager.Instance?.NotifyAction(TutorialManager.TutorialStep.ShootDummy);
            base.Die();
        }
    }
}
