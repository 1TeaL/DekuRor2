using System;
using EntityStates;
using DekuMod.Modules;
using DekuMod.Modules.Survivors;
using UnityEngine;
using RoR2;

namespace DekuMod.SkillStates.BaseStates
{

	public class BaseDekuSkillState : BaseSkillState
	{
		public int level;
        public DekuController dekucon;
        public EnergySystem energySystem;
        public Animator animator;
        public Transform modelTransform;
        public CharacterModel characterModel;
        public HurtBoxGroup hurtboxGroup;

        public float walkCancelTime;

        public override void OnEnter()
		{
			base.OnEnter();
            animator = base.GetModelAnimator();
            dekucon = base.GetComponent<DekuController>();
            energySystem = base.GetComponent<EnergySystem>();
            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();
                this.hurtboxGroup = this.modelTransform.GetComponent<HurtBoxGroup>();
            }
            if (characterBody.level >= 20)
            {
                level = 2;
            }
            else if (characterBody.level >= 10)
            {
                level = 1;
            }
            else
            {
                level = 0;
            }

            //for easy copy paste
            switch (level)
            {
                case 0:
                    Level1();
                    break;
                case 1:
                    Level2();
                    break;
                case 2:
                    Level3();
                    break;
            }

            walkCancelTime = 2f;
        }

        //lands level with the enemy, on the side Deku came from
        public void TeleportNextTo(CharacterBody targetBody)
        {
            float footOffset = characterBody.corePosition.y - characterBody.footPosition.y;

            Vector3 side = characterBody.corePosition - targetBody.corePosition;
            side.y = 0f;
            //directly above or below, so use the way Deku is facing
            side = side.sqrMagnitude > 0.01f ? side.normalized : -base.characterDirection.forward;

            Vector3 destination = targetBody.corePosition + side * (targetBody.radius + StaticValues.smashRush3TeleportGap);
            if (targetBody.characterMotor && targetBody.characterMotor.isGrounded)
            {
                destination.y = targetBody.footPosition.y + footOffset;
            }

            //stop at walls and slopes in between
            RaycastHit hit;
            if (Physics.Linecast(targetBody.corePosition, destination, out hit, LayerIndex.world.mask))
            {
                destination = hit.point + hit.normal * footOffset;
            }

            base.characterMotor.velocity = Vector3.zero;
            base.characterMotor.Motor.SetPositionAndRotation(destination, Quaternion.identity, true);
            base.characterDirection.forward = -side;
        }

        public virtual void Level1()
        {

        }
        public virtual void Level2()
        {

        }
        public virtual void Level3()
        {

        }

        //public override void Update()
        //{
        //    base.Update();

        //    if (base.age > walkCancelTime &&
        //        (base.inputBank.moveVector != Vector3.zero || base.inputBank.jump.down))
        //    {
        //        base.PlayCrossfade("Fullbody, Override", "BufferEmpty", 0.1f);
        //        this.outer.SetNextStateToMain();
        //        return;
        //    }
        //}

        public override void FixedUpdate()
        {
            base.FixedUpdate();

        }

    }
}
