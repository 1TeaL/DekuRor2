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
using static UnityEngine.UI.Image;
using DekuMod.SkillStates.BlackWhip;
using UnityEngine.UIElements;
using static RoR2.CameraTargetParams;
using HG;

namespace DekuMod.SkillStates.ShootStyle
{

	public class ShootStyleSuper : BaseSpecial
	{
		private bool hasFired;

		private BlastAttack blastAttack;
        private float blastRadius;
        private float blastDamage;
        private Vector3 blastPosition;
        private float blastForce;
        private DamageType blastType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary);

        private Transform modelTransform;
        private CharacterModel characterModel;
        public static float initialSpeedCoefficient = StaticValues.stlouis3InitialSpeed;
        public static float SpeedCoefficient;
        private Vector3 forwardDirection;
        private Vector3 previousPosition;
        public Vector3 origin;
        public Vector3 final;
        private readonly BullseyeSearch search = new BullseyeSearch();
        private readonly BullseyeSearch blackwhipSearch = new BullseyeSearch();
        public int numberOfHits;


        private bool goneInvis;
		private GameObject muzzlePrefab = RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/effects/muzzleflashes/MuzzleflashMageLightningLarge");
        public GameObject blastEffectPrefab = RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/effects/SonicBoomEffect");
        private EffectData effectData;
        private EffectData effectData2;
        private Animator animator;
        private float attackTimer;
        private float duration;
        private bool hasDashed;
        private float firetime;
        private int totalHits1;
        private float timer1;
        private float previousMass;
        private float angle;
        private int blackwhipBlasts;

        private bool chainStarted;

        private int blitzKicksLeft;
        private int blitzKicksTotal;
        private float blitzTimer;
        private float blitzDamageMultiplier;
        private bool blitzHidden;
        private readonly Dictionary<HealthComponent, int> blitzHits = new Dictionary<HealthComponent, int>();

        private GameObject aimSphere;
        private HurtBoxGroup hurtboxGroup;

        private CharacterCameraParamsData super1CameraParams = new CharacterCameraParamsData()
        {
            maxPitch = 70,
            minPitch = -70,
            pivotVerticalOffset = 1f,
            idealLocalCameraPos = new Vector3(0, 0.0f, -20f),
            wallCushion = 0.1f,
        };
        private CharacterCameraParamsData super2CameraParams = new CharacterCameraParamsData()
        {
            maxPitch = 70,
            minPitch = -70,
            pivotVerticalOffset = 1f,
            idealLocalCameraPos = new Vector3(0, 15f, -30f),
            wallCushion = 0.1f,
        };
        private CharacterCameraParamsData super3CameraParams = new CharacterCameraParamsData()
        {
            maxPitch = 70,
            minPitch = -70,
            pivotVerticalOffset = 1f,
            idealLocalCameraPos = new Vector3(0, 0.0f, -50f),
            wallCushion = 0.1f,
        };

        private CameraParamsOverrideHandle camOverrideHandle;
        public enum stlouis3State { STARTUP, DASH, ATTACK, BLITZ, BLITZEND};
        public stlouis3State stlouis3;

        public override void OnEnter()
		{
			base.OnEnter();
            this.animator = base.GetModelAnimator();
            base.GetModelAnimator().SetFloat("Attack.playbackRate", 1f);

			Ray aimRay = base.GetAimRay();
			characterBody.SetAimTimer(2f);


            this.animator = base.GetModelAnimator();


            //PlayCrossfade("FullBody, Override", "StLouis45", "Attack.playbackRate", 1f, 0.01f);
            //EffectManager.SimpleMuzzleFlash(Modules.Asset.dekuKickEffect, base.gameObject, "Swing1", true);



            //blast attack
            blastAttack = new BlastAttack();
			blastAttack.procCoefficient = 1f;
			blastAttack.attacker = base.gameObject;
			blastAttack.crit = Util.CheckRoll(base.characterBody.crit, base.characterBody.master);
			blastAttack.falloffModel = BlastAttack.FalloffModel.None;
			blastAttack.baseForce = 1000f;
			blastAttack.teamIndex = TeamComponent.GetObjectTeam(blastAttack.attacker);
			blastAttack.damageType = blastType;
			blastAttack.attackerFiltering = AttackerFiltering.NeverHitSelf;
            blastAttack.radius = blastRadius;
            blastAttack.baseDamage = blastDamage;
            blastAttack.position = blastPosition;
            blastAttack.baseForce = blastForce;

            effectData = new EffectData
            {
                scale = blastRadius,
                origin = blastPosition,
                rotation = Quaternion.LookRotation(new Vector3(base.GetAimRay().direction.x, base.GetAimRay().direction.y, base.GetAimRay().direction.z)),
            };
            effectData2 = new EffectData
            {
                scale = attackSpeedStat,
                origin = blastPosition,
                rotation = Quaternion.LookRotation(new Vector3(base.GetAimRay().direction.x, base.GetAimRay().direction.y, base.GetAimRay().direction.z)),
            };

        }

		protected override void NeutralSuper()
		{
			base.NeutralSuper();
            characterDirection.forward = base.GetAimRay().direction;

            float currentMovespeed = this.moveSpeedStat;
            bool isSprinting = base.characterBody.isSprinting;
            if (isSprinting)
            {
                currentMovespeed /= base.characterBody.sprintingSpeedMultiplier;
            }
            float basemovespeedMultiplier = (currentMovespeed / base.characterBody.baseMoveSpeed - 1f) * 0.67f;
            float movespeedMultiplier = basemovespeedMultiplier + 1f;
            blastRadius = StaticValues.stlouisRadius * movespeedMultiplier;
            if (amped)
            {
                blastRadius *= StaticValues.stlouisAmpRadiusMultiplier;
            }
            blastDamage = StaticValues.stlouisDamageCoefficient * damageStat * movespeedMultiplier;
			//set in front of deku exactly
			blastPosition = characterBody.corePosition + (base.GetAimRay().direction* (blastRadius * 0.5f));
            blastForce = 0f;
            duration = StaticValues.stlouisDuration;
            //play animation of kick

            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();
                this.hurtboxGroup = this.modelTransform.GetComponent<HurtBoxGroup>();
            }
            GetModelAnimator().SetFloat("Attack.playbackRate", 1f);
            PlayCrossfade("FullBody, Override", "StLouis1", "Attack.playbackRate", duration, 0.1f);
            if (base.isAuthority && Config.allowVoice.Value)
            {
                AkSoundEngine.PostEvent("stlouisvoice", this.gameObject);
            }
            AkSoundEngine.PostEvent("stlouissfx", this.gameObject);

            EffectManager.SpawnEffect(Modules.DekuAssets.dekuLeftKickEffect, new EffectData
            {
                origin = characterBody.corePosition,
                scale = 1f,
                rotation = Util.QuaternionSafeLookRotation(base.GetAimRay().direction)

            }, true);
            dekucon.RLEG.Play();

            switch (level)
            {
                case 0:
                    totalHits1 = Mathf.RoundToInt(StaticValues.stlouisTotalHits * movespeedMultiplier);
                    break;
                case 1:
                    totalHits1 = Mathf.RoundToInt(StaticValues.stlouisTotalHits * movespeedMultiplier * StaticValues.stlouisLevel2Multiplier);
                    break;
                case 2:
                    totalHits1 = Mathf.RoundToInt(StaticValues.stlouisTotalHits * movespeedMultiplier * StaticValues.stlouisLevel3Multiplier);
                    break;
            }
            CameraParamsOverrideRequest request = new CameraParamsOverrideRequest
            {
                cameraParamsData = super1CameraParams,
                priority = 0,
            };

            camOverrideHandle = base.cameraTargetParams.AddParamsOverride(request, this.duration / totalHits1);

        }
        protected override void BackwardSuper()
        {
			base.BackwardSuper();
            characterDirection.forward = base.GetAimRay().direction;

            //characterBody.ApplyBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex, 1, 1);

            float currentMovespeed = this.moveSpeedStat;
            bool isSprinting = base.characterBody.isSprinting;
            if (isSprinting)
            {
                currentMovespeed /= base.characterBody.sprintingSpeedMultiplier;
            }
            float basemovespeedMultiplier = (currentMovespeed / base.characterBody.baseMoveSpeed - 1f) * 0.67f;
            float movespeedMultiplier = basemovespeedMultiplier + 1f;

            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();
                this.hurtboxGroup = this.modelTransform.GetComponent<HurtBoxGroup>();
            }
            //indicator
            this.aimSphere = UnityEngine.Object.Instantiate<GameObject>(ArrowRain.areaIndicatorPrefab);
            this.aimSphere.SetActive(true);
            duration = StaticValues.stlouisDuration2;
            firetime = duration * 0.5f;
            blastRadius = StaticValues.stlouisRadius2 * movespeedMultiplier;
            blastPosition = base.GetAimRay().origin + base.GetAimRay().direction * blastRadius * 2f;

            CameraParamsOverrideRequest request = new CameraParamsOverrideRequest
            {
                cameraParamsData = super2CameraParams,
                priority = 0,
            };

            camOverrideHandle = base.cameraTargetParams.AddParamsOverride(request, firetime);

            //play animation of blackwhip lift up and slam
            GetModelAnimator().SetFloat("Attack.playbackRate", 1f);
            PlayCrossfade("FullBody, Override", "BlackwhipSmash", "Attack.playbackRate", duration, 0.1f);

            dekucon.RARM.Play();
            dekucon.LARM.Play();
            //if (base.isAuthority && Config.allowVoice.Value)
            //{
            //    AkSoundEngine.PostEvent("stlouisvoice", this.gameObject);
            //}
            AkSoundEngine.PostEvent("blackwhipsfx", this.gameObject);

            switch (level)
            {
                case 0:
                    angle = 60f;
                    break;
                case 1:
                    angle = 180f;
                    break;
                case 2:
                    angle = 360f;
                    break;
            }

            //amped: the server pulls everyone in instead
            if (!amped)
            {
                BlackWhipSmashSearch(1);
            }
            else
            {
                AttachBlackwhipLines();
            }
            this.UpdateAreaIndicator();
            if (amped && base.isAuthority)
            {
                Vector3 holdPoint = GetPointAbove(characterBody.corePosition, StaticValues.superPullHeight);
                float slamDamage = StaticValues.stlouis2AmpDamageCoefficient * damageStat;
                new PerformSuperPullNetworkRequest(characterBody.masterObjectId, false, holdPoint, aimSphere.transform.position + Vector3.up, slamDamage, RollCrit()).Send(NetworkDestination.Server);
            }
        }

        private void UpdateAreaIndicator()
        {
            bool isAuthority = base.isAuthority;
            bool flag = isAuthority;
            if (flag)
            {
                this.aimSphere.transform.localScale = Vector3.one * blastRadius;
            }
            RaycastHit raycastHit;
            bool flag2 = Physics.Raycast(base.GetAimRay().origin, base.GetAimRay().direction, out raycastHit, blastRadius*2f, LayerIndex.world.mask | LayerIndex.entityPrecise.mask);
            //bool flag2 = Physics.Raycast(blastPosition, Vector3.down, out raycastHit, 200f, LayerIndex.world.mask | LayerIndex.entityPrecise.mask);
            bool flag3 = flag2;
            if (flag3)
            {
                this.aimSphere.transform.position = raycastHit.point + Vector3.up;
                this.aimSphere.transform.up = raycastHit.normal;
                this.aimSphere.transform.forward = Vector3.up;
            }
            else
            {
                Vector3 position = base.GetAimRay().origin + base.GetAimRay().direction * blastRadius * 2f;
                this.aimSphere.transform.position = position;
                this.aimSphere.transform.up = raycastHit.normal;
                this.aimSphere.transform.forward = Vector3.up;
            }
        }
        protected override void ForwardSuper()
        {
            base.ForwardSuper();

            this.modelTransform = base.GetModelTransform();
            if (this.modelTransform)
            {
                this.animator = this.modelTransform.GetComponent<Animator>();
                this.characterModel = this.modelTransform.GetComponent<CharacterModel>();
                this.hurtboxGroup = this.modelTransform.GetComponent<HurtBoxGroup>();
            }
            base.characterMotor.disableAirControlUntilCollision = false;

            forwardDirection = base.GetAimRay().direction;
            if (base.characterMotor && base.characterDirection)
            {
                base.characterMotor.velocity.y = 0f;
                base.characterMotor.velocity = this.forwardDirection * SpeedCoefficient;
            }


            origin = base.characterBody.corePosition;
            base.characterMotor.useGravity = false;
            this.previousMass = base.characterMotor.mass;
            base.characterMotor.mass = 0f;

            goneInvis = false;
            duration = 1f;
            characterBody.ApplyBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex, 1, 0.5f);
            stlouis3 = stlouis3State.STARTUP;
            CameraParamsOverrideRequest request = new CameraParamsOverrideRequest
            {
                cameraParamsData = super1CameraParams,
                priority = 0,
            };

            camOverrideHandle = base.cameraTargetParams.AddParamsOverride(request, 0.4f);

            float currentMovespeed = this.moveSpeedStat;
            bool isSprinting = base.characterBody.isSprinting;
            if (isSprinting)
            {
                currentMovespeed /= base.characterBody.sprintingSpeedMultiplier;
            }
            float basemovespeedMultiplier = (currentMovespeed / base.characterBody.baseMoveSpeed - 1f) * 0.67f;
            float movespeedMultiplier = basemovespeedMultiplier + 1f;

            SpeedCoefficient = initialSpeedCoefficient * movespeedMultiplier;

            //TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(new GameObject());
            //temporaryOverlay.duration = 1f;
            //temporaryOverlay.animateShaderAlpha = true;
            //temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
            //temporaryOverlay.destroyComponentOnEnd = true;
            //temporaryOverlay.originalMaterial = DekuAssets.mercDashMaterial;
            //temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();



            switch (level)
            {
                case 0:
                    numberOfHits = Mathf.RoundToInt(StaticValues.stlouisTotalHits3 * movespeedMultiplier);
                    break;
                case 1:
                    SpeedCoefficient *= StaticValues.stlouis3Level2Multiplier;
                    numberOfHits = Mathf.RoundToInt(StaticValues.stlouisTotalHits3 * movespeedMultiplier * StaticValues.stlouis3Level2Multiplier);
                    break;
                case 2:
                    SpeedCoefficient *= StaticValues.stlouis3Level3Multiplier;
                    numberOfHits = Mathf.RoundToInt(StaticValues.stlouisTotalHits3 * movespeedMultiplier * StaticValues.stlouis3Level3Multiplier);
                    if (amped)
                    {
                        numberOfHits *= StaticValues.stlouisAmpHitMultiplier;
                        blitzDamageMultiplier = movespeedMultiplier;
                        blitzKicksTotal = Mathf.Clamp(Mathf.RoundToInt(StaticValues.stlouis3BlitzKicks * movespeedMultiplier), StaticValues.stlouis3BlitzKicks, StaticValues.stlouis3BlitzMaxKicks);
                    }
                    break;
            }

            GetModelAnimator().SetFloat("Attack.playbackRate", 1f);
            PlayCrossfade("FullBody, Override", "StLouis3", "Attack.playbackRate", duration, 0.1f);

            if (base.isAuthority && Config.allowVoice.Value)
            {
                AkSoundEngine.PostEvent("stlouisvoice", this.gameObject);
            }
            AkSoundEngine.PostEvent("stlouissfx", this.gameObject);
        }



        public override void FixedUpdate()
		{
			base.FixedUpdate();

			switch(state)
			{
				case superState.SUPER1:
                    Ray aimRay = base.GetAimRay();
                    timer1 += Time.fixedDeltaTime;
                    if (timer1 > this.duration / totalHits1)
                    {
                        timer1 = 0f;
                        blastAttack.position = blastPosition;

                        //only the owning player fires, otherwise every player in the lobby deals the damage again
                        if (base.isAuthority)
                        {
                            //blastAttack.Fire();
                            BlastAttack.Result result = blastAttack.Fire();
                            if (amped)
                            {
                                //for (int i = 0; i < StaticValues.stlouisAmpHitMultiplier - 1; i++)
                                //{
                                //    blastAttack.Fire();
                                //}
                                StartChain(result);
                            }
                        }
                        EffectManager.SpawnEffect(Modules.DekuAssets.lightningNovaEffectPrefab, new EffectData
                        {
                            origin = blastPosition,
                            scale = blastRadius,
                            rotation = Util.QuaternionSafeLookRotation(aimRay.direction)

                        }, true);
                        EffectManager.SpawnEffect(Modules.DekuAssets.sonicboomEffectPrefab, new EffectData
                        {
                            origin = blastPosition,
                            scale = blastRadius,
                            rotation = Util.QuaternionSafeLookRotation(aimRay.direction)

                        }, true);
                        blastPosition += characterDirection.forward * (StaticValues.stlouisRadius * attackSpeedStat * 0.5f);
                    }
                    else timer1 += Time.fixedDeltaTime;


                    if ((base.fixedAge >= this.duration && base.isAuthority))
                    {
                        this.outer.SetNextStateToMain();
                        return;
                    }
                    break;
				case superState.SUPER2:
                    characterMotor.velocity.y = 0f;
                    characterDirection.forward = base.GetAimRay().direction;
                    blastPosition = base.GetAimRay().origin + base.GetAimRay().direction * blastRadius * 2f;

                    if (base.fixedAge > firetime)
                    {
                        attackTimer += Time.fixedDeltaTime;
                        if (!amped)
                        {
                            BlackWhipSmashSearch(2);
                        }

                    }
                    if (base.fixedAge >= firetime + 0.2f && !hasFired)
                    {
                        hasFired = true;
                        blastAttack.radius = blastRadius;
                        blastAttack.procCoefficient = 1f;
                        blastAttack.position = aimSphere.transform.position;
                        blastAttack.attacker = base.gameObject;
                        blastAttack.crit = base.RollCrit();
                        blastAttack.baseDamage = base.characterBody.damage * StaticValues.stlouisDamageCoefficient2;
                        blastAttack.falloffModel = BlastAttack.FalloffModel.None;
                        blastAttack.baseForce = 1000f;
                        blastAttack.teamIndex = base.teamComponent.teamIndex;
                        blastAttack.damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary);
                        blastAttack.attackerFiltering = AttackerFiltering.NeverHitSelf;
                        EffectData effectData = new EffectData
                        {
                            scale = blastRadius,
                            origin = aimSphere.transform.position,
                            rotation = Quaternion.LookRotation(characterDirection.forward),
                        };
                        EffectData effectData2 = new EffectData
                        {
                            scale = 1f,
                            origin = aimSphere.transform.position,
                            rotation = Quaternion.LookRotation(characterDirection.forward),
                        };
                        switch (level)
                        {
                            case 0:
                                if (base.isAuthority) blastAttack.Fire();
                                EffectManager.SpawnEffect(DekuAssets.blackwhipSmashEffect, effectData2, true);
                                break;
                            case 1:
                                blastAttack.baseDamage = base.characterBody.damage * StaticValues.stlouisDamageCoefficient2 * StaticValues.stlouisLevel2Multiplier;
                                blastAttack.damageType = new DamageTypeCombo(DamageType.Freeze2s, DamageTypeExtended.Generic, DamageSource.Secondary);
                                if (base.isAuthority) blastAttack.Fire();
                                EffectManager.SpawnEffect(DekuAssets.blackwhipSmashEffect, effectData2, true);
                                EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                break;
                            case 2:
                                blastAttack.baseDamage = base.characterBody.damage * StaticValues.stlouis2MasteredDamageCoefficient;
                                blastAttack.damageType = new DamageTypeCombo(DamageType.Freeze2s, DamageTypeExtended.Generic, DamageSource.Secondary);
                                if (base.isAuthority && !amped)
                                {
                                    blackwhipBlasts = 0;
                                    BlackWhipSmashSearch(3);
                                    //nothing was grabbed, so slam the target area instead
                                    if (blackwhipBlasts == 0)
                                    {
                                        blastAttack.Fire();
                                    }
                                }
                                EffectManager.SpawnEffect(DekuAssets.blackwhipSmashEffect, effectData2, true);
                                EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, effectData, true);
                                break;
                        }

                    }
                    if(base.fixedAge > duration)
                    {
                        this.outer.SetNextStateToMain();
                        return;
                    }
                    break; 
				case superState.SUPER3:

                    switch (stlouis3)
                    {
                        case stlouis3State.STARTUP:
                            //Chat.AddMessage("startup");

                            if(base.fixedAge <= 0.4f)
                            {
                                characterMotor.velocity = Vector3.zero;
                            }
                            if (dekucon.WINDTRAIL.isStopped)
                            {
                                dekucon.WINDTRAIL.Play();
                            }
                            if(level == 2)
                            {
                                if (dekucon.BODYGEARSHIFT.isStopped)
                                {
                                    dekucon.BODYGEARSHIFT.Play();
                                }
                            }
                            //amped: blitz every enemy in range. With nobody in range, dash like normal
                            if (amped && base.fixedAge > StaticValues.stlouis3BlitzStartTime && FindBlitzTarget())
                            {
                                StartBlitz();
                                break;
                            }
                            if (base.fixedAge > 0.4f && base.isAuthority)
                            {
                                AkSoundEngine.PostEvent("ofasfx", this.gameObject);
                                Util.PlaySound(EvisDash.endSoundString, base.gameObject);

                                this.modelTransform = base.GetModelTransform();


                                if (this.modelTransform)
                                {
                                    this.animator = this.modelTransform.GetComponent<Animator>();
                                    this.characterModel = this.modelTransform.GetComponent<CharacterModel>();
                                    this.hurtboxGroup = this.modelTransform.GetComponent<HurtBoxGroup>();

                                    //TemporaryOverlayInstance temporaryOverlay = TemporaryOverlayManager.AddOverlay(new GameObject());
                                    //temporaryOverlay.duration = 1f;
                                    //temporaryOverlay.destroyComponentOnEnd = true;
                                    //temporaryOverlay.originalMaterial = DekuAssets.fullCowlingMaterial;
                                    //temporaryOverlay.inspectorCharacterModel = this.animator.gameObject.GetComponent<CharacterModel>();
                                    //temporaryOverlay.alphaCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
                                    //temporaryOverlay.animateShaderAlpha = true;

                                }
                                if (!goneInvis)
                                {
                                    goneInvis = true;
                                    if (this.characterModel)
                                    {
                                        //this.characterModel.invisibilityCount++;
                                        this.characterModel.invisibilityCount = 1;
                                        //this.characterModel.visibility = VisibilityLevel.Invisible;
                                    }
                                    if (this.hurtboxGroup)
                                    {
                                        HurtBoxGroup hurtBoxGroup = this.hurtboxGroup;
                                        int hurtBoxesDeactivatorCounter = hurtBoxGroup.hurtBoxesDeactivatorCounter + 1;
                                        hurtBoxGroup.hurtBoxesDeactivatorCounter = hurtBoxesDeactivatorCounter;
                                    }

                                }
                                dekucon.RLEG.Play();
                                stlouis3 = stlouis3State.DASH;
                            }
                            break;
                        case stlouis3State.BLITZ:
                            characterMotor.velocity = Vector3.zero;
                            BlitzUpdate();
                            break;
                        case stlouis3State.BLITZEND:
                            characterMotor.velocity = Vector3.zero;
                            blitzTimer += Time.fixedDeltaTime;
                            if (blitzTimer > StaticValues.stlouis3BlitzEndTime && base.isAuthority)
                            {
                                this.outer.SetNextStateToMain();
                                return;
                            }
                            break;
                        case stlouis3State.DASH:


                            this.CreateBlinkEffect(Util.GetCorePosition(base.gameObject));


                            switch (level)
                            {
                                case 0:
                                    characterMotor.velocity.y = 0f;
                                    base.characterMotor.rootMotion += forwardDirection * SpeedCoefficient * Time.fixedDeltaTime;
                                    break;
                                case 1:
                                    characterMotor.velocity.y = 0f;
                                    base.characterMotor.rootMotion += forwardDirection * SpeedCoefficient * Time.fixedDeltaTime;
                                    break;
                                case 2:

                                    characterMotor.velocity = Vector3.zero;
                                    break;
                            }

                            if(base.fixedAge > 0.8f && base.isAuthority)
                            {

                                switch (level)
                                {
                                    case 0:
                                        break;
                                    case 1:
                                        break;
                                    case 2:
                                        //base.characterMotor.rootMotion += forwardDirection * SpeedCoefficient * 0.3f;
                                        //the game moves Deku after this tick, so wait for it before saving where he ended up
                                        if (!hasDashed)
                                        {
                                            hasDashed = true;
                                            base.characterMotor.rootMotion += forwardDirection * SpeedCoefficient * 0.3f;
                                            return;
                                        }
                                        break;
                                }

                                PlayAnimation("FullBody, Override", "StLouis3End", "Attack.playbackRate", duration, 0.01f);


                                EffectManager.SimpleMuzzleFlash(EvisDash.blinkPrefab, base.gameObject, "RFoot", false);
                                EffectManager.SimpleMuzzleFlash(Modules.DekuAssets.muzzleflashMageLightningLargePrefab, base.gameObject, "RFoot", false);

                                base.characterMotor.disableAirControlUntilCollision = false;
                                base.characterMotor.useGravity = true;
                                if (base.characterMotor)
                                {
                                    base.characterMotor.enabled = true;
                                }
                                //final = base.transform.position;
                                final = base.characterMotor.Motor.TransientPosition;
                                ApplyComponent();

                                stlouis3 = stlouis3State.ATTACK;
                            }
                            break;
                        case stlouis3State.ATTACK:
                            
                            if (goneInvis)
                            {
                                goneInvis = false;
                                if (this.characterModel)
                                {
                                    //this.characterModel.invisibilityCount--;
                                    this.characterModel.invisibilityCount = 0;
                                    //this.characterModel.visibility = VisibilityLevel.Invisible;
                                }
                                if (this.hurtboxGroup)
                                {
                                    HurtBoxGroup hurtBoxGroup = this.hurtboxGroup;
                                    int hurtBoxesDeactivatorCounter = hurtBoxGroup.hurtBoxesDeactivatorCounter - 1;
                                    hurtBoxGroup.hurtBoxesDeactivatorCounter = hurtBoxesDeactivatorCounter;
                                }

                            }
                            //attackTimer += Time.fixedDeltaTime;
                            characterMotor.velocity.y = 0f;
                            characterMotor.velocity *= 0.1f;
                            if (base.fixedAge > 1.3f)
                            {
                                EffectData effectData = new EffectData
                                {
                                    scale = 1f,
                                    origin = blastPosition,
                                    rotation = Quaternion.LookRotation(characterDirection.forward),
                                };

                                EffectManager.SpawnEffect(DekuAssets.slashEffect, effectData, true);

                                this.outer.SetNextStateToMain();
                                return;
                            }

                            break;
                    }


                    break;
			}

			
		}

        
        public void BlackWhipSmashSearch(int state)
        {
            blackwhipSearch.teamMaskFilter = TeamMask.GetEnemyTeams(base.GetTeam());
            blackwhipSearch.filterByLoS = false;
            blackwhipSearch.searchOrigin = base.GetAimRay().origin;
            blackwhipSearch.searchDirection = base.GetAimRay().direction;
            blackwhipSearch.sortMode = BullseyeSearch.SortMode.Distance;
            blackwhipSearch.maxDistanceFilter = blastRadius * 2f;
            blackwhipSearch.maxAngleFilter = angle;
            if (state > 1)
            {
                blackwhipSearch.maxDistanceFilter = 200f;
                blackwhipSearch.maxAngleFilter = 360f;
            }



            blackwhipSearch.RefreshCandidates();
            blackwhipSearch.FilterOutGameObject(base.gameObject);



            List<HurtBox> target = blackwhipSearch.GetResults().ToList<HurtBox>();
            foreach (HurtBox singularTarget in target)
            {
                if (singularTarget.healthComponent.body && singularTarget.healthComponent)
                {
                    if (state == 1)
                    {
                        BlackwhipComponent blackwhipComponent = singularTarget.healthComponent.body.gameObject.GetComponent<BlackwhipComponent>();

                        if (singularTarget.healthComponent.body.characterMotor)
                        {
                            singularTarget.healthComponent.body.characterMotor.Motor.SetPositionAndRotation(base.GetAimRay().origin + Vector3.up * 15f,
                                                    Util.QuaternionSafeLookRotation(characterBody.characterDirection.forward), true);
                        }
                        else if (singularTarget.healthComponent.body.rigidbody)
                        {
                            singularTarget.healthComponent.body.rigidbody.MovePosition(base.GetAimRay().origin + Vector3.up * 15f);
                        }


                        if (blackwhipComponent)
                        {
                            blackwhipComponent.elapsedTime = 0f;

                            if (base.isAuthority) new BlackwhipImmobilizeRequest(singularTarget.healthComponent.body.masterObjectId, StaticValues.stlouisDamageCoefficient2 * damageStat, characterBody.masterObjectId).Send(NetworkDestination.Clients);

                        }
                        if (!blackwhipComponent)
                        {
                            blackwhipComponent = singularTarget.healthComponent.body.gameObject.AddComponent<BlackwhipComponent>();
                            blackwhipComponent.totalDuration = duration;
                            blackwhipComponent.dekucharbody = characterBody;

                            if (base.isAuthority) new BlackwhipImmobilizeRequest(singularTarget.healthComponent.body.masterObjectId, StaticValues.stlouisDamageCoefficient2 * damageStat, characterBody.masterObjectId).Send(NetworkDestination.Clients);
                            //new TakeDamageForceRequest(singularTarget.healthComponent.body.masterObjectId, blastPosition + Vector3.up * blastRadius, 3f, StaticValues.stlouisDamageCoefficient2 * damageStat, characterBody.masterObjectId).Send(NetworkDestination.Clients);

                        }
                    }
                    else if (state == 2)
                    {
                        BlackwhipComponent blackwhipComponent = singularTarget.healthComponent.body.gameObject.GetComponent<BlackwhipComponent>();
                        if (singularTarget.healthComponent.body.HasBuff(Buffs.blackwhipDebuff))
                        {
                            //new TakeDamageForceRequest(singularTarget.healthComponent.body.masterObjectId, (aimSphere.transform.position - singularTarget.healthComponent.body.corePosition).normalized, 50f, StaticValues.stlouisDamageCoefficient2 * damageStat, characterBody.masterObjectId).Send(NetworkDestination.Clients);
                        }
                        if (blackwhipComponent)
                        {
                            this.SetPosition(Vector3.Lerp(base.GetAimRay().origin + Vector3.up * 15f, aimSphere.transform.position, attackTimer / 0.2f), singularTarget.healthComponent.body);

                        }

                    }
                    else if (state == 3)
                    {


                        switch (level)
                        {
                            case 0:
                                break;
                            case 1:
                                break;
                            case 2:
                                BlackwhipComponent blackwhipComponent = singularTarget.healthComponent.body.gameObject.GetComponent<BlackwhipComponent>();

                                if (blackwhipComponent && blackwhipBlasts < StaticValues.stlouis2MaxBlasts)
                                {
                                    blackwhipBlasts++;
                                    blastAttack.position = singularTarget.healthComponent.body.corePosition;
                                    blastAttack.Fire();

                                    EffectData effectData = new EffectData
                                    {
                                        scale = blastRadius,
                                        origin = singularTarget.healthComponent.body.corePosition,
                                        rotation = Quaternion.LookRotation(characterDirection.forward),
                                    };
                                    EffectManager.SpawnEffect(DekuAssets.lightningNovaEffectPrefab, effectData, true);
                                }
                                break;

                        }

                    }

                }
            }
        }
        private void SetPosition(Vector3 newPosition, CharacterBody charBody)
        {
            if (charBody.characterMotor)
            {
                charBody.characterMotor.Motor.SetPositionAndRotation(newPosition, Quaternion.identity, true);
            }
            else if (charBody.rigidbody)
            {
                charBody.rigidbody.MovePosition(newPosition);
            }
        }
        public void ApplyComponent()
        {
            blastPosition = Vector3.Lerp(origin, final, 0.5f);

            search.teamMaskFilter = TeamMask.GetEnemyTeams(base.GetTeam());
            search.filterByLoS = false;
            search.searchOrigin = blastPosition;
            search.searchDirection = UnityEngine.Random.onUnitSphere;
            search.sortMode = BullseyeSearch.SortMode.Distance;
            search.maxDistanceFilter = (final - origin).magnitude / 1.9f;
            search.maxAngleFilter = 360f;


            search.RefreshCandidates();
            search.FilterOutGameObject(base.gameObject);



            List<HurtBox> target = search.GetResults().ToList<HurtBox>();
            foreach (HurtBox singularTarget in target)
            {
                if (singularTarget.healthComponent.body && singularTarget.healthComponent)
                {
                    int buffcount = singularTarget.healthComponent.body.GetBuffCount(Modules.Buffs.delayAttackDebuff.buffIndex);
                    if (NetworkServer.active)
                    {
                        singularTarget.healthComponent.body.ApplyBuff(Modules.Buffs.delayAttackDebuff.buffIndex, numberOfHits + buffcount);
                    }
                    ShootStyleKickComponent shootStyleKickComponent = singularTarget.healthComponent.body.gameObject.GetComponent<ShootStyleKickComponent>();

                    if (shootStyleKickComponent)
                    {
                        shootStyleKickComponent.numberOfHits += numberOfHits;
                        shootStyleKickComponent.timer = 0;
                    }
                    if (!shootStyleKickComponent)
                    {
                        float currentMovespeed = this.moveSpeedStat;
                        bool isSprinting = base.characterBody.isSprinting;
                        if (isSprinting)
                        {
                            currentMovespeed /= base.characterBody.sprintingSpeedMultiplier;
                        }
                        float basemovespeedMultiplier = (currentMovespeed / base.characterBody.baseMoveSpeed - 1f) * 0.67f;
                        float movespeedMultiplier = basemovespeedMultiplier + 1f;

                        shootStyleKickComponent = singularTarget.healthComponent.body.gameObject.AddComponent<ShootStyleKickComponent>();
                        shootStyleKickComponent.charbody = singularTarget.healthComponent.body;
                        shootStyleKickComponent.dekucharbody = characterBody;
                        shootStyleKickComponent.numberOfHits = numberOfHits;
                        //shootStyleKickComponent.damage = base.damageStat * Modules.StaticValues.stlouisDamageCoefficient3 * movespeedMultiplier;
                        float kickDamageCoefficient = StaticValues.stlouisDamageCoefficient3;
                        if (level == 2)
                        {
                            kickDamageCoefficient = amped ? StaticValues.stlouis3AmpDamageCoefficient : StaticValues.stlouis3MasteredDamageCoefficient;
                        }
                        shootStyleKickComponent.damage = base.damageStat * kickDamageCoefficient * movespeedMultiplier;
                    }



                }
            }
        }

        public override void Update()
        {
            base.Update();
            //indicator update
            switch (state)
            {
                case superState.SUPER1:
                    
                    break;
                case superState.SUPER2:
                    //UpdateAreaIndicator();
                    break;
                case superState.SUPER3:
                    
                    break;

            }
        }


        private void CreateBlinkEffect(Vector3 origin)
        {
            EffectData effectData = new EffectData();
            effectData.rotation = Util.QuaternionSafeLookRotation(characterBody.characterDirection.forward);
            effectData.origin = origin;
            EffectManager.SpawnEffect(EvisDash.blinkPrefab, effectData, false);
        }

        //whip lines from Deku's hand to everyone the amped slam pulls in, gone once they land
        private void AttachBlackwhipLines()
        {
            blackwhipSearch.teamMaskFilter = TeamMask.GetEnemyTeams(base.GetTeam());
            blackwhipSearch.filterByLoS = false;
            blackwhipSearch.searchOrigin = characterBody.corePosition;
            blackwhipSearch.searchDirection = Vector3.up;
            blackwhipSearch.sortMode = BullseyeSearch.SortMode.Distance;
            blackwhipSearch.maxDistanceFilter = StaticValues.superPullRange;
            blackwhipSearch.maxAngleFilter = 360f;
            blackwhipSearch.RefreshCandidates();
            blackwhipSearch.FilterOutGameObject(base.gameObject);

            foreach (HurtBox singularTarget in blackwhipSearch.GetResults())
            {
                if (singularTarget.healthComponent && singularTarget.healthComponent.body)
                {
                    BlackwhipComponent blackwhipComponent = singularTarget.healthComponent.body.gameObject.GetComponent<BlackwhipComponent>();
                    if (blackwhipComponent)
                    {
                        blackwhipComponent.elapsedTime = 0f;
                        blackwhipComponent.timer = 0f;
                    }
                    if (!blackwhipComponent)
                    {
                        blackwhipComponent = singularTarget.healthComponent.body.gameObject.AddComponent<BlackwhipComponent>();
                        blackwhipComponent.totalDuration = StaticValues.stlouis2PullTime + StaticValues.stlouis2PullHoldTime + StaticValues.stlouis2PullSlamTime;
                        blackwhipComponent.dekucharbody = characterBody;
                    }
                }
            }
        }

        private void StartChain(BlastAttack.Result result)
        {
            if (chainStarted || result.hitCount == 0) return;
            chainStarted = true;

            ChainBlastComponent chain = new GameObject("DekuChainBlast").AddComponent<ChainBlastComponent>();
            chain.teamIndex = base.GetTeam();
            chain.blastAttack = new BlastAttack
            {
                attacker = base.gameObject,
                inflictor = base.gameObject,
                teamIndex = blastAttack.teamIndex,
                radius = blastAttack.radius,
                baseDamage = blastAttack.baseDamage,
                baseForce = 0f,
                crit = blastAttack.crit,
                procCoefficient = StaticValues.stlouisChainProcCoefficient,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                attackerFiltering = AttackerFiltering.NeverHitSelf,
            };
            chain.lastPosition = blastAttack.position;
            foreach (BlastAttack.HitPoint hitPoint in result.hitPoints)
            {
                if (hitPoint.hurtBox && hitPoint.hurtBox.healthComponent)
                {
                    chain.MarkHit(hitPoint.hurtBox.healthComponent);
                }
            }
        }

        //the enemy kicked the least so far, then the closest
        private HurtBox FindBlitzTarget()
        {
            BullseyeSearch blitzSearch = new BullseyeSearch();
            blitzSearch.teamMaskFilter = TeamMask.GetEnemyTeams(base.GetTeam());
            blitzSearch.filterByLoS = false;
            blitzSearch.searchOrigin = characterBody.corePosition;
            blitzSearch.searchDirection = Vector3.up;
            blitzSearch.sortMode = BullseyeSearch.SortMode.Distance;
            blitzSearch.maxDistanceFilter = StaticValues.stlouis3BlitzRange;
            blitzSearch.maxAngleFilter = 360f;
            blitzSearch.RefreshCandidates();
            blitzSearch.FilterOutGameObject(base.gameObject);

            HurtBox best = null;
            int bestCount = int.MaxValue;
            foreach (HurtBox hurtBox in blitzSearch.GetResults())
            {
                if (!hurtBox.healthComponent || !hurtBox.healthComponent.alive || !hurtBox.healthComponent.body) continue;
                int count;
                blitzHits.TryGetValue(hurtBox.healthComponent, out count);
                if (count < bestCount)
                {
                    best = hurtBox;
                    bestCount = count;
                }
            }
            return best;
        }

        //Deku's body stays where it is so the camera can show the whole blitz, only the afterimages travel
        private void StartBlitz()
        {
            stlouis3 = stlouis3State.BLITZ;
            blitzKicksLeft = blitzKicksTotal;
            blitzTimer = 0f;
            SetBlitzHidden(true);
            dekucon.RLEG.Play();
            AkSoundEngine.PostEvent("ofasfx", this.gameObject);
            Util.PlaySound(EvisDash.endSoundString, base.gameObject);
            CreateBlinkEffect(Util.GetCorePosition(base.gameObject));

            if (base.isAuthority)
            {
                characterBody.ApplyBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex, 1, StaticValues.stlouis3BlitzInvincibleDuration);
            }

            base.cameraTargetParams.RemoveParamsOverride(camOverrideHandle, 0.2f);
            camOverrideHandle = base.cameraTargetParams.AddParamsOverride(new CameraParamsOverrideRequest
            {
                cameraParamsData = super3CameraParams,
                priority = 0,
            }, 0.2f);
        }

        private void BlitzUpdate()
        {
            blitzTimer += Time.fixedDeltaTime;

            //gearshift: every kick comes out faster than the last. Several can be due in one tick
            while (blitzKicksLeft > 0)
            {
                float progress = 1f - (float)blitzKicksLeft / blitzKicksTotal;
                float interval = Mathf.Lerp(StaticValues.stlouis3BlitzSlowestInterval, StaticValues.stlouis3BlitzFastestInterval, progress);
                if (blitzTimer < interval) return;
                blitzTimer -= interval;
                blitzKicksLeft--;

                if (base.isAuthority)
                {
                    HurtBox target = FindBlitzTarget();
                    if (!target)
                    {
                        blitzKicksLeft = 0;
                        break;
                    }
                    BlitzKick(target);
                }
                if (blitzKicksLeft == 0)
                {
                    blitzTimer = 0f;
                }
            }

            if (blitzTimer < StaticValues.stlouis3BlitzFinalPause) return;
            FinishBlitz();
        }

        private void BlitzKick(HurtBox target)
        {
            int count;
            blitzHits.TryGetValue(target.healthComponent, out count);
            blitzHits[target.healthComponent] = count + 1;

            Vector3 position = target.healthComponent.body.corePosition;
            Vector3 direction = UnityEngine.Random.onUnitSphere;

            blastAttack.position = position;
            blastAttack.radius = StaticValues.stlouis3BlitzKickRadius;
            blastAttack.baseDamage = StaticValues.stlouis3AmpDamageCoefficient * damageStat * blitzDamageMultiplier;
            blastAttack.procCoefficient = StaticValues.stlouis3BlitzProcCoefficient;
            blastAttack.crit = RollCrit();
            blastAttack.baseForce = 0f;
            blastAttack.damageType = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary);
            blastAttack.Fire();

            EffectData kickEffect = new EffectData
            {
                origin = position,
                scale = 1f,
                rotation = Util.QuaternionSafeLookRotation(direction),
            };
            EffectManager.SpawnEffect(EvisDash.blinkPrefab, kickEffect, true);
            EffectManager.SpawnEffect(DekuAssets.slashEffect, kickEffect, true);
            EffectManager.SpawnEffect(DekuAssets.dekuHitImpactEffect, kickEffect, true);
            AkSoundEngine.PostEvent("impactsfx", this.gameObject);
        }

        //one last kick lands on everyone in range at the same moment
        private void FinishBlitz()
        {
            stlouis3 = stlouis3State.BLITZEND;
            blitzTimer = 0f;
            SetBlitzHidden(false);
            PlayAnimation("FullBody, Override", "StLouis3End", "Attack.playbackRate", duration, 0.01f);
            AkSoundEngine.PostEvent("impactsfx", this.gameObject);

            if (!base.isAuthority) return;

            blastAttack.position = characterBody.corePosition;
            blastAttack.radius = StaticValues.stlouis3BlitzRange;
            blastAttack.baseDamage = StaticValues.stlouis3BlitzFinalDamageCoefficient * damageStat * blitzDamageMultiplier;
            blastAttack.procCoefficient = 1f;
            blastAttack.crit = RollCrit();
            BlastAttack.Result result = blastAttack.Fire();

            //BlastAttack.Result can hold many enemies, so only the first few get an effect
            for (int i = 0; i < Mathf.Min(result.hitCount, StaticValues.stlouis3BlitzFinalMaxEffects); i++)
            {
                EffectData finalEffect = new EffectData
                {
                    origin = result.hitPoints[i].hitPosition,
                    scale = StaticValues.stlouis3BlitzFinalEffectScale,
                    rotation = Quaternion.identity,
                };
                EffectManager.SpawnEffect(DekuAssets.mageLightningBombEffectPrefab, finalEffect, true);
                EffectManager.SpawnEffect(DekuAssets.sonicboomEffectPrefab, finalEffect, true);
            }
        }

        private void SetBlitzHidden(bool hidden)
        {
            if (blitzHidden == hidden) return;
            blitzHidden = hidden;
            if (this.characterModel)
            {
                this.characterModel.invisibilityCount += hidden ? 1 : -1;
            }
            if (this.hurtboxGroup)
            {
                this.hurtboxGroup.hurtBoxesDeactivatorCounter += hidden ? 1 : -1;
            }
        }

        public override void OnExit()
        {
            base.OnExit();
            SetBlitzHidden(false);

            characterBody.ApplyBuff(RoR2Content.Buffs.HiddenInvincibility.buffIndex, 0);
            if (aimSphere)
            {
                this.aimSphere.SetActive(false);
                EntityState.Destroy(this.aimSphere);

            }
            base.characterBody.characterMotor.useGravity = true;
            base.characterBody.inputBank.enabled = true;
            if (this.characterModel)
            {
                //this.characterModel.invisibilityCount--;
                //this.characterModel.visibility = VisibilityLevel.Visible;
            }

            if (dekucon.WINDTRAIL.isPlaying)
            {
                dekucon.WINDTRAIL.Stop();
            }

            base.cameraTargetParams.RemoveParamsOverride(camOverrideHandle, 1f);

            switch (state)
            {
                case superState.SUPER1:
                    break;
                case superState.SUPER2:
                    break;
                case superState.SUPER3:

                    base.characterMotor.mass = this.previousMass;
                    base.characterMotor.useGravity = true;
                    base.characterMotor.velocity = Vector3.zero;

                    base.characterMotor.disableAirControlUntilCollision = false;
                    base.characterMotor.velocity.y = 0;

                    break;
            }

            //switch(level)
            //{
            //    case 0:
            //        break;
            //    case 1:
            //        break;
            //    case 2:
            //        break;
            //}
            //if (base.cameraTargetParams) base.cameraTargetParams.fovOverride = -1f;
        }
        public override InterruptPriority GetMinimumInterruptPriority()
		{
			return InterruptPriority.Death;
		}
	}
}