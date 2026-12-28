using EntityStates;
using DekuMod.Modules.Survivors;
using DekuMod.SkillStates.BaseStates;
using RoR2;
using System;
using System.Collections.Generic;
using UnityEngine;
using DekuMod.Modules;

namespace DekuMod.SkillStates.Might
{
    public class SmashDashExit : BaseMeleeAttack
    {
        public HurtBox Target;
        public int punchesDone = 1;
        public override void OnEnter()
        {
            characterBody.SetAimTimer(1f);

            this.hitboxName = "SmashRushHitbox";

            this.damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary);
            this.damageCoefficient = Modules.StaticValues.smashRushDamageCoefficient;
            this.procCoefficient = 1f;
            this.pushForce = 500f;
            this.bonusForce = Vector3.zero;
            this.damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary);            
            this.baseDuration = 0.5f;
            this.attackStartTime = 0.35f;
            this.attackEndTime = 0.6f;
            this.baseEarlyExitTime = 0.8f;
            this.hitStopDuration = 0.2f;
            this.attackRecoil = 0.5f;
            this.hitHopVelocity = 10f;

            this.swingSoundString = "shootstyledashcombosfx";
            this.hitSoundString = "";
            this.muzzleString = "mightSwingR";
            this.swingEffectPrefab = Modules.DekuAssets.dekuPunchEffect;
            this.hitEffectPrefab = Modules.DekuAssets.dekuHitImpactEffect;

            this.impactSound = Modules.DekuAssets.kickHitSoundEvent.index;
            
            //level isn't known yet here, so this always used the level 1 multiplier. Moved to Level1, 2 and 3 below
            //switch (level)
            //{
            //    case 0:
            //        damageCoefficient *= StaticValues.smashRushDashMultiplier;
            //        break;
            //    case 1:
            //        damageCoefficient *= StaticValues.smashRushDash2Multiplier;
            //        break;
            //    case 2:
            //        damageCoefficient *= StaticValues.smashRushDash3Multiplier;
            //        break;
            //}
            dekucon = base.GetComponent<DekuController>();
            //if (dekucon && base.isAuthority)
            //{
            //    Target = dekucon.GetTrackingTarget();
            //}

            base.OnEnter();

            if (dekucon && base.isAuthority)
            {
                Target = dekucon.GetSmashRushTarget(level);
            }
        }

        public override void Level1()
        {
            damageCoefficient *= StaticValues.smashRushDashMultiplier;
        }
        public override void Level2()
        {
            damageCoefficient *= StaticValues.smashRushDash2Multiplier;
        }
        public override void Level3()
        {
            damageCoefficient *= StaticValues.smashRushDash3Multiplier;

            //keep the punch speed built up before the teleport, same as SmashRushCombo
            punchesDone = Mathf.Min(punchesDone, 20);
            this.baseDuration = Mathf.Max(0.5f / (1 + ((float)punchesDone / 10)), 0.05f);
            this.hitHopVelocity = Mathf.Min(this.hitHopVelocity, 0.5f * Mathf.Abs(Physics.gravity.y) * baseDuration * baseEarlyExitTime / attackSpeedStat);
        }


        protected override void PlayAttackAnimation()
        {

            base.GetModelAnimator().SetBool("smashRushDashEnd", true);
            base.PlayAnimation("FullBody, Override", "SmashRushDashEnd", "Slash.playbackRate", 0.01f);
            switch (level)
            {
                case 0:
                    break;
                case 1:
                    break;
                case 2:
                    break;
            }
        }

        protected override void PlaySwingEffect()
        {
            base.PlaySwingEffect();
        }

        protected override void OnHitEnemyAuthority()
        {
            base.OnHitEnemyAuthority();
        }

        protected override void SetNextState()
        {
            int index = this.swingIndex;
            if (index == 0) index = 1;
            else index = 0;

            this.outer.SetNextState(new SmashRushCombo
            {
                swingIndex = index,
                punchesDone = punchesDone + 1,
            });
            //if (dekucon && base.isAuthority)
            //{
            //    Target = dekucon.GetTrackingTarget();
            //}

            //if (Target)
            //{
            //    float num2 = Vector3.Distance(base.transform.position, Target.transform.position);
            //    if (num2 >= StaticValues.smashRushDistance)
            //    {
            //        this.outer.SetNextState(new SmashDash
            //        {

            //        });
            //    }
            //    else
            //    {
            //        this.outer.SetNextState(new SmashRushCombo
            //        {
            //            swingIndex = index
            //        });

            //    }
            //}
            //else if (!Target)
            //{
            //    this.outer.SetNextState(new SmashRushCombo
            //    {
            //        swingIndex = index
            //    });
            //}
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            if (characterDirection)
            {
                //characterDirection.forward = base.GetAimRay().direction;
                Vector3 direction = base.GetAimRay().direction;
                if (level == 2 && Target)
                {
                    Vector3 toTarget = Target.transform.position - characterBody.corePosition;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.01f)
                    {
                        direction = toTarget.normalized;
                    }
                }
                characterDirection.forward = direction;
            }

            //BaseMeleeAttack already does this. Here it could cancel the next punch when attacking fast
            //if (this.stopwatch >= this.duration && base.isAuthority)
            //{
            //    this.outer.SetNextStateToMain();
            //    return;
            //}
        }
        public override void OnExit()
        {
            base.OnExit();
        }
        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }
}