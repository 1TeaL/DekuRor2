using DekuMod.Modules;
using RoR2;
using System.Collections.Generic;
using UnityEngine;

namespace DekuMod.SkillStates
{
    //server only. Drags every enemy in range together, holds them, then bursts.
    //used by the amped uppercut (tornado) and the amped blackwhip smash (slam)
    public class SuperPullComponent : MonoBehaviour
    {
        public CharacterBody dekuBody;
        public bool isTornado;
        public Vector3 holdPoint;
        public Vector3 slamPoint;
        public float damage;
        public bool crit;

        private class Grabbed
        {
            public CharacterBody body;
            public Vector3 startPosition;
            public float angle;
        }

        private readonly List<Grabbed> grabbed = new List<Grabbed>();
        private float age;
        private float effectTimer;
        private float pullTime;
        private float slamStart;
        private float burstTime;

        private void Start()
        {
            pullTime = isTornado ? StaticValues.detroit2TornadoPullTime : StaticValues.stlouis2PullTime;
            slamStart = pullTime + (isTornado ? StaticValues.detroit2TornadoHoldTime : StaticValues.stlouis2PullHoldTime);
            burstTime = slamStart + (isTornado ? 0f : StaticValues.stlouis2PullSlamTime);

            if (!dekuBody)
            {
                Destroy(gameObject);
                return;
            }

            BullseyeSearch search = new BullseyeSearch();
            search.teamMaskFilter = TeamMask.GetEnemyTeams(dekuBody.teamComponent.teamIndex);
            search.filterByLoS = false;
            search.searchOrigin = dekuBody.corePosition;
            search.searchDirection = Vector3.up;
            search.sortMode = BullseyeSearch.SortMode.Distance;
            search.maxDistanceFilter = StaticValues.superPullRange;
            search.maxAngleFilter = 360f;
            search.RefreshCandidates();
            search.FilterOutGameObject(dekuBody.gameObject);

            HashSet<CharacterBody> seen = new HashSet<CharacterBody>();
            foreach (HurtBox hurtBox in search.GetResults())
            {
                CharacterBody body = hurtBox.healthComponent ? hurtBox.healthComponent.body : null;
                if (!body || !seen.Add(body)) continue;

                grabbed.Add(new Grabbed
                {
                    body = body,
                    startPosition = body.transform.position,
                    angle = grabbed.Count * 137.5f, //spreads them evenly around the circle
                });

                SetStateOnHurt setState = body.GetComponent<SetStateOnHurt>();
                if (setState) setState.SetStun(burstTime + StaticValues.superPullExtraStun);

                if (!isTornado)
                {
                    EffectManager.SpawnEffect(DekuAssets.blackwhipTrail, new EffectData
                    {
                        origin = body.corePosition,
                        scale = 1f,
                        rotation = Util.QuaternionSafeLookRotation(body.corePosition - dekuBody.corePosition),
                    }, true);
                }
            }
        }

        private void FixedUpdate()
        {
            age += Time.fixedDeltaTime;

            if (!dekuBody)
            {
                Destroy(gameObject);
                return;
            }

            if (age >= burstTime)
            {
                Burst();
                Destroy(gameObject);
                return;
            }

            foreach (Grabbed target in grabbed)
            {
                if (target.body && target.body.healthComponent && target.body.healthComponent.alive)
                {
                    MoveBody(target.body, GetPosition(target));
                }
            }

            if (isTornado)
            {
                effectTimer -= Time.fixedDeltaTime;
                if (effectTimer <= 0f)
                {
                    effectTimer = StaticValues.detroit2TornadoEffectInterval;
                    TornadoEffect();
                }
            }
        }

        private Vector3 GetPosition(Grabbed target)
        {
            float angle = target.angle;
            float radius = StaticValues.superPullRadius;
            if (isTornado)
            {
                //spin around the centre and tighten towards the burst
                angle += age * StaticValues.detroit2TornadoSpinSpeed;
                radius = Mathf.Lerp(StaticValues.detroit2TornadoRadius, StaticValues.superPullRadius, Mathf.InverseLerp(pullTime, burstTime, age));
            }
            Vector3 offset = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * radius;

            if (age < pullTime)
            {
                return Vector3.Lerp(target.startPosition, holdPoint + offset, Mathf.SmoothStep(0f, 1f, age / pullTime));
            }
            if (age < slamStart)
            {
                return holdPoint + offset;
            }
            return Vector3.Lerp(holdPoint + offset, slamPoint + offset, (age - slamStart) / (burstTime - slamStart));
        }

        private static void MoveBody(CharacterBody body, Vector3 position)
        {
            if (body.characterMotor)
            {
                body.characterMotor.velocity = Vector3.zero;
                body.characterMotor.Motor.SetPositionAndRotation(position, Quaternion.identity, true);
            }
            else if (body.rigidbody && !body.rigidbody.isKinematic)
            {
                body.rigidbody.velocity = Vector3.zero;
                body.rigidbody.MovePosition(position);
            }
        }

        private void TornadoEffect()
        {
            EffectManager.SpawnEffect(DekuAssets.windringEffect, new EffectData
            {
                origin = holdPoint,
                scale = 1f,
                rotation = Quaternion.LookRotation(Vector3.up),
            }, true);

            //lightning from the changed weather
            Vector2 circle = Random.insideUnitCircle * StaticValues.detroit2TornadoLightningRadius;
            EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, new EffectData
            {
                origin = holdPoint + new Vector3(circle.x, Random.Range(-StaticValues.detroit2TornadoLightningHeight, StaticValues.detroit2TornadoLightningHeight), circle.y),
                scale = StaticValues.detroit2TornadoLightningScale,
                rotation = Quaternion.identity,
            }, true);
        }

        private void Burst()
        {
            BlastAttack blastAttack = new BlastAttack
            {
                attacker = dekuBody.gameObject,
                inflictor = dekuBody.gameObject,
                teamIndex = dekuBody.teamComponent.teamIndex,
                baseDamage = damage,
                crit = crit,
                procCoefficient = 1f,
                falloffModel = BlastAttack.FalloffModel.None,
                attackerFiltering = AttackerFiltering.NeverHitSelf,
            };

            if (isTornado)
            {
                blastAttack.radius = StaticValues.superPullRange;
                blastAttack.position = holdPoint;
                blastAttack.damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary);
                blastAttack.Fire();
                BurstEffects(holdPoint, StaticValues.detroit2TornadoBurstScale);
                return;
            }

            blastAttack.radius = StaticValues.stlouis2PullBlastRadius;
            blastAttack.damageType = new DamageTypeCombo(DamageType.Freeze2s, DamageTypeExtended.Generic, DamageSource.Secondary);

            //every enemy's blast hits all the others. Positions are saved first, since a blast can kill them
            List<Vector3> positions = new List<Vector3>();
            foreach (Grabbed target in grabbed)
            {
                if (positions.Count >= StaticValues.stlouis2MaxBlasts) break;
                if (target.body && target.body.healthComponent && target.body.healthComponent.alive)
                {
                    positions.Add(target.body.corePosition);
                }
            }
            //nothing was grabbed, so slam the target area instead
            if (positions.Count == 0)
            {
                positions.Add(slamPoint);
            }
            foreach (Vector3 position in positions)
            {
                blastAttack.position = position;
                blastAttack.Fire();
            }
            BurstEffects(slamPoint, StaticValues.stlouis2PullBlastRadius);
        }

        private static void BurstEffects(Vector3 position, float scale)
        {
            EffectData effectData = new EffectData
            {
                origin = position,
                scale = scale,
                rotation = Quaternion.identity,
            };
            EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
            EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, effectData, true);
            EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
        }
    }
}
