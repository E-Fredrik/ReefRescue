using ReefRescue.Core;
using ReefRescue.Player;
using UnityEngine;

namespace ReefRescue.Creatures
{
    public class PlayerTarget
    {
        readonly CharacterController capsule;
        readonly Collider body;

        public PlayerTarget(PlayerHealth health)
        {
            Health = health;
            if (health == null)
            {
                return;
            }
            capsule = health.GetComponent<CharacterController>();
            body = capsule == null ? health.GetComponent<Collider>() : null;
            Armor = health.GetComponent<Armor>();
        }

        public PlayerHealth Health { get; }

        public Armor Armor { get; }

        public bool IsAvailable => Health != null && !Health.IsDown && !CutsceneState.IsActive;

        public Vector3 ClosestPoint(Vector3 point)
        {
            if (capsule != null && capsule.enabled)
            {
                return StingCooldown.ClosestPointOn(capsule, point);
            }
            if (body != null && body.enabled)
            {
                return body.ClosestPoint(point);
            }
            return Health.transform.position;
        }

        public bool Within(Vector3 centre, float radius)
        {
            return StingCooldown.InReach(centre, radius, ClosestPoint(centre));
        }

        public bool Hurt(float damage)
        {
            if (!IsAvailable || damage <= 0f)
            {
                return false;
            }
            if (Armor != null && Armor.TryBlock(damage))
            {
                return false;
            }
            Health.TakeDamage(damage);
            return true;
        }
    }
}
