using DekuMod.Modules;
using DekuMod.Modules.Survivors;
using DekuMod.SkillStates.BaseStates;
using EntityStates;
using RoR2;
using UnityEngine;

namespace DekuMod.SkillStates.Might
{
    public class SmashRushStart : BaseDekuSkillState
    {
        public HurtBox Target;
        public int swingIndex;

        public override void OnEnter()
        {
            //moved up from the end, so level is known here
            base.OnEnter();

            dekucon = base.GetComponent<DekuController>();
            if (dekucon && base.isAuthority)
            {
                //Target = dekucon.GetTrackingTarget();
                Target = dekucon.GetSmashRushTarget(level);
            }

            if (Target)
            {
                //float distance = Vector3.Distance(base.transform.position, Target.transform.position);
                float distance = dekucon.GetSmashRushDistance(Target, level);
                if (distance >= StaticValues.smashRushDistance)
                {
                    this.outer.SetNextState(new SmashDash
                    {

                    });
                }
                else
                {
                    this.outer.SetNextState(new SmashRushCombo
                    {
                        swingIndex = swingIndex,
                    });

                }
            }
            else if (!Target)
            {
                this.outer.SetNextState(new SmashRushCombo
                {
                    swingIndex = swingIndex,
                });
            }

            //base.OnEnter();
        }

        public override void OnExit()
        {
            base.OnExit();
        }
        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }
    }
}