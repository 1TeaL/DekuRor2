using DekuMod.Modules.Survivors;
using EntityStates;
using RoR2.Skills;
using RoR2;
using UnityEngine.Networking;
using UnityEngine;
using DekuMod.Modules.Networking;
using R2API.Networking;
using R2API.Networking.Interfaces;
using System.Collections.Generic;
using System.Linq;
using EntityStates.Merc;
using DekuMod.Modules;
using AK.Wwise;
using System;
using static UnityEngine.ParticleSystem.PlaybackState;
using EntityStates.Huntress;
using EntityStates.Loader;
using static RoR2.BulletAttack;
using EntityStates.VagrantMonster;
using Random = UnityEngine.Random;
using System.Net;
using static RoR2.CameraTargetParams;

namespace DekuMod.SkillStates.Might
{

	public class MightSuper : BaseSpecial
	{
		private bool hasFired;

		private BlastAttack blastAttack;
        private float blastRadius;
        private float blastDamage;
        private Vector3 blastPosition;
        private float blastForce;
        private DamageType blastType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary);

        private GameObject areaIndicator;

        private bool animChange;
		private GameObject muzzlePrefab = RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/effects/muzzleflashes/MuzzleflashMageLightningLarge");
        public GameObject blastEffectPrefab = RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/effects/SonicBoomEffect");
        
        private float duration;
        private float attackStartTime;

        private int super2NumberOfHits;
        //private float super2Interval;
        //private float super2Stopwatch;
        private int super2ShotsFired;

        private Vector3 shockwaveStart;
        private Vector3 shockwaveDirection;
        private int shockwaveEffects;
        private float shockwaveStartTime;

        private HurtBox quintupleTarget;
        private int quintupleHitsDone;
        private float quintupleNextHitTime;

        private float attackStopwatch;
        private float maxCharge;
        private int baseMaxCharge = StaticValues.detroit3BaseCharge;
        private float maxDistance;
        private float chargePercent;
        private float baseDistance = StaticValues.detroit3Distance;
        private RaycastHit raycastHit;
        private float hitDis;
        private float damageMult;
        private float radius;
        private float baseRadius = StaticValues.detroit3Radius;
        private Vector3 maxMoveVec;
        private Vector3 startPos;
        private Vector3 randRelPos;
        private int randFreq;
        private bool reducerFlipFlop;
        private GameObject effectPrefab = RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/effects/LightningStakeNova");
        private enum super3State { CHARGING, RELEASE, END};        
        private super3State detroit3state;
        private float detroit3DashTime;

        private Transform modelTransform;
        private Animator animator;
        private CharacterModel characterModel;
        private HurtBoxGroup hurtboxGroup;

        private CharacterCameraParamsData super1CameraParams = new CharacterCameraParamsData()
        {
            maxPitch = 70,
            minPitch = -70,
            pivotVerticalOffset = 1f,
            idealLocalCameraPos = new Vector3(0, 0.0f, -40f),
            wallCushion = 0.1f,
        };
        private CharacterCameraParamsData super2CameraParams = new CharacterCameraParamsData()
        {
            maxPitch = 70,
            minPitch = -70,
            pivotVerticalOffset = 1f,
            idealLocalCameraPos = new Vector3(0, 20f, -100f),
            wallCushion = 0.1f,
        };
        private CharacterCameraParamsData super3CameraParams = new CharacterCameraParamsData()
        {
            maxPitch = 70,
            minPitch = -70,
            pivotVerticalOffset = 1f,
            idealLocalCameraPos = new Vector3(0, 0.0f, -70f),
            wallCushion = 0.1f,
        };

        private CameraParamsOverrideHandle camOverrideHandle;


        public override void OnEnter()
		{
			base.OnEnter(); 
            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();
                this.hurtboxGroup = this.modelTransform.GetComponent<HurtBoxGroup>();
            }

            Ray aimRay = base.GetAimRay();
			characterBody.SetAimTimer(2f);

			//blast attack
			blastAttack = new BlastAttack();
			blastAttack.procCoefficient = 1f;
			blastAttack.attacker = base.gameObject;
			blastAttack.crit = Util.CheckRoll(base.characterBody.crit, base.characterBody.master);
			blastAttack.falloffModel = BlastAttack.FalloffModel.None;
            blastAttack.baseForce = blastForce;
			blastAttack.teamIndex = TeamComponent.GetObjectTeam(blastAttack.attacker);
			blastAttack.damageType = blastType;
			blastAttack.attackerFiltering = AttackerFiltering.NeverHitSelf;
            blastAttack.radius = blastRadius;
            blastAttack.baseDamage = blastDamage;
            blastAttack.position = blastPosition;


        }

		protected override void NeutralSuper()
		{
			base.NeutralSuper();
            characterBody.SetAimTimer(1f);
            blastRadius = StaticValues.detroitRadius * attackSpeedStat;
            if(blastRadius < StaticValues.detroitRadius)
            {
                blastRadius = StaticValues.detroitRadius;
            }
            if (amped)
            {
                blastRadius *= StaticValues.detroitAmpRadiusMultiplier;
            }
            blastDamage = StaticValues.detroitDamageCoefficient * damageStat * attackSpeedStat;
            if (amped)
            {
                characterDirection.forward = base.GetAimRay().direction;
            }
			//set in front of deku exactly
			blastPosition = characterBody.corePosition + (characterDirection.forward * (StaticValues.detroitRadius * 0.5f));
            blastForce = StaticValues.detroitForce;
            duration = 0.83f;
            attackStartTime = duration * 0.3f;
            if (amped)
            {
                quintupleNextHitTime = attackStartTime;
                duration = attackStartTime + (StaticValues.detroitQuintupleHits - 2) * StaticValues.detroitQuintupleInterval + StaticValues.detroitQuintupleFinalDelay + StaticValues.detroitQuintupleEndTime;
            }
            this.areaIndicator = UnityEngine.Object.Instantiate<GameObject>(ArrowRain.areaIndicatorPrefab);
            this.areaIndicator.SetActive(true);
            //play animation of quick punch
            base.PlayAnimation("FullBody, Override", "DetroitSmash1");
            if (isAuthority && Config.allowVoice.Value)
            {
                AkSoundEngine.PostEvent("detroitexitvoice", gameObject);
            }
            if (dekucon.RARM.isStopped)
            {
                dekucon.RARM.Play();
            }

            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();

                TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(this.modelTransform.gameObject);
                temporaryOverlay.duration = duration;
                temporaryOverlay.animateShaderAlpha = true;
                temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                temporaryOverlay.destroyComponentOnEnd = true;
                temporaryOverlay.originalMaterial = DekuAssets.fullCowlingMaterial;
                temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                temporaryOverlay.AddToCharacterModel(this.modelTransform.GetComponent<CharacterModel>());


            }

            CameraParamsOverrideRequest request = new CameraParamsOverrideRequest
            {
                cameraParamsData = super1CameraParams,
                priority = 0,
            };

            camOverrideHandle = base.cameraTargetParams.AddParamsOverride(request, attackStartTime);

        }
        protected override void BackwardSuper()
        {
			base.BackwardSuper();
            characterBody.SetAimTimer(1f);
            super2NumberOfHits = Mathf.RoundToInt(StaticValues.detroit2BaseHits * attackSpeedStat);
            if(super2NumberOfHits < StaticValues.detroit2BaseHits)
            {
                super2NumberOfHits = StaticValues.detroit2BaseHits;
            }
			//characterBody.ApplyBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex, 1, 1);

            //bullet attack going up 
            duration = 0.7f;
            attackStartTime = duration * 0.5f;
            dekucon.RARM.Play();

            //switch (level)
            //{
                //case 0:
                    //super2Interval = (duration - attackStartTime) / super2NumberOfHits;
                    //break;
                //case 1:
                    //super2Interval = (duration - attackStartTime) / (super2NumberOfHits * StaticValues.detroit2Level2Multiplier);
                    //break;
                //case 2:
                    //super2Interval = (duration - attackStartTime) / (super2NumberOfHits * StaticValues.detroit2Level3Multiplier);
                    //break;
            //}
            switch (level)
            {
                case 1:
                    super2NumberOfHits = Mathf.RoundToInt(super2NumberOfHits * StaticValues.detroit2Level2Multiplier);
                    break;
                case 2:
                    super2NumberOfHits = Mathf.RoundToInt(super2NumberOfHits * StaticValues.detroit2Level3Multiplier);
                    break;
            }
            //if (amped)
            //{
            //    super2NumberOfHits *= StaticValues.detroitAmpHitMultiplier;
            //}
            //play animation of uppercut
            base.PlayAnimation("FullBody, Override", "DetroitSmash2");
            if (isAuthority && Config.allowVoice.Value)
            {
                AkSoundEngine.PostEvent("detroitexitvoice", gameObject);
            }

            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();

                TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(this.modelTransform.gameObject);
                temporaryOverlay.duration = duration;
                temporaryOverlay.animateShaderAlpha = true;
                temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                temporaryOverlay.destroyComponentOnEnd = true;
                temporaryOverlay.originalMaterial = DekuAssets.mercDashMaterial;
                temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                temporaryOverlay.AddToCharacterModel(this.modelTransform.GetComponent<CharacterModel>());


            }

            CameraParamsOverrideRequest request = new CameraParamsOverrideRequest
            {
                cameraParamsData = super2CameraParams,
                priority = 0,
            };

            camOverrideHandle = base.cameraTargetParams.AddParamsOverride(request, attackStartTime);
        }
        protected override void ForwardSuper()
        {
            base.ForwardSuper();
            characterBody.SetAimTimer(1f);

            float[] source = new float[]
            {
                this.attackSpeedStat,
                4f
            };
            this.maxCharge = (float)this.baseMaxCharge / source.Min();
            this.areaIndicator = UnityEngine.Object.Instantiate<GameObject>(ArrowRain.areaIndicatorPrefab);
            this.areaIndicator.SetActive(true);
            attackStartTime = 0.3f;
            startPos = base.transform.position;
            Util.PlaySound(ChargeTrackingBomb.chargingSoundString, base.gameObject);

            //play animation of charging up
            base.PlayAnimation("FullBody, Override", "DetroitSmash3");
            base.animator.SetBool("detroitSmash3Dashing", false);
            base.characterMotor.velocity = Vector3.zero;
            base.characterMotor.useGravity = false;
            detroit3state = super3State.CHARGING;
            //World Smash starts fully charged
            chargePercent = amped ? 1f : 0f;
            IndicatorUpdator();

        }
        public override void FixedUpdate()
		{
			base.FixedUpdate();

			switch(state)
			{
				case superState.SUPER1:
                    if (amped)
                    {
                        QuintupleUpdate();
                        break;
                    }
					if(base.fixedAge > attackStartTime && !hasFired)
					{
						hasFired = true;
                        float radiusRatio = radius / StaticValues.detroitRadius;
                        if(radiusRatio < 1)
                        {
                            radiusRatio = 1f;
                        }
                        EffectData effectData = new EffectData
                        {
                            scale = radius,
                            origin = characterBody.corePosition,
                            rotation = Quaternion.LookRotation(characterDirection.forward),
                        };
                        EffectData effectData2 = new EffectData
                        {
                            scale = radiusRatio,
                            origin = characterBody.corePosition,
                            rotation = Quaternion.LookRotation(characterDirection.forward),
                        };
                        EffectManager.SimpleMuzzleFlash(DekuAssets.mageLightningBombEffectPrefab, gameObject, "RHand", false);
                        if (level == 2 && dekucon.RARMGEARSHIFT.isStopped)
                        {
                            dekucon.RARMGEARSHIFT.Play();
                        }
                        //only the owning player fires, otherwise every player in the lobby deals the damage again
                        if (base.isAuthority)
                        {
                            switch (level)
                            {
                                case 0:
                                    blastAttack.Fire();
                                    EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                    EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                    break;
                                case 1:
                                    blastAttack.Fire();
                                    blastAttack.Fire();
                                    EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                    EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                    EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
                                    break;
                                case 2:
                                    blastAttack.Fire();
                                    blastAttack.Fire();
                                    blastAttack.Fire();
                                    blastAttack.Fire();
                                    blastAttack.Fire();
                                    EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                    EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, effectData, true);
                                    EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, effectData, true);
                                    EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                    EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
                                    break;
                            }
                        }


                        this.modelTransform = base.GetModelTransform();
                        if (this.modelTransform)
                        {
                            this.animator = this.modelTransform.GetComponent<Animator>();
                            this.characterModel = this.modelTransform.GetComponent<CharacterModel>();

                            TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(this.modelTransform.gameObject);
                            temporaryOverlay.duration = 0.3f;
                            temporaryOverlay.animateShaderAlpha = true;
                            temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                            temporaryOverlay.destroyComponentOnEnd = true;
                            temporaryOverlay.originalMaterial = RoR2.LegacyResourcesAPI.Load<Material>("Materials/matHuntressFlashBright");
                            temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                            temporaryOverlay.AddToCharacterModel(this.modelTransform.GetComponent<CharacterModel>());
                            TemporaryOverlayInstance temporaryOverlay2 = TemporaryOverlayManager.AddOverlay(this.modelTransform.gameObject);
                            temporaryOverlay2.duration = 0.3f;
                            temporaryOverlay2.animateShaderAlpha = true;
                            temporaryOverlay2.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                            temporaryOverlay2.destroyComponentOnEnd = true;
                            temporaryOverlay2.originalMaterial = RoR2.LegacyResourcesAPI.Load<Material>("Materials/matHuntressFlashExpanded");
                            temporaryOverlay2.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                            temporaryOverlay2.AddToCharacterModel(this.modelTransform.GetComponent<CharacterModel>());

                        }
                        //EffectManager.SpawnEffect(Modules.DekuAssets.impactShaderEffect, new EffectData
                        //{
                        //    origin = characterBody.corePosition,
                        //    scale = 1f,
                        //    rotation = Quaternion.LookRotation(base.GetAimRay().direction)

                        //}, true);


                        AkSoundEngine.PostEvent("impactsfx", this.gameObject);
                    }
                    if (base.fixedAge > duration)
					{
						this.outer.SetNextStateToMain();
						return;
					}
					break;
				case superState.SUPER2:
                    if (base.fixedAge > attackStartTime)
                    {
                        //super2Stopwatch += Time.fixedDeltaTime;
                        //if(super2Stopwatch > super2Interval)
                        //{
                        //    super2Stopwatch = 0f;
                        //fire however many shots are due by now, so none are lost to the game's tick rate
                        int totalShots = Mathf.Min(super2NumberOfHits, StaticValues.detroit2MaxShots);
                        float shotDamageMultiplier = (float)super2NumberOfHits / totalShots;
                        int shotsDue = Mathf.FloorToInt(totalShots * Mathf.Clamp01((base.fixedAge - attackStartTime) / (duration - attackStartTime)));
                        //amped uses the tornado below instead of the shots
                        //while (base.isAuthority && super2ShotsFired < shotsDue)
                        while (base.isAuthority && !amped && super2ShotsFired < shotsDue)
                        {
                            super2ShotsFired++;

                            var bulletAttack = new BulletAttack
                            {
                                bulletCount = 1U,
                                aimVector = Vector3.up,
                                origin = characterBody.corePosition,
                                damage = Modules.StaticValues.detroit2DamageCoefficient * damageStat * shotDamageMultiplier,
                                damageColorIndex = DamageColorIndex.Default,
                                damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary),
                                falloffModel = FalloffModel.DefaultBullet,
                                maxDistance = StaticValues.detroit2Range,
                                force = 0f,
                                hitMask = LayerIndex.CommonMasks.bullet,
                                minSpread = 0f,
                                maxSpread = 0f,
                                isCrit = RollCrit(),
                                owner = gameObject,
                                muzzleName = "RFinger",
                                smartCollision = false,
                                procChainMask = default,
                                procCoefficient = 1f,
                                radius = StaticValues.detroit2Radius,
                                sniper = false,
                                stopperMask = LayerIndex.noCollision.mask,
                                weapon = null,
                                //tracerEffectPrefab = Modules.Projectiles.bulletTracer,
                                spreadPitchScale = 0f,
                                spreadYawScale = 0f,
                                queryTriggerInteraction = QueryTriggerInteraction.UseGlobal,
                                //hitEffectPrefab = EntityStates.Commando.CommandoWeapon.FirePistol2.hitEffectPrefab,
                                hitEffectPrefab = DekuAssets.dekuHitImpactEffect

                            };
                            bulletAttack.Fire();
                        }

                        if(!hasFired)
                        {
                            hasFired = true;
                            if (amped && base.isAuthority)
                            {
                                StartTornado();
                            }

                            //EffectManager.SpawnEffect(Modules.DekuAssets.impactShaderEffect, new EffectData
                            //{
                            //    origin = characterBody.corePosition,
                            //    scale = 1f,
                            //    rotation = Quaternion.LookRotation(base.GetAimRay().direction)

                            //}, true);
                            EffectManager.SpawnEffect(Modules.DekuAssets.detroitUpperEffect, new EffectData
                            {
                                origin = characterBody.corePosition,
                                scale = 1f,
                                rotation = Quaternion.LookRotation(characterDirection.forward)

                            }, true);
                            AkSoundEngine.PostEvent("impactsfx", this.gameObject);

                        }
                    }
                    if (base.fixedAge > duration)
                    {
                        this.outer.SetNextStateToMain();
                        return;
                    }
                    break; 
				case superState.SUPER3:


                    base.characterMotor.velocity = Vector3.zero;
                    characterDirection.forward = base.GetAimRay().direction;

                    switch (detroit3state)
                    {
                        case super3State.CHARGING:
                            if (base.fixedAge < this.maxCharge && base.inputBank.skill4.down)
                            {
                                //Chat.AddMessage("charging" + chargePercent);
                                //base.PlayAnimation("FullBody, Override", "SmashFullCharge", "Attack.playbackRate", 1f);
                                this.chargePercent = amped ? 1f : base.fixedAge / this.maxCharge;
                                this.randRelPos = new Vector3((float)Random.Range(-12, 12) / 4f, (float)Random.Range(-12, 12) / 4f, (float)Random.Range(-12, 12) / 4f);
                                //this.randFreq = Random.Range(baseMaxCharge * 50, this.baseMaxCharge * 100) / 100;
                                this.randFreq = Random.Range(1, this.baseMaxCharge * 100) / 100;
                                if (reducerFlipFlop)
                                {
                                    if ((float)this.randFreq <= this.chargePercent)
                                    {
                                        EffectData effectData = new EffectData
                                        {
                                            scale = 1f,
                                            origin = base.characterBody.corePosition + this.randRelPos
                                        };
                                        EffectManager.SpawnEffect(this.effectPrefab, effectData, true);
                                    }
                                    this.reducerFlipFlop = false;
                                }
                                else
                                {
                                    this.reducerFlipFlop = true;
                                }
                                //base.characterMotor.walkSpeedPenaltyCoefficient = 1f - this.chargePercent / 3f;
                                this.IndicatorUpdator();
                            }
                            else
                            {
                                base.animator.SetBool("detroitSmash3Dashing", true);
                                CameraParamsOverrideRequest request = new CameraParamsOverrideRequest
                                {
                                    cameraParamsData = super3CameraParams,
                                    priority = 0,
                                };

                                camOverrideHandle = base.cameraTargetParams.AddParamsOverride(request, 0.2f);

                                dekucon.RARM.Play();
                                int chooseAnim = Random.RandomRangeInt(0, 1);
                                switch (chooseAnim)
                                {
                                    case 0:
                                        attackStartTime = 0.4f;
                                        base.PlayAnimation("FullBody, Override", "DetroitSmash3End3");
                                        break;
                                    case 1:
                                        attackStartTime = 0.4f;
                                        base.PlayAnimation("FullBody, Override", "DetroitSmash3End2");
                                        break;
                                        //case 2:
                                        //    attackStartTime = 0.4f;
                                        //    base.PlayAnimation("FullBody, Override", "DetroitSmash3End3");
                                        //    break;
                                }
                                if (isAuthority && Config.allowVoice.Value)
                                {
                                    AkSoundEngine.PostEvent("ofavoice", gameObject);
                                }
                                detroit3state = super3State.RELEASE;

                            }
                            break;
                        case super3State.RELEASE:
                            if (base.isAuthority)
                            {

                                this.modelTransform = base.GetModelTransform();
                                if (this.characterModel)
                                {
                                    //this.characterModel.invisibilityCount++;
                                }
                                if (this.hurtboxGroup)
                                {
                                    //HurtBoxGroup hurtBoxGroup = this.hurtboxGroup;
                                    //int hurtBoxesDeactivatorCounter = hurtBoxGroup.hurtBoxesDeactivatorCounter + 1;
                                    //hurtBoxGroup.hurtBoxesDeactivatorCounter = hurtBoxesDeactivatorCounter;
                                }

                                TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(this.modelTransform.gameObject);
                                temporaryOverlay.duration = 0.3f;
                                temporaryOverlay.animateShaderAlpha = true;
                                temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                                temporaryOverlay.destroyComponentOnEnd = true;
                                temporaryOverlay.originalMaterial = DekuAssets.fullCowlingMaterial;
                                temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                                temporaryOverlay.AddToCharacterModel(this.modelTransform.GetComponent<CharacterModel>());

                                //base.characterDirection.forward = finalDirection;
                                //base.characterMotor.rootMotion += finalDirection * ( StaticValues.delaware3Acceleration * moveSpeedStat / characterBody.baseMoveSpeed) * Time.fixedDeltaTime;

                                //World Smash teleports straight there instead of travelling
                                if (amped)
                                {
                                    WorldSmashTeleport();
                                    detroit3state = super3State.END;
                                    break;
                                }

                                this.SetPosition(Vector3.Lerp(startPos, areaIndicator.transform.position, detroit3DashTime / 0.3f));

                                detroit3DashTime += Time.fixedDeltaTime;
                                if (detroit3DashTime > 0.2f)
                                {
                                    //base.characterMotor.rootMotion += this.maxMoveVec;

                                    detroit3state = super3State.END;
                                }                                

                            }
                            break;
                        case super3State.END:

                            if (!hasFired && base.isAuthority)
                            {
                                hasFired = true;

                                this.modelTransform = base.GetModelTransform();
                                if (this.modelTransform && EntityStates.ImpMonster.BlinkState.destealthMaterial)
                                {
                                    TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(this.modelTransform.gameObject);
                                    temporaryOverlay.duration = 1f;
                                    temporaryOverlay.destroyComponentOnEnd = true;
                                    temporaryOverlay.originalMaterial = EntityStates.ImpMonster.BlinkState.destealthMaterial;
                                    temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                                    temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                                    temporaryOverlay.animateShaderAlpha = true;
                                    temporaryOverlay.AddToCharacterModel(this.modelTransform.GetComponent<CharacterModel>());

                                }
                                base.characterMotor.disableAirControlUntilCollision = false;
                                base.characterMotor.useGravity = true;

                                if (this.characterModel)
                                {
                                    //Chat.AddMessage("invisibility--");
                                    //this.characterModel.invisibilityCount--;
                                    //this.characterModel.visibility = VisibilityLevel.Visible;
                                }
                                if (this.hurtboxGroup)
                                {
                                    //HurtBoxGroup hurtBoxGroup = this.hurtboxGroup;
                                    //int hurtBoxesDeactivatorCounter = hurtBoxGroup.hurtBoxesDeactivatorCounter - 1;
                                    //hurtBoxGroup.hurtBoxesDeactivatorCounter = hurtBoxesDeactivatorCounter;
                                }
                                if (base.characterMotor)
                                {
                                    base.characterMotor.enabled = true;
                                }

                            }
                            attackStopwatch += Time.fixedDeltaTime;
                            if(attackStopwatch > 0.2f && hasFired)
                            {

                                hasFired = false;
                                blastAttack.baseDamage = damageMult * characterBody.damage;
                                blastAttack.radius = radius;
                                blastAttack.position = characterBody.corePosition;
                                blastAttack.damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary);
                                blastAttack.baseForce = damageMult * StaticValues.detroit3Force;

                                EffectData effectData = new EffectData
                                {
                                    scale = radius,
                                    origin = characterBody.corePosition,
                                    rotation = Quaternion.LookRotation(characterDirection.forward),
                                };
                                EffectData effectData2 = new EffectData
                                {
                                    scale = 1f,
                                    origin = characterBody.corePosition,
                                    rotation = Quaternion.LookRotation(characterDirection.forward),
                                };
                                switch (level)
                                {
                                    case 0:
                                        blastAttack.Fire();
                                        EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                        EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
                                        EffectManager.SpawnEffect(DekuAssets.impactShaderEffect, effectData, false);
                                        break;
                                    case 1:
                                        blastAttack.Fire();
                                        blastAttack.Fire();
                                        EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                        EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                        EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
                                        EffectManager.SpawnEffect(DekuAssets.impactShaderEffect, effectData2, false);
                                        break;
                                    case 2:
                                        blastAttack.Fire();
                                        blastAttack.Fire();
                                        blastAttack.Fire();
                                        blastAttack.Fire();
                                        blastAttack.Fire();
                                        EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                        EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, effectData, true);
                                        EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                        EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
                                        EffectManager.SpawnEffect(DekuAssets.impactShaderEffect, effectData2, false);
                                        if (dekucon.BODYGEARSHIFT.isStopped)
                                        {
                                            dekucon.BODYGEARSHIFT.Play();
                                        }
                                        break;
                                }




                                //World Smash
                                if (amped)
                                {
                                    for (int i = 0; i < 5 * (StaticValues.detroitAmpHitMultiplier - 1); i++)
                                    {
                                        blastAttack.Fire();
                                    }
                                    effectData2.scale = StaticValues.worldSmashRadiusMultiplier;
                                    EffectManager.SpawnEffect(DekuAssets.detroitEffect, effectData2, true);
                                    EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, effectData, true);
                                }

                                AkSoundEngine.PostEvent("impactsfx", this.gameObject);


                                this.outer.SetNextStateToMain();
                                return;
                            }
                            break;
                    }                    
                    break;
			}

			
		}

        private void WorldSmashTeleport()
        {
            Vector3 destination = areaIndicator.transform.position;
            if (raycastHit.collider)
            {
                //stand off whatever was aimed at, so Deku doesn't end up inside it
                destination += raycastHit.normal * Vector3.Distance(characterBody.corePosition, characterBody.footPosition);
            }

            EffectData blinkEffect = new EffectData
            {
                origin = characterBody.corePosition,
                rotation = Util.QuaternionSafeLookRotation(destination - characterBody.corePosition),
            };
            EffectManager.SpawnEffect(EvisDash.blinkPrefab, blinkEffect, true);
            this.SetPosition(destination);
            blinkEffect.origin = destination;
            EffectManager.SpawnEffect(EvisDash.blinkPrefab, blinkEffect, true);
            Util.PlaySound(EvisDash.endSoundString, base.gameObject);
        }

        private void SetPosition(Vector3 newPosition)
        {
            if (base.characterMotor)
            {
                base.characterMotor.Motor.SetPositionAndRotation(newPosition, Quaternion.identity, true);
            }
        }

        public void IndicatorUpdator()
        {
            Ray aimRay = base.GetAimRay();
            Vector3 direction = aimRay.direction;
            this.maxDistance = (baseDistance + 4f * this.chargePercent) * this.baseDistance * (this.moveSpeedStat / 7f);
            Physics.Raycast(aimRay.origin, aimRay.direction, out this.raycastHit, this.maxDistance);
            this.hitDis = this.raycastHit.distance;
            bool flag = this.hitDis < this.maxDistance && this.hitDis > 0f;
            if (flag)
            {
                this.maxDistance = this.hitDis;
            }
            this.damageMult = Modules.StaticValues.detroit3DamageCoefficient + StaticValues.detroit3DamageMultiplier * (this.chargePercent * Modules.StaticValues.detroit3DamageCoefficient);
            this.radius = (this.baseRadius * this.damageMult) / 4f;
            if (amped)
            {
                this.radius *= StaticValues.worldSmashRadiusMultiplier;
            }
            this.maxMoveVec = this.maxDistance * direction;

            if (this.areaIndicator)
            {
                this.areaIndicator.transform.localScale = Vector3.one * this.radius;
                this.areaIndicator.transform.localPosition = aimRay.origin + this.maxMoveVec;
            }
        }


        public override void Update()
        {
            base.Update();
            //indicator update
            switch (state)
            {
                case superState.SUPER1:
                    if (this.areaIndicator)
                    {
                        this.areaIndicator.transform.localScale = Vector3.one * blastRadius * (attackSpeedStat);
                        this.areaIndicator.transform.localPosition = blastPosition;
                    }
                    break;
                case superState.SUPER2:
                    break;
                case superState.SUPER3:
                    

                    break;

            }
        }

        //amped neutral: four gearshifted punches, then a big one with the shockwave
        private void QuintupleUpdate()
        {
            if (base.isAuthority && quintupleHitsDone < StaticValues.detroitQuintupleHits)
            {
                //hover until the last punch, so blinking to a flyer doesn't drop Deku
                base.characterMotor.velocity = Vector3.zero;
            }

            while (quintupleHitsDone < StaticValues.detroitQuintupleHits && base.fixedAge > quintupleNextHitTime)
            {
                quintupleHitsDone++;
                QuintuplePunch(quintupleHitsDone == StaticValues.detroitQuintupleHits);
            }

            if (base.isAuthority && quintupleHitsDone == StaticValues.detroitQuintupleHits)
            {
                ShockwaveEffects();
            }
            if (base.fixedAge > duration && base.isAuthority)
            {
                this.outer.SetNextStateToMain();
            }
        }

        private void QuintuplePunch(bool isFinal)
        {
            if (dekucon.RARMGEARSHIFT.isStopped)
            {
                dekucon.RARMGEARSHIFT.Play();
            }
            EffectManager.SimpleMuzzleFlash(DekuAssets.mageLightningBombEffectPrefab, gameObject, "RHand", false);
            AkSoundEngine.PostEvent("impactsfx", this.gameObject);

            if (quintupleHitsDone == StaticValues.detroitQuintupleHits - 1)
            {
                //wind up for the last punch
                quintupleNextHitTime += StaticValues.detroitQuintupleFinalDelay;
                base.PlayAnimation("FullBody, Override", "DetroitSmash1");
            }
            else if (!isFinal)
            {
                quintupleNextHitTime += StaticValues.detroitQuintupleInterval;
                base.PlayCrossfade("FullBody, Override", quintupleHitsDone % 2 == 0 ? "SmashRushL" : "SmashRushR", "Slash.playbackRate", StaticValues.detroitQuintupleInterval, 0.01f);
            }

            //only the owning player fires, otherwise every player in the lobby deals the damage again
            if (!base.isAuthority) return;

            FindQuintupleTarget();

            blastAttack.position = blastPosition;
            blastAttack.baseDamage = (isFinal ? StaticValues.detroitQuintupleFinalDamageCoefficient : StaticValues.detroitQuintupleDamageCoefficient) * damageStat * attackSpeedStat;
            //the first punches hold enemies in place, otherwise they'd be knocked away from the last one
            blastAttack.baseForce = isFinal ? blastForce : 0f;
            blastAttack.damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary);
            blastAttack.Fire();

            EffectData areaEffect = new EffectData
            {
                scale = blastRadius,
                origin = characterBody.corePosition,
                rotation = Quaternion.LookRotation(characterDirection.forward),
            };
            EffectData punchEffect = new EffectData
            {
                scale = isFinal ? StaticValues.detroitAmpRadiusMultiplier : 1f,
                origin = characterBody.corePosition,
                rotation = Quaternion.LookRotation(characterDirection.forward),
            };
            EffectManager.SpawnEffect(DekuAssets.detroitEffect, punchEffect, true);
            EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, areaEffect, true);
            if (isFinal)
            {
                EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, areaEffect, true);
                EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, areaEffect, true);
                FireShockwave();
            }
        }

        //blinks to the nearest enemy once the target dies or gets out of reach. With nobody near, Deku keeps punching where he is
        private void FindQuintupleTarget()
        {
            blastPosition = characterBody.corePosition + (characterDirection.forward * (StaticValues.detroitRadius * 0.5f));

            if (quintupleHitsDone == 1)
            {
                quintupleTarget = dekucon.GetTrackingTarget();
            }
            if (IsInPunchReach(quintupleTarget)) return;

            quintupleTarget = dekucon.GetNearestTarget(StaticValues.detroitQuintupleBlinkRange);
            //the first punch lands where Deku is, like the normal version
            if (!quintupleTarget || quintupleHitsDone == 1) return;

            EffectData blinkEffect = new EffectData
            {
                origin = characterBody.corePosition,
                rotation = Util.QuaternionSafeLookRotation(quintupleTarget.transform.position - characterBody.corePosition),
            };
            EffectManager.SpawnEffect(EvisDash.blinkPrefab, blinkEffect, true);
            TeleportNextTo(quintupleTarget.healthComponent.body);
            blinkEffect.origin = characterBody.corePosition;
            EffectManager.SpawnEffect(EvisDash.blinkPrefab, blinkEffect, true);
            Util.PlaySound(EvisDash.endSoundString, base.gameObject);

            blastPosition = characterBody.corePosition + (characterDirection.forward * (StaticValues.detroitRadius * 0.5f));
        }

        private bool IsInPunchReach(HurtBox target)
        {
            if (!target || !target.healthComponent || !target.healthComponent.alive || !target.healthComponent.body) return false;
            CharacterBody targetBody = target.healthComponent.body;
            return Vector3.Distance(blastPosition, targetBody.corePosition) - targetBody.radius <= blastRadius;
        }

        //hits everything in a line past the punch
        private void FireShockwave()
        {
            shockwaveStartTime = base.fixedAge;
            shockwaveDirection = base.GetAimRay().direction;
            shockwaveStart = blastPosition + shockwaveDirection * blastRadius;

            new BulletAttack
            {
                bulletCount = 1U,
                aimVector = shockwaveDirection,
                origin = shockwaveStart,
                damage = StaticValues.detroitShockwaveDamageCoefficient * damageStat * attackSpeedStat,
                damageColorIndex = DamageColorIndex.Default,
                damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary),
                falloffModel = FalloffModel.None,
                maxDistance = StaticValues.detroitShockwaveRange,
                force = blastForce,
                hitMask = LayerIndex.CommonMasks.bullet,
                minSpread = 0f,
                maxSpread = 0f,
                isCrit = RollCrit(),
                owner = gameObject,
                muzzleName = "RHand",
                smartCollision = false,
                procChainMask = default,
                procCoefficient = 1f,
                radius = StaticValues.detroitShockwaveRadius,
                sniper = false,
                stopperMask = LayerIndex.noCollision.mask,
                weapon = null,
                spreadPitchScale = 0f,
                spreadYawScale = 0f,
                queryTriggerInteraction = QueryTriggerInteraction.UseGlobal,
                hitEffectPrefab = DekuAssets.dekuHitImpactEffect
            }.Fire();
        }

        //rings travelling away from Deku
        private void ShockwaveEffects()
        {
            int effectsDue = Mathf.Min(Mathf.FloorToInt((base.fixedAge - shockwaveStartTime) / StaticValues.detroitShockwaveEffectInterval), Mathf.RoundToInt(StaticValues.detroitShockwaveRange / StaticValues.detroitShockwaveEffectSpacing));
            while (shockwaveEffects < effectsDue)
            {
                shockwaveEffects++;
                EffectData shockwaveEffect = new EffectData
                {
                    origin = shockwaveStart + shockwaveDirection * (StaticValues.detroitShockwaveEffectSpacing * shockwaveEffects),
                    scale = StaticValues.detroitShockwaveRadius,
                    rotation = Util.QuaternionSafeLookRotation(shockwaveDirection),
                };
                EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, shockwaveEffect, true);
                EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, shockwaveEffect, true);
            }
        }

        //the server moves the enemies, so Deku is free to act while the tornado holds them
        private void StartTornado()
        {
            Vector3 holdPoint = GetPointAbove(characterBody.corePosition, StaticValues.superPullHeight);
            float tornadoDamage = StaticValues.detroit2TornadoDamageCoefficient * damageStat * attackSpeedStat;
            new PerformSuperPullNetworkRequest(characterBody.masterObjectId, true, holdPoint, holdPoint, tornadoDamage, RollCrit()).Send(NetworkDestination.Server);
        }

        public override void OnExit()
        {
            base.OnExit();
            if (areaIndicator)
            {
                this.areaIndicator.SetActive(false);
                EntityState.Destroy(this.areaIndicator);
            }
            base.characterMotor.disableAirControlUntilCollision = false;
            base.characterMotor.useGravity = true;
            this.modelTransform = base.GetModelTransform();

            //if (this.characterModel)
            //{
            //    this.characterModel.invisibilityCount--;
            //    this.characterModel.visibility = VisibilityLevel.Visible;
            //}
            //if (this.hurtboxGroup)
            //{
            //    HurtBoxGroup hurtBoxGroup = this.hurtboxGroup;
            //    int hurtBoxesDeactivatorCounter = hurtBoxGroup.hurtBoxesDeactivatorCounter - 1;
            //    hurtBoxGroup.hurtBoxesDeactivatorCounter = hurtBoxesDeactivatorCounter;
            //}
            if (base.characterMotor)
            {
                base.characterMotor.enabled = true;
            }
            base.cameraTargetParams.RemoveParamsOverride(camOverrideHandle, 1f);
            //if (base.cameraTargetParams) base.cameraTargetParams.fovOverride = -1f;
        }
        public override InterruptPriority GetMinimumInterruptPriority()
		{
			return InterruptPriority.Death;
		}
	}
}