using DekuMod.Modules;
using RoR2;
using System.Collections.Generic;
using UnityEngine;

namespace DekuMod.SkillStates.ShootStyle
{
    //runs on the owning player. Each blast sets off another one on the next enemy,
    //used by the amped St Louis Airforce
    public class ChainBlastComponent : MonoBehaviour
    {
        public BlastAttack blastAttack;
        public TeamIndex teamIndex;
        public Vector3 lastPosition;

        private readonly Dictionary<HealthComponent, int> hitCounts = new Dictionary<HealthComponent, int>();
        private int blastsLeft = StaticValues.stlouisChainBlasts;
        private float timer;

        public void MarkHit(HealthComponent healthComponent)
        {
            int count;
            hitCounts.TryGetValue(healthComponent, out count);
            hitCounts[healthComponent] = count + 1;
        }

        private void FixedUpdate()
        {
            timer += Time.fixedDeltaTime;
            if (timer < StaticValues.stlouisChainInterval) return;
            timer = 0f;

            HurtBox target = blastsLeft > 0 && blastAttack.attacker ? FindNextTarget() : null;
            if (!target)
            {
                Destroy(gameObject);
                return;
            }

            blastsLeft--;
            MarkHit(target.healthComponent);
            Vector3 position = target.healthComponent.body.corePosition;
            Quaternion rotation = Util.QuaternionSafeLookRotation(position - lastPosition);

            EffectManager.SpawnEffect(DekuAssets.airforceEffect, new EffectData
            {
                origin = lastPosition,
                scale = 1f,
                rotation = rotation,
            }, true);
            EffectData effectData = new EffectData
            {
                origin = position,
                scale = blastAttack.radius,
                rotation = rotation,
            };
            EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
            EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);

            lastPosition = position;
            blastAttack.position = position;
            blastAttack.Fire();
        }

        //the enemy hit the least so far, then the closest. A lone enemy is hit again
        private HurtBox FindNextTarget()
        {
            BullseyeSearch search = new BullseyeSearch();
            search.teamMaskFilter = TeamMask.GetEnemyTeams(teamIndex);
            search.filterByLoS = false;
            search.searchOrigin = lastPosition;
            search.searchDirection = Vector3.up;
            search.sortMode = BullseyeSearch.SortMode.Distance;
            search.maxDistanceFilter = StaticValues.stlouisChainRange;
            search.maxAngleFilter = 360f;
            search.RefreshCandidates();

            HurtBox best = null;
            int bestCount = int.MaxValue;
            foreach (HurtBox hurtBox in search.GetResults())
            {
                if (!hurtBox.healthComponent || !hurtBox.healthComponent.alive || !hurtBox.healthComponent.body) continue;
                int count;
                hitCounts.TryGetValue(hurtBox.healthComponent, out count);
                if (count < bestCount)
                {
                    best = hurtBox;
                    bestCount = count;
                }
            }
            return best;
        }
    }
}
