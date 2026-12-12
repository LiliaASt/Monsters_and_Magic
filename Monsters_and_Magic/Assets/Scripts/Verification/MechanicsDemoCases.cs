#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator CreateCase(MechanicsScenario item) => item switch
        {
            MechanicsScenario.Missile => Missile(),
            MechanicsScenario.Fireball => Fireball(),
            MechanicsScenario.FrostProjectile => FrostProjectile(),
            MechanicsScenario.Lightning => Lightning(),
            MechanicsScenario.Nova => Nova(),
            MechanicsScenario.Elf => Elf(),
            MechanicsScenario.Enemies => Enemies(),
            MechanicsScenario.Spider => Spider(),
            MechanicsScenario.SpiderBrood => SpiderBrood(),
            MechanicsScenario.AlliedBrood => AlliedBrood(),
            MechanicsScenario.SpiderDeaths => SpiderDeaths(),
            MechanicsScenario.SpiderFoxCombo => SpiderFoxCombo(),
            MechanicsScenario.Rewards => Rewards(),
            MechanicsScenario.Hub => Hub(),
            MechanicsScenario.WingedMage => WingedMage(),
            MechanicsScenario.PlayableSpiderMother => PlayableSpiderMother(),
            MechanicsScenario.AllAbilitiesHero => AllAbilitiesHero(),
            MechanicsScenario.GeneralUpgrades => GeneralUpgrades(),
            MechanicsScenario.BuildTalents => BuildTalents(),
            MechanicsScenario.XpDrops => XpDrops(),
            MechanicsScenario.TimedWaves => TimedWaves(),
            MechanicsScenario.HeroElfShowcase => ShowcaseHeroSkills(ElfAsset),
            MechanicsScenario.HeroMageShowcase => ShowcaseHeroSkills(MageAsset),
            MechanicsScenario.HeroSpiderShowcase => ShowcaseHeroSkills(SpiderMotherAsset),
            MechanicsScenario.SynergyShieldCounter => ShowcaseSynergy(TalentEffect.ShieldCounter),
            MechanicsScenario.SynergyGuardSpin => ShowcaseSynergy(TalentEffect.OrbitalGuardSpin),
            MechanicsScenario.SynergyFrostLightning => ShowcaseSynergy(TalentEffect.ChainOnSlowed),
            MechanicsScenario.SynergyFrostFireball => ShowcaseSynergy(TalentEffect.ExplosionAgainstSlowed),
            MechanicsScenario.SynergyBroodWeb => ShowcaseSynergy(TalentEffect.BroodPreferImmobilized),
            MechanicsScenario.SynergyWebBite => ShowcaseSynergy(TalentEffect.BiteAgainstImmobilized),
            MechanicsScenario.MonsterShaman => ShowcaseShaman(),
            MechanicsScenario.MonsterBrood => ShowcaseEnemyBrood(),
            MechanicsScenario.MonsterSpiderFox => ShowcaseSpiderAndFox(),
            MechanicsScenario.MonsterOgreFire => ShowcaseOgreAndFire(),
            MechanicsScenario.HatchlingGrowth => VerifyHatchlingGrowth(),
            MechanicsScenario.WebBuild => VerifyWebBuild(),
            MechanicsScenario.ProgressionThirty => ProgressionThirty(),
            MechanicsScenario.Branching => Branching(),
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };

        private IEnumerator Missile()
        {
            yield return EnterBattle(MageAsset, keepWaves: true);
            VerifySceneScalers();
            VerifyHudAcrossPhoneSizes();
            var camera = Camera.main;
            var follow = camera.GetComponent<CameraFollow>();
            Require(Mathf.Approximately(camera.orthographicSize, follow.SizeForAspect(camera.aspect)) &&
                follow.SizeForAspect(9f / 19f) > follow.SizeForAspect(19f / 9f) &&
                follow.SizeForAspect(9f / 19f) < 8f && follow.SizeForAspect(19f / 9f) >= 7f,
                "The actual camera reads slightly closer and preserves extra ground on narrow screens");
            var missile = Attack("Hero1_MagicMissile");
            var visual = hero.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Require(hero.Hero.Config.displayName == "Маг" && HasFrame(visual, "idle"),
                "The wizard replacement uses its authored idle sprite in the Game scene");
            Require(run.StartingAttacks.Count == 1 && run.StartingAttacks[0].Definition == missile,
                "The wizard starts with Magic Missile");
            Require(manager.Waves.CurrentWave.Number == 1 && manager.Waves.CurrentWave.SurviveByTime &&
                Mathf.Approximately(manager.Waves.CurrentWave.Duration, 60f),
                "The authored first wave uses a one-minute countdown");
            yield return Until(() => FindFirstObjectByType<EnemyActor>() != null, "The first wave spawns real enemies");
            float? timeLeft = manager.Waves.RemainingWaveTime;
            int? waves = manager.Waves.RemainingWaves;
            EnemyActor openingEnemy = FindFirstObjectByType<EnemyActor>();
            new AttackImpact(null).Apply(openingEnemy.Health, openingEnemy.Health.Current);
            Require(run.Kills == 1 && manager.Waves.RemainingWaveTime == timeLeft && manager.Waves.RemainingWaves == waves,
                "A real kill leaves the wave clock and the wave count alone");
            yield return ClearArena();
            var body = hero.GetComponent<Rigidbody2D>();
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;
            yield return Until(() => HasFrame(visual, "idle") && run.StartingAttacks[0].CooldownRemainingRatio == 0f,
                "The wizard finishes the opening cast");
            movement.Publish(Vector2.right);
            yield return Until(() => visual.sprite != null && visual.sprite.name.StartsWith("run_lower_2", StringComparison.Ordinal),
                "Mobile movement plays the same leg layer well into the running stride");
            Require(ActiveHeroLayer("run_upper") != null, "The running torso is already on its own layer");
            int previousStep = 2;
            float previousSampleTime = Time.time;
            EnemyActor target = Dummy(new Vector2(-2.6f, 2.4f));
            yield return Until(() => TrackStride() && ActiveHeroLayer("cast_upper") != null,
                "A cast behind the wizard combines the staff swing with a separate run layer");
            var legs = ActiveHeroLayer("run_lower");
            var initialStep = legs.sprite;
            Require(visual.transform.localScale.x > 0f && body.linearVelocity.x > 0f && FindFirstObjectByType<Projectile>() == null,
                "The wizard still faces and moves right while preparing a shot aimed to the left");

            RigidbodyConstraints2D constraints = body.constraints;
            try
            {
                body.constraints |= RigidbodyConstraints2D.FreezePosition;
                body.linearVelocity = Vector2.zero;
                yield return null;
                Require(TrackStride() && hero.IsLocomotionRequested && ActiveHeroLayer("cast_upper") != null,
                    "A brief physics stop keeps the stride and cast layers running with movement input still held");
            }
            finally
            {
                body.constraints = constraints;
            }

            yield return Until(() => TrackStride() && ActiveHeroLayer("cast_upper") != null && legs.sprite != initialStep,
                "The leg frames keep stepping with the staff swing visible");
            yield return Until(() => TrackStride() && FindFirstObjectByType<Projectile>() != null,
                "Magic Missile launches at the staff release");
            var projectile = FindFirstObjectByType<Projectile>();
            var definition = (ProjectileAttackDefinition)missile;
            var flight = projectile.transform.Find(definition.flightEffect.name + "(Clone)");
            var upperBody = ActiveHeroLayer("cast_upper");
            Require(upperBody != null && upperBody.sortingOrder < legs.sortingOrder,
                "The staff layer is visible at release and drawn behind the running legs");
            Vector3 socket = upperBody.transform.TransformPoint(hero.Hero.Config.animationProfile.runningSpellReleaseOffset);
            Require(legs.enabled && body.linearVelocity.x > 0f &&
                visual.transform.localScale.x > 0f &&
                Vector3.Distance(flight.position, socket) < .5f &&
                Mathf.Abs(projectile.transform.position.z - hero.transform.position.z) < .05f &&
                Mathf.Abs(flight.position.z - projectile.transform.position.z) > .25f,
                "The visible missile leaves the raised staff while its ground collider follows the combat path");
            yield return Until(() => TrackStride() && ActiveHeroLayer("run_upper") != null,
                "The running torso returns while the same leg layer advances without a restart");
            yield return Until(() => target.Health.Current < target.Health.Max, "The projectile hits and removes target health");
            var exposure = new MaterialPropertyBlock();
            visual.GetPropertyBlock(exposure);
            Require(exposure.GetVector("_Color").x > 1f && visual.sharedMaterial.HasProperty("_CreaseStrength") &&
                visual.sharedMaterial.GetFloat("_CreaseStrength") > 0f,
                "The wizard uses local crease shadows and retains the brighter artwork exposure");
            VerifyEnemyHealthBar(target);
            Require(run.StartingAttacks[0].CooldownRemainingRatio > 0f, "The base attack cooldown starts after cast");
            var shade = FindFirstObjectByType<TakenUpgradeGrid>().transform
                .GetComponent<ScrollRect>().content.GetChild(0).GetComponentInChildren<Image>().transform.Find("Cooldown").GetComponent<Image>();
            yield return Until(() => shade.fillAmount > 0f && Mathf.Approximately(shade.fillAmount, run.StartingAttacks[0].CooldownRemainingRatio),
                "The actual HUD radial shade follows the live base attack cooldown");
            movement.Publish(Vector2.zero);

            hero.Health.TakeDamage(hero.Health.Current);
            Require(run.State == RunState.Lost && Time.timeScale == 0f && HasFrame(visual, "death") &&
                FindFirstObjectByType<EndScreenView>() == null, "Lethal damage immediately stops combat and starts the wizard's fall");
            yield return Until(() => FindFirstObjectByType<EndScreenView>() != null,
                "The wizard's defeat screen appears after the fall finishes");
            Require(visual.sprite.name.StartsWith("death_11", StringComparison.Ordinal), "The last fall sprite is visible at the result screen");
            yield return VerifyRapidMageCasts();
            yield return VerifyDistantGuidedMissile();

            bool TrackStride()
            {
                string spriteName = visual.sprite != null ? visual.sprite.name.Split('(')[0] : string.Empty;
                const string prefix = "run_lower_";
                if (!visual.enabled || !spriteName.StartsWith(prefix, StringComparison.Ordinal) ||
                    !int.TryParse(spriteName[prefix.Length..], out int step))
                    throw new InvalidOperationException("Running must keep the authored lower layer. Displayed " + spriteName);

                int count = hero.Hero.Config.animationProfile.runningCastWaists.Length;
                int steps = (step - previousStep + count) % count;
                float elapsed = Time.time - previousSampleTime;
                if (steps > Mathf.CeilToInt(elapsed * hero.Hero.RunFps + .001f))
                    throw new InvalidOperationException($"The stride jumped from {previousStep} to {step} in {elapsed:F3}s.");

                previousStep = step;
                previousSampleTime = Time.time;
                return true;
            }
        }

        private IEnumerator VerifyRapidMageCasts()
        {
            Time.timeScale = 1f;
            yield return EnterBattle(MageAsset);
            var missile = (ProjectileAttackDefinition)Attack("Hero1_MagicMissile");
            var fireball = (ProjectileAttackDefinition)Attack("Hero1_Fireball");
            var lightning = (ChainLightningAttackDefinition)Attack("Hero1_ChainLightning");
            Require(run.AddAttack(fireball) && run.AddAttack(lightning), "The mage equips both secondary spells");
            run.FindAttack(missile).SetAttackSpeedMultiplier(16f);
            Dummy(Vector2.up * 3.8f);

            var missiles = new HashSet<int>();
            string missileName = missile.prefab.name + "(Clone)";
            string fireballName = fireball.prefab.name + "(Clone)";
            string lightningName = lightning.arcPrefab.name + "(Clone)";
            bool fireballReleased = false;
            bool lightningReleased = false;
            float end = Time.fixedTime + 1.55f;
            var fixedStep = new WaitForFixedUpdate();
            while (Time.fixedTime < end)
            {
                yield return fixedStep;
                foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                {
                    if (projectile.name == missileName)
                        missiles.Add(projectile.GetInstanceID());
                    if (projectile.name == fireballName)
                        fireballReleased = true;
                }

                lightningReleased |= GameObject.Find(lightningName) != null;
            }

            Require(missiles.Count >= 9 && fireballReleased && lightningReleased,
                $"Rapid base attacks release at speed and share cast time ({missiles.Count} missiles, fireball {fireballReleased}, lightning {lightningReleased})");
        }

        private static bool HasFrame(SpriteRenderer visual, string clip) =>
            visual.sprite != null && visual.sprite.name.StartsWith(clip + "_", StringComparison.Ordinal);

        private SpriteRenderer ActiveHeroLayer(string clip) => hero.GetComponentsInChildren<SpriteRenderer>()
            .FirstOrDefault(renderer => renderer.enabled && HasFrame(renderer, clip));

        private static void VerifySceneScalers()
        {
            Canvas.ForceUpdateCanvases();
            var scene = SceneManager.GetActiveScene();
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(canvas => canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace && canvas.gameObject.scene == scene)
                .ToArray();
            Require(canvases.Length > 0, "The actual scene has a screen-space canvas in " + scene.name);
            foreach (Canvas canvas in canvases)
                Require(canvas.GetComponent<CanvasScaler>() is ResponsiveCanvasScaler scaler &&
                    scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                    scaler.referenceResolution == ResponsiveCanvasScaler.ReferenceSize &&
                    canvas.GetComponentInChildren<ScreenSafeArea>(true) != null,
                    canvas.name + " uses the shared safe-area scale in " + scene.name);
        }

        private static void VerifyHudAcrossPhoneSizes()
        {
            var safe = (RectTransform)FindFirstObjectByType<HUDView>().transform.Find("Safe HUD");
            var status = (RectTransform)safe.Find("Hero status");
            var objective = (RectTransform)safe.Find("Stage objective");
            var pause = (RectTransform)safe.Find("Pause");
            Vector2 previousMin = safe.anchorMin;
            Vector2 previousMax = safe.anchorMax;
            Vector2 previousOffsetMin = safe.offsetMin;
            Vector2 previousOffsetMax = safe.offsetMax;
            try
            {
                safe.anchorMin = safe.anchorMax = Vector2.one * .5f;
                safe.anchoredPosition = Vector2.zero;
                foreach (Vector2 available in new Vector2[] { new(684, 1410), new(1410, 684), new(930, 1240), new(2048, 820) })
                {
                    float scale = ResponsiveCanvasScaler.ScaleForSafeArea(available);
                    safe.sizeDelta = available / scale;
                    Rect health = RectIn(status, safe);
                    Rect goal = RectIn(objective, safe);
                    Rect pauseButton = RectIn(pause, safe);
                    float clearWidth = goal.xMin - health.xMax;
                    Require(clearWidth >= safe.rect.width * .49f && health.height <= safe.rect.height * .075f &&
                        goal.height <= safe.rect.height * .1f && pauseButton.width <= safe.rect.width * .14f &&
                        safe.rect.Contains(health.min) && safe.rect.Contains(health.max) &&
                        safe.rect.Contains(goal.min) && safe.rect.Contains(goal.max) &&
                        safe.rect.Contains(pauseButton.min) && safe.rect.Contains(pauseButton.max) &&
                        health.xMax < goal.xMin && Mathf.Abs(health.center.y - goal.center.y) < .5f &&
                        Mathf.Abs(pauseButton.center.x - safe.rect.center.x) < .5f,
                        "The compact HUD leaves the center clear within an available phone area of " + available);
                }
            }
            finally
            {
                safe.anchorMin = previousMin;
                safe.anchorMax = previousMax;
                safe.offsetMin = previousOffsetMin;
                safe.offsetMax = previousOffsetMax;
            }
        }

        private static Rect RectIn(RectTransform item, RectTransform frame)
        {
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            Vector2 min = frame.InverseTransformPoint(corners[0]);
            Vector2 max = frame.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static Rect VerifyBackButton(Button button)
        {
            var safe = (RectTransform)button.GetComponentInParent<ScreenSafeArea>().transform;
            Rect hitArea = RectIn((RectTransform)button.transform, safe);
            float bottomInset = hitArea.yMin - safe.rect.yMin;
            Require(button.isActiveAndEnabled && safe.rect.Contains(hitArea.min) && safe.rect.Contains(hitArea.max) &&
                Mathf.Abs(hitArea.center.x - safe.rect.center.x) < .5f && bottomInset > 0f && bottomInset < safe.rect.height * .08f,
                "The actual return button fits at the bottom center of " + button.gameObject.scene.name);
            return hitArea;
        }

        private static bool SameButtonBounds(Rect first, Rect second) =>
            Vector2.Distance(first.min, second.min) < .5f && Vector2.Distance(first.max, second.max) < .5f;

        private static void VerifyTavernPreview(Button backButton)
        {
            Canvas.ForceUpdateCanvases();
            var safe = (RectTransform)backButton.GetComponentInParent<ScreenSafeArea>().transform;
            Rect portraits = RectIn((RectTransform)safe.Find("Hero portraits"), safe);
            Rect details = RectIn((RectTransform)safe.Find("Hero details"), safe);
            Rect back = RectIn((RectTransform)backButton.transform, safe);
            Require(safe.rect.Contains(portraits.min) && safe.rect.Contains(portraits.max) &&
                safe.rect.Contains(details.min) && safe.rect.Contains(details.max) &&
                portraits.xMax < details.xMin && !portraits.Overlaps(back) && !details.Overlaps(back),
                "The Tavern panels fit inside the safe area with a clear middle and footer");

            var view = FindFirstObjectByType<TavernPreviewView>();
            Bounds idle = view.GetComponent<HeroAnimationPresenter>().GetIdleVisualBounds();
            Camera camera = Camera.main;
            Vector3 screenMin = camera.WorldToScreenPoint(view.transform.TransformPoint(idle.min));
            Vector3 screenMax = camera.WorldToScreenPoint(view.transform.TransformPoint(idle.max));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screenMin, null, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screenMax, null, out Vector2 max);
            var silhouette = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            Require(silhouette.width > 0f && silhouette.height > 0f &&
                Mathf.Abs(silhouette.center.x - safe.rect.center.x) < 1f &&
                !silhouette.Overlaps(portraits) && !silhouette.Overlaps(details) && !silhouette.Overlaps(back),
                "The Tavern centers the hero's idle silhouette in the safe area clear of panels and the return button");
        }

        private static void VerifyEnemyHealthBar(EnemyActor enemy)
        {
            var bar = enemy.GetComponentInChildren<WorldHealthBarView>(true);
            var fill = bar.transform.Find("Background/Fill").GetComponent<Image>();
            var trail = bar.transform.Find("Background/Damage trail").GetComponent<Image>();
            var canvas = bar.GetComponent<Canvas>();
            Require(Mathf.Approximately(fill.fillAmount, enemy.Health.Current / enemy.Health.Max) &&
                fill.fillAmount < trail.fillAmount && bar.GetComponent<CanvasGroup>().alpha > 0f && canvas.overrideSorting,
                "A live enemy uses the shared foreground health bar with an immediate fill and a delayed damage trail");
        }

        private void VerifyHeroDamagePresentation()
        {
            var burst = GameObject.Find("HeroDamage(Clone)");
            Require(burst != null && hero.GetComponentInChildren<WorldHealthBarController>(true) == null &&
                SceneManager.GetActiveScene().GetRootGameObjects().All(root => root.GetComponent<WorldHealthBarController>() == null),
                "A hit plays the hero damage effect while health stays in the HUD below the safe canvas");
            var particles = burst.GetComponentsInChildren<ParticleSystem>();
            Require(particles.Length == 2 && particles.All(system =>
            {
                Color tint = system.colorOverLifetime.color.Evaluate(.35f);
                return system.main.useUnscaledTime && tint.r > tint.g && tint.r > tint.b;
            }), "The hit uses the two red particle layers from the enemy burst");
            float health = hero.Health.Current;
            hero.Health.TakeDamage(1f);
            Require(hero.Health.Current == health && FindObjectsByType<VfxEffect>(FindObjectsSortMode.None)
                .Count(effect => effect.gameObject.name == "HeroDamage(Clone)") == 1,
                "Protected damage produces no extra hit burst");
        }

        private IEnumerator Fireball()
        {
            var spell = (ProjectileAttackDefinition)DeterministicStatus(Attack("Hero1_Fireball"));
            yield return EnterBattle(MageAsset, spell);
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;
            var visual = hero.transform.Find("Visual").GetComponent<SpriteRenderer>();
            movement.Publish(Vector2.left);
            yield return Until(() => visual.transform.localScale.x < 0f, "Movement turns the wizard to the left");
            movement.Publish(Vector2.zero);
            yield return Until(() => HasFrame(visual, "idle"), "The wizard holds the last facing after stopping");
            Vector2 targetOffset = new(2f, 3f);
            EnemyActor target = Dummy(targetOffset);
            yield return Until(() => FindFirstObjectByType<Projectile>() != null, "Fireball launches its real projectile");
            var projectile = FindFirstObjectByType<Projectile>();
            var flight = projectile.transform.Find(spell.flightEffect.name + "(Clone)");
            Vector3 socket = visual.transform.TransformPoint(hero.Hero.Config.animationProfile.spellReleaseOffset);
            Require(visual.transform.localScale.x < 0f && HasFrame(visual, "cast") && Vector3.Distance(flight.position, socket) < .5f,
                "A standing cast uses the full pose and keeps the mirrored staff when firing to the right");
            EnemyActor distant = Dummy(targetOffset * 2f);
            yield return Until(() => target.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.DamageOverTime),
                "The first impact explodes and applies Burning to the live enemy");
            float afterImpact = target.Health.Current;
            Require(Mathf.Approximately(target.Health.Max - afterImpact, run.FindAttack(spell).Stats.damage),
                "Fireball deals a single blast hit before Burning ticks");
            yield return Until(() => projectile == null, "The projectile stops at the first impact", .35f);
            Require(distant.Health.Current == distant.Health.Max && distant.Health.Statuses.Active.Count == 0,
                "An enemy behind the impact and outside the blast takes no trail damage or Burning");
            yield return Until(() => target.Health.Current < afterImpact, "Burning lowers enemy health again on a later tick", 1.5f);
        }

        private IEnumerator Lightning()
        {
            var spell = (ChainLightningAttackDefinition)DeterministicStatus(Attack("Hero1_ChainLightning"), stun: true);
            yield return EnterBattle(MageAsset, spell);
            Vector2[] positions = { new(.4f, 2f), new(.4f, 5.4f), new(-2.2f, 5.4f) };
            EnemyActor[] targets = positions.Select(Dummy).ToArray();
            Require(positions[1].magnitude > spell.GetStats(1).range &&
                Vector2.Distance(positions[0], positions[2]) > spell.chainRadius,
                "The final live target is beyond both direct cast reach and the first target's jump radius");
            yield return Until(() => targets.All(target => target.Health.Current < target.Health.Max),
                "One actual Lightning cast damages its direct target and two successive jump targets");
            var arcs = FindObjectsByType<LightningArcAnimator>(FindObjectsSortMode.None);
            Vector3 socket = hero.transform.Find("Visual").TransformPoint(hero.Hero.Config.animationProfile.spellReleaseOffset);
            Require(arcs.Length == 3 && arcs.Any(arc => Vector3.Distance(arc.transform.position, socket) < .25f) &&
                targets.All(target => Mathf.Approximately(target.Health.Max - target.Health.Current, spell.GetStats(1).damage)),
                "The first arc starts from the staff and connects a single damage event to each distinct enemy");
            yield return Until(() => targets.All(target => target.Health.Statuses.IsStunned), "Shock ticks create an actual stun on each enemy");
        }

        private IEnumerator FrostProjectile()
        {
            var missile = (ProjectileAttackDefinition)Attack("Hero1_MagicMissile");
            var nova = (NovaAttackDefinition)Attack("Hero1_Nova");
            var frost = Copy(missile);
            var sharedProjectile = Load<GameObject>("Assets/Prefabs/Combat/ProjectileBase.prefab").GetComponent<Projectile>();
            frost.prefab = sharedProjectile;
            frost.aim = ProjectileAim.Predictive;
            frost.hitEffect = nova.groundEffect;
            var serialized = new SerializedObject(frost);
            serialized.FindProperty("statusOnHit").objectReferenceValue = nova.StatusOnHit;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            yield return EnterBattle(MageAsset, frost);
            EnemyActor target = Dummy(Vector2.up * 2.8f);
            Require(run.StartingAttacks.Single().Definition == frost && frost.prefab == sharedProjectile &&
                frost.flightEffect == missile.flightEffect && frost.StatusOnHit == nova.StatusOnHit,
                "The frost projectile equips an ordinary definition using the common prefab and existing spell assets");
            yield return Until(() => target.Health.Statuses.MovementSpeedMultiplier < 1f,
                "The configured projectile flies, hits and applies the same Frostbite as Nova");
            Require(Mathf.Approximately(target.Health.Max - target.Health.Current, frost.GetStats(1).damage) &&
                FindObjectsByType<VfxEffect>(FindObjectsSortMode.None).Any(effect => effect.name == nova.groundEffect.name + "(Clone)"),
                "The projectile deals the configured damage and plays the reused effect at impact");
            yield return Observe();
        }

        private IEnumerator Nova()
        {
            var spell = (NovaAttackDefinition)Attack("Hero1_Nova");
            yield return EnterBattle(MageAsset, spell);
            EnemyActor first = Dummy(new Vector2(-1.25f, .35f));
            EnemyActor second = Dummy(new Vector2(1.25f, .35f));
            EnemyActor outside = Dummy(Vector2.down * (spell.radius + 1f));
            var extraHurtbox = new GameObject("Additional hurtbox");
            extraHurtbox.transform.SetParent(first.Origin, false);
            extraHurtbox.AddComponent<CircleCollider2D>().isTrigger = true;
            Physics2D.SyncTransforms();
            yield return Until(() => first.Health.Current < first.Health.Max && second.Health.Current < second.Health.Max,
                "Nova hits two enemies around its caster in one cast");
            Require(Mathf.Approximately(first.Health.Max - first.Health.Current, spell.GetStats(1).damage),
                "An area attack deals one hit to an enemy with multiple colliders");
            Require(outside.Health.Current == outside.Health.Max && first.Health.Statuses.MovementSpeedMultiplier < 1f &&
                second.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.MovementSlow),
                "An enemy outside the radius is unaffected and both hits apply Frostbite");
            Require(FindObjectsByType<VfxEffect>(FindObjectsSortMode.None).Count(effect => effect.name == spell.groundEffect.name + "(Clone)") == 3,
                "Nova creates the authored ground effect at the caster and each hit enemy");
            hero.enabled = false;
            yield return Until(() => first.Health.Statuses.MovementSpeedMultiplier == 1f && second.Health.Statuses.MovementSpeedMultiplier == 1f,
                "The actual status clock expires Frostbite and restores normal movement", 4f);
            hero.enabled = true;

        }

        private IEnumerator Elf()
        {
            yield return EnterBattle(ElfAsset);
            var slash = Attack("Elf_SwordSlash");
            var blades = Attack("Elf_OrbitalSwords");
            var shield = Attack("Elf_Shield");
            Require(run.StartingAttacks.Count == 1 && run.StartingAttacks[0].Definition == slash &&
                run.FindAttack(blades) == null && run.FindAttack(shield) == null,
                "Elf starts with the sword and earns blades and shield as separate upgrades");
            float slashReach = slash.GetStats(1).range;
            EnemyActor target = Dummy(Vector2.up * (slashReach - .25f));
            EnemyActor outside = Dummy(Vector2.up * (slashReach + .15f));
            yield return Until(() => target.Health.Current < target.Health.Max, "The real Elf sword wounds an in-range enemy");
            var sword = (SlashAttackDefinition)slash;
            SwordSlashVisual visual = FindFirstObjectByType<SwordSlashVisual>();
            Require(visual != null && Vector2.Dot(visual.transform.right, Vector2.up) > .99f &&
                Vector3.Distance(visual.transform.position, hero.Origin.position) < .02f &&
                Mathf.Approximately(visual.Reach, slashReach) &&
                Mathf.Approximately(visual.Extent, sword.arcDegrees) &&
                outside.Health.Current == outside.Health.Max,
                "The slash is centered on the hero and points to the hit with the same radius as combat");
            MeshRenderer slashRenderer = visual.GetComponent<MeshRenderer>();
            Mesh trail = visual.GetComponent<MeshFilter>().sharedMesh;
            Transform blade = visual.transform.Find("Strike blade");
            var orbitModel = Load<GameObject>("Assets/Prefabs/World/OrbitalSword.prefab");
            MeshFilter orbitMesh = orbitModel.GetComponent<MeshFilter>();
            Require(slashRenderer.sharedMaterial.shader.name == SwordSlashVisual.ShaderName &&
                !ShaderUtil.ShaderHasError(slashRenderer.sharedMaterial.shader) &&
                trail.vertexCount > 4 && trail.bounds.center.sqrMagnitude < .0001f &&
                blade != null && blade.GetComponent<MeshFilter>().sharedMesh == orbitMesh.sharedMesh &&
                blade.GetComponent<MeshRenderer>().sharedMaterials.SequenceEqual(orbitModel.GetComponent<MeshRenderer>().sharedMaterials),
                "The slash uses the orbital sword model and materials and draws a centered trail mesh");
            yield return Until(() => trail.vertices.Any(vertex => vertex.sqrMagnitude > .001f),
                "The blade's tip motion writes the actual trail geometry");
            yield return ClearArena();
            yield return VerifyMeleeHurtbox();
            CultureInfo cardCulture = CultureInfo.GetCultureInfo("ru-RU");
            AttackStats slashRank = run.GetEffectiveStats(slash, 2);
            yield return Choose(slash, string.Format(cardCulture, "Урон {0:0.##}\nОткат {1:0.##} с",
                slashRank.damage, slashRank.cooldown), "Ранг 2");
            Require(run.FindAttack(slash).Rank == 2 && run.Attacks.Count == 1, "A real rank-up improves the existing sword without adding a slot");
            AttackStats bladeRank = run.GetEffectiveStats(blades, 1);
            yield return Choose(blades, string.Format(cardCulture, "Урон касанием {0:0.##}\nИнтервал {1:0.##} с",
                bladeRank.damage, bladeRank.cooldown), "Новое");
            yield return Until(() => hero.transform.Find("Orbitals (elf_orbital_swords)") != null, "Selecting blades creates the live orbital ring");
            var ring = hero.transform.Find("Orbitals (elf_orbital_swords)");
            var sprite = hero.transform.Find("Visual").GetComponent<SpriteRenderer>();
            yield return new WaitForSecondsRealtime(.18f);
            float center = Camera.main.WorldToViewportPoint(ring.position).y;
            Require(ring.childCount == 3 && ring.Cast<Transform>().All(blade =>
            {
                float height = Camera.main.WorldToViewportPoint(blade.position).y - center;
                return Vector3.Dot(blade.forward, Vector3.forward) > .999f &&
                    Mathf.Approximately(blade.position.z, ring.position.z) &&
                    blade.GetComponentsInChildren<Renderer>().All(renderer => !renderer.forceRenderingOff &&
                    renderer.sortingLayerID == sprite.sortingLayerID && (Mathf.Abs(height) < .001f ||
                        (height > 0f ? renderer.sortingOrder < sprite.sortingOrder : renderer.sortingOrder > sprite.sortingOrder)));
            }), "Three ground-aligned blades and sparks orbit and sort behind or in front of the Elf sprite");
            yield return VerifyOrbitalContacts((OrbitalAttackDefinition)blades, bladeRank);
            AttackStats shieldRank = run.GetEffectiveStats(shield, 1);
            yield return Choose(shield, string.Format(cardCulture, "Блокирует 1 удар\nОткат {0:0.##} с",
                shieldRank.cooldown), "Новое");
            var armor = run.FindAttack(shield);
            yield return Until(() => Armed(), "Choosing shield equips a positive damage shield immediately");
            Require(hero.GetComponentsInChildren<Transform>().Any(node => node.name == "AbsorptionShield(Clone)"),
                "The actual bubble appears while the shield is armed");
            yield return Observe();
            float initial = hero.Health.Current;
            var hit = new AttackImpact(null);
            hit.Apply(hero.Health, 7f);
            Require(hero.Health.Current == initial && !Armed() && armor.CooldownRemainingRatio == 1f,
                "The first positive hit is fully absorbed and starts the shield cooldown");
            float firstDamage = 4f / (1f + hero.Health.Armor);
            Require(hit.Apply(hero.Health, 4f) && Mathf.Approximately(hero.Health.Current, initial - firstDamage) &&
                hero.Health.HitProtectionRemaining > 0f, "The first unshielded hit removes health and starts hit protection");
            Require(!hit.Apply(hero.Health, 6f) && Mathf.Approximately(hero.Health.Current, initial - firstDamage),
                "An immediate second hit neither wounds the hero nor restarts hit protection");
            var hud = FindFirstObjectByType<HUDView>();
            Click(hud.transform.Find("Safe HUD/Pause").GetComponent<Button>());
            float paused = armor.CooldownRemainingRatio;
            float pausedProtection = hero.Health.HitProtectionRemaining;
            yield return new WaitForSecondsRealtime(.26f);
            Require(Time.timeScale == 0f && armor.CooldownRemainingRatio == paused &&
                hero.Health.HitProtectionRemaining == pausedProtection,
                "Actual Pause holds both shield recharge and post-hit protection");
            Click(hud.transform.Find("Safe HUD/Pause menu/Pause panel/Continue").GetComponent<Button>());
            yield return Until(() => Time.timeScale == 1f, "Continue resumes the elapsed clock");
            yield return Until(() => hero.Health.HitProtectionRemaining == 0f, "Hit protection expires in scaled gameplay time");
            float beforeLaterHit = hero.Health.Current;
            float laterDamage = 2f / (1f + hero.Health.Armor);
            Require(hit.Apply(hero.Health, 2f) && Mathf.Approximately(hero.Health.Current, beforeLaterHit - laterDamage),
                "A later hit deals damage again when protection expires");
            float rechargeStarted = Time.time;
            float remaining = armor.Stats.cooldown * armor.CooldownRemainingRatio;
            if (batch)
                Time.timeScale = 4f;
            yield return Until(() => Armed(), "The shield automatically re-arms after its scaled recharge", 11f);
            Require(Mathf.Abs(Time.time - rechargeStarted - remaining) < .35f, "Shield re-arming follows its configured gameplay duration");
            Time.timeScale = 1f;

            bool Armed() => hero.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.DamageShield);
        }

        private IEnumerator VerifyOrbitalContacts(OrbitalAttackDefinition blades, AttackStats stats)
        {
            Vector2 front = (-(Vector2)Camera.main.transform.up).normalized;
            Vector2 side = new(-front.y, front.x);
            EnemyActor grunt = Dummy(front * stats.range);
            grunt.Config.movement = EnemyMovement.Stationary;
            EnemyActor outside = Dummy(side * (stats.range + blades.ContactRadius + 1f));
            outside.Config.movement = EnemyMovement.Stationary;

            var spiderConfig = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Spider.asset"));
            spiderConfig.movement = EnemyMovement.Stationary;
            spiderConfig.sidestep.enabled = false;
            spiderConfig.attack = null;
            spiderConfig.attacks = Array.Empty<EnemyAttackSlot>();
            EnemyActor spider = Place(spiderConfig, -front * stats.range);
            spider.Health.SetMax(1200f);
            Require(spider.GetComponent<Collider2D>().bounds.extents.x < grunt.GetComponent<Collider2D>().bounds.extents.x,
                "The rear-arc test uses the real smaller spider footprint");

            bool hitSpider = false;
            bool hitGrunt = false;
            spider.Health.Damaged += damage => hitSpider |= Mathf.Approximately(damage, stats.damage);
            grunt.Health.Damaged += damage => hitGrunt |= Mathf.Approximately(damage, stats.damage);
            yield return Until(() => hitSpider && hitGrunt, "The blades hit the rear spider and front grunt with orbital damage");

            yield return new WaitForSeconds(360f / Mathf.Abs(blades.AngularSpeed));
            Require(Mathf.Approximately(outside.Health.Current, outside.Health.Max),
                "A full orbit misses the stationary enemy beyond the ground sweep");
            yield return ClearArena();
        }

        private IEnumerator VerifyMeleeHurtbox()
        {
            Vector2 heroPosition = hero.transform.position;
            var heroHurtbox = hero.GetComponent<CircleCollider2D>();
            var grunt = Spawn("Enemy_Grunt", Vector2.right * 5f);
            grunt.enabled = false;
            var attack = grunt.Attacks.Single();
            IAttack melee = attack.Definition.Create();
            melee.Initialize(grunt, attack);
            float limit = attack.Stats.range + heroHurtbox.bounds.extents.x;
            var gruntBody = grunt.GetComponent<Rigidbody2D>();
            float healthBefore = hero.Health.Current;

            Park(gruntBody, heroPosition + Vector2.right * (limit + .08f));
            Require(!melee.Tick() && hero.Health.Current == healthBefore, "An enemy melee attack misses outside the ground hurtbox");
            Require(GameObject.Find("HeroDamage(Clone)") == null, "Missing the hero leaves no hit particles");
            Park(gruntBody, heroPosition + Vector2.right * (limit - .08f));
            Require(melee.Tick() && Mathf.Approximately(hero.Health.Current, healthBefore - attack.Stats.damage),
                "An enemy melee attack connects at the edge of the hero's ground collider");
            VerifyHeroDamagePresentation();
            yield return ClearArena();
            yield return Until(() => hero.Health.HitProtectionRemaining == 0f, "The melee hit protection expires before a new encounter");
        }

        private IEnumerator Enemies()
        {
            Require(IsSquareIllustration(Attack("RegenerationAura").Icon),
                "The regeneration aura has a square ability illustration");
            yield return EnterBattle(ElfAsset);
            hero.enabled = false;
            Vector2 origin = hero.transform.position;
            hero.Health.SetMax(200);
            EnemyActor shaman = Spawn("Enemy_Shaman", new Vector2(0, 1.7f));
            EnemyActor ally = Dummy(new Vector2(0, 3f));
            ally.Health.TakeDamage(40);
            hero.Health.TakeDamage(35);
            float allyWounded = ally.Health.Current;
            float heroWounded = hero.Health.Current;
            yield return Until(() => ally.Health.Current > allyWounded, "The live Shaman's regeneration aura heals a wounded ally over time");
            Require(ally.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.HealOverTime) && hero.Health.Current == heroWounded,
                "The regenerative aura belongs to its faction and leaves opponents alone");
            yield return Observe();
            yield return ClearArena();

            Spawn("Enemy_Cinderbreath", new Vector2(2.7f, 0));
            yield return Until(() => GameObject.Find("Fire cone warning") != null, "Cinderbreath warns before attacking with its fire cone");
            Vector3 warning = GameObject.Find("Fire cone warning").transform.position;
            Park(hero.GetComponent<Rigidbody2D>(), origin + Vector2.up * 3f);
            yield return Until(() => GameObject.Find("Fire cone burst") != null, "The cone releases the authored warning into a visible flame burst");
            Require(hero.Health.Current == heroWounded && warning != Vector3.zero, "Sidestepping the announced cone avoids its damage");
            yield return Observe();
            yield return ClearArena();
            Park(hero.GetComponent<Rigidbody2D>(), origin);

            Spawn("Enemy_Cinderbreath", new Vector2(2.7f, 0));
            yield return Until(() => hero.Health.Current < heroWounded, "Staying in the actual marked fire cone deals damage");
            yield return ClearArena();
            yield return ShockInterruptsActions();

            EnemyActor runner = Spawn("Enemy_Runner", Vector2.right * 5.8f);
            var sprint = (MovementAttackDefinition)Attack("FoxSprint");
            var body = runner.GetComponent<Rigidbody2D>();
            Material walkingMaterial = runner.VisualSprite.sharedMaterial;
            Require(runner.Attacks.Any(attack => attack.Definition == sprint),
                "The Runner equips the same fixed sprint ability as the hero");
            yield return Until(() => GameObject.Find("Sprint warning") != null, "An orange Runner shows its ground lane before sprinting", 3f);
            Require(runner.VisualSprite.sharedMaterial == walkingMaterial && !((ICombatBody)runner).Body.IsPhasing,
                "The warning leaves the Runner opaque and solid");
            Vector2 direction = (origin - body.position).normalized;
            Vector2 start = body.position;
            Park(hero.GetComponent<Rigidbody2D>(), origin + Vector2.up * 3f);
            yield return Until(() => body.linearVelocity.magnitude > runner.Config.moveSpeed * 2f,
                "Runner commits to its burst after the announced windup");
            Require(((ICombatBody)runner).Body.IsPhasing && runner.VisualSprite.sharedMaterial == sprint.rushSpriteMaterial &&
                sprint.rushSpriteMaterial != null && !ShaderUtil.ShaderHasError(sprint.rushSpriteMaterial.shader) &&
                sprint.rushSpriteMaterial.GetFloat("_Opacity") is > 0f and < 1f,
                "The active sprint uses a valid translucent sprite shader and passes through creatures");
            SpriteRenderer[] echoes = runner.GetComponentsInChildren<SpriteRenderer>()
                .Where(sprite => sprite.enabled && sprite.name == "Rush sprite echo").ToArray();
            Require(echoes.Length == 2 && echoes.All(sprite => sprite.sprite == runner.VisualSprite.sprite &&
                Vector2.Dot(sprite.transform.position - runner.VisualSprite.transform.position, direction) < 0f),
                "Two copies of the live frame trail the Runner opposite to its heading");
            Require(Vector2.Dot(body.linearVelocity.normalized, direction) > .98f, "A late sidestep leaves the Runner's original lane fixed");
            yield return Until(() => body.linearVelocity.sqrMagnitude < .01f, "Runner rests at the end of its fixed sprint");
            Require(Mathf.Abs(Vector2.Dot(body.position - start, direction) - sprint.charge.distance) < .20f &&
                runner.VisualSprite.sharedMaterial == walkingMaterial && !((ICombatBody)runner).Body.IsPhasing &&
                echoes.All(sprite => !sprite.enabled),
                "The Runner completes its fixed lane and recovers its solid, opaque appearance");
            yield return Observe();
            yield return ClearArena();
            Park(hero.GetComponent<Rigidbody2D>(), origin);
            hero.Health.Statuses.Clear();

            EnemyActor sprintBlocker = Dummy(Vector2.right * 2f);
            sprintBlocker.Config.movement = EnemyMovement.Stationary;
            Vector2 sprintBlockerStart = sprintBlocker.Origin.position;
            float blockerHealth = sprintBlocker.Health.Current;
            float healthBeforeSprint = hero.Health.Current;
            EnemyActor phasingRunner = Spawn("Enemy_Runner", Vector2.right * 5f);
            var phasingBody = phasingRunner.GetComponent<Rigidbody2D>();
            yield return Until(() => phasingBody.position.x < origin.x - .45f && ((ICombatBody)phasingRunner).Body.IsPhasing,
                "The Runner crosses both a friendly creature and the hero in one uninterrupted sprint");
            Require(Vector2.Distance(sprintBlocker.Origin.position, sprintBlockerStart) < .02f &&
                hero.GetComponent<Rigidbody2D>().position.x < origin.x - .06f,
                "The Runner passes its ally without moving it and pushes the opposing hero");
            Require(sprintBlocker.Health.Current == blockerHealth && hero.Health.Current == healthBeforeSprint,
                "The creatures crossed by the dash take no contact damage");
            yield return ClearArena();
            Park(hero.GetComponent<Rigidbody2D>(), origin);
            yield return VerifySprintStopsAtTerrain(origin, sprint);
            yield return ClearArena();
            hero.Health.Statuses.Clear();
            yield return Until(() => hero.Health.HitProtectionRemaining == 0f,
                "Damage protection from earlier encounters expires before the ram check");

            EnemyActor ramBlocker = Dummy(Vector2.right * 1.6f);
            ramBlocker.Config.movement = EnemyMovement.Stationary;
            Vector2 ramBlockerStart = ramBlocker.Origin.position;
            float ramBlockerHealth = ramBlocker.Health.Current;
            var brute = Spawn("Enemy_Brute", Vector2.right * 3.2f);
            var bruteBody = brute.GetComponent<Rigidbody2D>();
            var ram = (MovementAttackDefinition)Attack("OgreCharge");
            Require(brute.Attacks.Any(attack => attack.Definition == ram), "The live Brute equips the same ram as the hero");
            yield return Until(() => GameObject.Find("Ram warning") != null, "The Brute announces the ram's route before moving");
            float beforeRam = hero.Health.Current;
            yield return Until(() => bruteBody.linearVelocity.magnitude > brute.Config.moveSpeed * 1.8f,
                "A live Brute rushes faster than its normal approach after winding up");
            yield return Until(() => Mathf.Abs(ramBlocker.Origin.position.y - ramBlockerStart.y) > .35f,
                "The Brute's ram shoves its friendly blocker to the side");
            Require(Mathf.Approximately(ramBlocker.Health.Current, ramBlockerHealth) && !ramBlocker.Health.Statuses.IsStunned,
                "A friendly creature displaced by the ram takes no damage or stun");
            yield return Until(() => bruteBody.position.x < ramBlockerStart.x - .2f && brute.Health.IsInvulnerable,
                "The Brute crosses the ally's former position in the same charge", ram.charge.duration);
            yield return Until(() => hero.Health.Current < beforeRam && hero.Health.Statuses.IsStunned,
                "The same ram passes the cleared lane and damages and stuns the player", ram.charge.duration);
            yield return Until(() => bruteBody.linearVelocity.sqrMagnitude < .01f, "The Brute pauses to recover from its charge");
            yield return ClearArena();
            Park(hero.GetComponent<Rigidbody2D>(), origin);

            var left = Spawn("Enemy_Grunt", Vector2.left * 8.5f).GetComponent<Rigidbody2D>();
            var right = Spawn("Enemy_Grunt", Vector2.right * 8.5f).GetComponent<Rigidbody2D>();
            yield return new WaitForFixedUpdate();
            Require(left.linearVelocity.x > .25f && right.linearVelocity.x < -.25f &&
                Mathf.Abs(left.linearVelocity.y) > .4f && Mathf.Abs(right.linearVelocity.y) > .4f,
                "The opposing Grunts make lateral approaches while getting closer");
            yield return ClearArena();
            yield return VerifyProjectileReuse();
        }

        private IEnumerator VerifySprintStopsAtTerrain(Vector2 origin, MovementAttackDefinition sprint)
        {
            EnemyActor runner = Spawn("Enemy_Runner", Vector2.right * 5f);
            Material walkingMaterial = runner.VisualSprite.sharedMaterial;
            Collider2D runnerCollider = runner.GetComponent<Collider2D>();
            CombatBody body = ((ICombatBody)runner).Body;
            var obstacle = new GameObject("Sprint wall") { layer = runner.gameObject.layer };
            obstacle.transform.position = origin + Vector2.right * 2f;
            var wall = obstacle.AddComponent<BoxCollider2D>();
            wall.size = new Vector2(.3f, 4f);
            Physics2D.SyncTransforms();
            try
            {
                yield return Until(() => body.IsPhasing && runnerCollider.Distance(wall).distance < .04f,
                    "A solid wall still stops the Runner's dash");
                Require(runner.Origin.position.x > wall.bounds.max.x && runner.VisualSprite.sharedMaterial == sprint.rushSpriteMaterial,
                    "The translucent Runner stays outside the solid wall");
                var stun = Load<StatusEffectConfig>(Configs + "Statuses/Stun.asset");
                Require(runner.Health.Statuses.TryApply(stun, 0f) && !body.IsPhasing &&
                    runner.VisualSprite.sharedMaterial == walkingMaterial,
                    "Stun ends both the collision bypass and the sprint blur");
            }
            finally
            {
                obstacle.SetActive(false);
                Destroy(obstacle);
            }
        }

        private IEnumerator VerifyProjectileReuse()
        {
            EnemyActor caster = Dummy(Vector2.left * 4f);
            var socket = new GameObject("Cast socket").transform;
            socket.SetParent(caster.Origin, false);
            socket.localPosition = new Vector3(.35f, .8f, .4f);
            var castPoint = new SerializedObject(caster.gameObject.AddComponent<CastPoint>());
            castPoint.FindProperty("point").objectReferenceValue = socket;
            castPoint.FindProperty("releaseDelay").floatValue = .3f;
            castPoint.ApplyModifiedPropertiesWithoutUndo();

            var config = Copy((ProjectileAttackDefinition)Attack("Hero1_Fireball"));
            config.aim = ProjectileAim.Predictive;
            config.prediction.windup = .16f;
            var attack = (IWindupAttack)config.Create();
            attack.Initialize(caster, new AttackInstance(config));
            var heroBody = hero.GetComponent<Rigidbody2D>();
            heroBody.linearVelocity = Vector2.up * 2f;
            float castStartedAt = Time.time;
            Require(attack.Tick() && attack.IsWindingUp && attack.AimDirection.y > .05f,
                "The mage's fireball asset can be configured to lead a moving target from a different caster");
            Vector2 heading = attack.AimDirection;
            heroBody.linearVelocity = Vector2.zero;
            Projectile launched = null;
            yield return Until(() =>
            {
                if (launched != null)
                    return true;
                attack.Tick();
                launched = FindFirstObjectByType<Projectile>();
                return launched != null;
            }, "The reused predictive fireball launches after its windup");
            Transform flight = launched.transform.Find(config.flightEffect.name + "(Clone)");
            Require(!attack.IsWindingUp && attack.AimDirection == heading && flight != null &&
                Vector3.Distance(flight.position, socket.position) < .02f && Time.time - castStartedAt >= .27f,
                "The predictive shot keeps its heading and waits for the generic cast socket's release time");
            yield return Observe();
        }

        private IEnumerator Spider()
        {
            yield return EnterBattle(ElfAsset, keepWaves: true);
            hero.enabled = false;
            var spiderConfig = Load<EnemyConfig>(Configs + "Enemies/Enemy_Spider.asset");
            yield return VerifyOpeningStream(spiderConfig);
            yield return VerifySpiderPursuit(spiderConfig);
            yield return VerifySpiderRetreat(spiderConfig);

            var heroBody = hero.GetComponent<Rigidbody2D>();
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;
            Vector2 origin = heroBody.position;

            EnemyActor mother = SpawnMotherReadyToWeb(Vector2.left * 1.8f);
            float health = hero.Health.Current;
            yield return Until(() => IsMotherInWebCastPose(mother), "The Spider Mother shows her windup");
            yield return new WaitForSeconds(.16f);
            hero.enabled = true;
            movement.Publish(Vector2.up);
            try
            {
                SpiderNetVisual net = null;
                yield return Until(() => (net = FindFirstObjectByType<SpiderNetVisual>()) != null,
                    "The Spider Mother releases her web after the visible windup");
                Require(!ShaderUtil.ShaderHasError(net.GetComponent<MeshRenderer>().sharedMaterial.shader),
                    "The flying silk uses a valid animated shader");
                Require(heroBody.position.y - origin.y > .70f && hero.Health.Current == health,
                    "Regular movement carries the hero sideways before release");
                var shot = net.GetComponentInParent<Projectile>().GetComponent<Rigidbody2D>();
                Vector2 launch = shot.position;
                yield return Until(() => shot != null && shot.position.x - launch.x > .25f,
                    "The released silk travels along the original aim");
                Require(Mathf.Abs(shot.position.y - origin.y) < .06f,
                    "The web holds its heading once the Spider Mother starts winding up");
                yield return Until(() => net == null, "A missed web finishes its flight");
                Require(hero.Health.Current == health && hero.Health.Statuses.MovementSpeedMultiplier == 1f,
                    "A sideways step on the windup avoids the real projectile");
            }
            finally
            {
                movement.Publish(Vector2.zero);
                hero.enabled = false;
            }
            yield return ClearArena();
            Park(heroBody, origin);

            hero.enabled = true;
            Vector2 runningDirection = new Vector2(1f, 1f).normalized;
            var levelChoices = FindFirstObjectByType<LevelUpController>();
            bool levelChoicesEnabled = levelChoices.enabled;
            movement.Publish(runningDirection);
            try
            {
                yield return Until(() => Vector2.Dot(heroBody.linearVelocity, runningDirection) > 2.5f,
                    "The hero is already running away at full speed when the Spider Mother begins aiming");
                Vector2 runningOrigin = heroBody.position;
                mother = SpawnMotherReadyToWeb(Vector2.left * 2.4f);
                yield return Until(() => IsMotherInWebCastPose(mother), "The Spider Mother visibly animates her cast");
                yield return Until(() => hero.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.Immobilized),
                    "The silk leads and catches a hero who keeps running diagonally away");
                Require(Vector2.Dot(heroBody.position - runningOrigin, runningDirection) > 1f &&
                    hero.Health.Statuses.MovementSpeedMultiplier == 0f && !hero.Health.Statuses.IsStunned,
                    "The hero covers ground before the web stops their movement");

                var statusRow = FindFirstObjectByType<WorldStatusView>();
                yield return Until(() => statusRow.GetComponentInChildren<StatusIconView>() != null,
                    "The web draws a status icon over the hero");
                var statusIcon = statusRow.GetComponentInChildren<StatusIconView>();
                var iconProperties = new SerializedObject(statusIcon);
                var artwork = (Image)iconProperties.FindProperty("artwork").objectReferenceValue;
                var rim = (Image)iconProperties.FindProperty("rim").objectReferenceValue;
                var cooldown = (Image)iconProperties.FindProperty("cooldown").objectReferenceValue;
                var safe = (RectTransform)statusRow.GetComponentInParent<ScreenSafeArea>().transform;
                Rect statusBounds = RectIn((RectTransform)statusIcon.transform, safe);
                Require(artwork.enabled && artwork.sprite == Load<StatusEffectConfig>(Configs + "Statuses/Webbed.asset").icon,
                    "The compact web icon uses its authored sprite");
                const float canvasTolerance = .1f;
                Require(Mathf.Abs(statusBounds.width - 36f) < canvasTolerance && Mathf.Abs(statusBounds.height - 36f) < canvasTolerance &&
                    statusBounds.xMin >= safe.rect.xMin - canvasTolerance && statusBounds.xMax <= safe.rect.xMax + canvasTolerance &&
                    statusBounds.yMin >= safe.rect.yMin - canvasTolerance && statusBounds.yMax <= safe.rect.yMax + canvasTolerance,
                    $"The status icon is 36 by 36 in the HUD safe area, bounds {statusBounds} within {safe.rect}");
                Require(rim.enabled && AssetDatabase.GetAssetPath(rim.sprite) == "Assets/Art/RunUI/CornerFrame.png" &&
                    rim.color.r > rim.color.g && AssetDatabase.GetAssetPath(cooldown.sprite) == "Assets/Art/RunUI/StatusTile.png" &&
                    cooldown.fillMethod == Image.FillMethod.Radial360 && cooldown.fillAmount > 0f,
                    "The red square frame and radial timer remain visible around the compact status icon");

                levelChoices.enabled = false; // The Mother's loot can otherwise pause the web expiration.
                int kills = run.Kills;
                mother.Health.TakeDamage(mother.Health.Current);
                Require(run.Kills == kills + 1 && mother != null && mother.IsDead,
                    "Killing the Spider Mother counts once while leaving her falling sprite visible");
                Vector2 caughtAt = heroBody.position;
                yield return new WaitForFixedUpdate();
                Require(Vector2.Distance(heroBody.position, caughtAt) < .08f &&
                    heroBody.linearVelocity.sqrMagnitude < .01f && !hero.IsLocomotionRequested,
                    "Movement input cannot move the body or play its run animation while trapped");
                yield return Until(() => hero.Health.Statuses.MovementSpeedMultiplier == 1f &&
                    Vector2.Dot(heroBody.linearVelocity, runningDirection) > .1f && hero.IsLocomotionRequested,
                    "The web expires and the same movement input works again");
            }
            finally
            {
                levelChoices.enabled = levelChoicesEnabled;
                movement.Publish(Vector2.zero);
                hero.enabled = false;
            }
        }

        private IEnumerator SpiderBrood()
        {
            yield return EnterBattle(ElfAsset);
            hero.enabled = false;
            var motherConfig = Load<EnemyConfig>(Configs + "Enemies/Enemy_SpiderMother.asset");
            var brood = (BroodAttackDefinition)Attack("SpiderBrood");
            var mother = Place(motherConfig, Vector2.right * 2.7f);
            var motherSprite = mother.transform.Find("Visual").GetComponent<SpriteRenderer>();
            var smallSprite = brood.hatchling.prefab.transform.Find("Visual").GetComponent<SpriteRenderer>();
            AttackInstance laying = mother.Attacks.Single(attack => attack.Definition == brood);
            Require(motherSprite.transform.localScale.x > smallSprite.transform.localScale.x * 2f &&
                laying.CooldownRemainingRatio > 0f, "The larger spider mother starts with a running egg timer");

            var eggs = new System.Collections.Generic.List<EnemyActor>();
            var hatchlings = new System.Collections.Generic.List<EnemyActor>();
            var heroBody = hero.GetComponent<Rigidbody2D>();
            bool originalSimulation = heroBody.simulated;
            heroBody.simulated = false;
            spawner.Spawned += TrackBrood;
            try
            {
                float readyAt = Time.time + laying.Stats.cooldown * laying.CooldownRemainingRatio;
                yield return Until(() => eggs.Count >= 1, "The mother lays the first real egg", laying.Stats.cooldown + 1f);
                EnemyActor firstEgg = eggs[0];
                float firstHatchDeadline = Time.time + brood.hatchSeconds + .15f;
                Require(mother.TargetOrigin == null && Time.time >= readyAt - .06f,
                    "The enemy mother lays her first egg after the timer with no target");
                Vector2 eggPosition = firstEgg.Origin.position;
                var eggVisual = firstEgg.transform.Find("Visual").GetComponent<SpriteRenderer>();
                yield return new WaitForSeconds(.2f);
                Require(eggVisual.sprite != null && Vector2.Distance(firstEgg.Origin.position, eggPosition) < .02f &&
                    firstEgg.Health.Max == brood.egg.maxHealth && spawner.AliveCount == 2,
                    "The stationary egg is an ordinary target with a sprite, health and a slot in the arena");

                yield return Observe();
                int kills = run.Kills;
                heroBody.simulated = originalSimulation;
                Vector2 awayFromMother = (eggPosition - (Vector2)mother.Origin.position).normalized;
                Park(heroBody, eggPosition + awayFromMother * .6f);
                hero.enabled = true;
                yield return Until(() => firstEgg == null || firstEgg.IsDead, "The Elf's real sword can break the egg");
                hero.enabled = false;
                Require(run.Kills == kills + 1 && spawner.AliveCount == 1, "Breaking the egg registers one kill and clears it from combat");

                yield return new WaitForSeconds(Mathf.Max(0f, firstHatchDeadline - Time.time));
                Require(hatchlings.Count == 0, "A broken egg can never hatch");
                yield return Until(() => eggs.Count >= 2, "The mother can lay another egg after the cooldown", brood.GetStats(1).cooldown + 1f);
                EnemyActor secondEgg = eggs[1];
                Vector2 hatchPosition = secondEgg.Origin.position;
                // Keep the mother's XP on the ground while this scenario observes the egg timer.
                heroBody.simulated = false;
                mother.Health.TakeDamage(mother.Health.Current);
                Require(run.Kills == kills + 2 && spawner.AliveCount == 1, "The living egg remains in the arena after its mother dies");
                yield return Until(() => hatchlings.Count == brood.hatchCount, "The intact egg hatches the authored number of regular spiders",
                    brood.hatchSeconds + 1f);
                Require(hatchlings.All(spider => !spider.IsDead && Vector2.Distance(spider.Origin.position, hatchPosition) < 1.4f) &&
                    spawner.AliveCount == brood.hatchCount && run.Kills == kills + 2,
                    "Hatching replaces the egg with live enemies without crediting a kill");
                yield return Observe();
            }
            finally
            {
                heroBody.simulated = originalSimulation;
                spawner.Spawned -= TrackBrood;
            }

            void TrackBrood(EnemyActor enemy)
            {
                if (enemy.Config == brood.egg)
                    eggs.Add(enemy);
                else if (enemy.Config == brood.hatchling)
                    hatchlings.Add(enemy);
            }
        }

        private IEnumerator AlliedBrood()
        {
            var brood = (BroodAttackDefinition)Attack("SpiderBrood");
            yield return EnterBattle(MageAsset, brood);
            AttackInstance laying = run.StartingAttacks.Single();
            Require(laying.Definition == brood && laying.CooldownRemainingRatio > 0f,
                "The mage uses the same authored brood ability and begins with its timer running");
            int kills = run.Kills;
            float heroHealth = hero.Health.Current;
            var eggs = new System.Collections.Generic.List<EnemyActor>();
            var hatchlings = new System.Collections.Generic.List<EnemyActor>();
            spawner.Spawned += TrackBrood;
            try
            {
                float readyAt = Time.time + laying.Stats.cooldown * laying.CooldownRemainingRatio;
                yield return Until(() => eggs.Count >= 1, "The mage lays an allied, targetable egg", laying.Stats.cooldown + 1f);
                EnemyActor firstEgg = eggs[0];
                float firstHatchDeadline = Time.time + brood.hatchSeconds + .15f;
                Vector2 eggPosition = firstEgg.Origin.position;
                Require(firstEgg.Team == CombatTeam.Player && hero.TargetOrigin == null &&
                    Time.time >= readyAt - .06f && spawner.AliveCount == 0 && spawner.OccupiedCount == 0,
                    "The allied egg lays on time without a target and does not occupy a hostile wave slot");
                Require(CombatTargets.Get(firstEgg.GetComponent<Collider2D>(), CombatTeam.Player) == null &&
                    ReferenceEquals(CombatTargets.Get(firstEgg.GetComponent<Collider2D>(), CombatTeam.Enemy), firstEgg),
                    "Allied eggs use the ordinary team-based hit filter");

                var grunt = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
                grunt.movement = EnemyMovement.Stationary;
                Vector2 awayFromHero = (eggPosition - (Vector2)hero.Origin.position).normalized;
                EnemyActor attacker = Place(grunt, eggPosition - (Vector2)hero.Origin.position + awayFromHero * .55f);
                yield return Until(() => firstEgg.Health.Current < firstEgg.Health.Max, "A regular goblin targets and hits the mage's egg");
                Require(attacker.TargetOrigin == firstEgg.Origin && hero.Health.Current == heroHealth,
                    "The ordinary melee attack hits the nearest opposing egg instead of the mage");
                yield return Until(() => firstEgg == null || firstEgg.IsDead, "The goblin can destroy the allied egg before hatching");
                Require(run.Kills == kills && spawner.AliveCount == 1, "Destroying an allied egg gives no kill credit");
                attacker.Despawn();
                yield return new WaitForSeconds(Mathf.Max(0f, firstHatchDeadline - Time.time));
                Require(hatchlings.Count == 0, "Destroying the allied egg prevents hatching");

                yield return Until(() => eggs.Count >= 2, "The mage lays another egg using the same cooldown", brood.GetStats(1).cooldown + 1f);
                hero.enabled = false;
                yield return Observe();
                yield return Until(() => hatchlings.Count == brood.hatchCount, "The unbroken egg hatches the authored spiders", brood.hatchSeconds + 1f);
                Require(hatchlings.All(spider => spider.Team == CombatTeam.Player && spider.Config == brood.hatchling) &&
                    spawner.OccupiedCount == 0, "Existing spider prefabs inherit the caster's team and do not fill the wave");

                var opponentPosition = (Vector2)hatchlings[0].Origin.position + Vector2.right * .24f;
                EnemyActor opponent = Dummy(opponentPosition - (Vector2)hero.Origin.position);
                opponent.Health.SetMax(1f);
                yield return Until(() => opponent == null || opponent.IsDead, "The allied spiders can kill an enemy with their real bite");
                Require(hero.Health.Current == heroHealth && run.Kills == kills + 1 && spawner.OccupiedCount == 0,
                    "Friendly fire is excluded and a hostile kill by a summoned spider counts for the player");
                yield return Observe();
            }
            finally
            {
                spawner.Spawned -= TrackBrood;
            }

            void TrackBrood(EnemyActor unit)
            {
                if (unit.Config == brood.egg)
                    eggs.Add(unit);
                else if (unit.Config == brood.hatchling)
                    hatchlings.Add(unit);
            }
        }

        private IEnumerator SpiderDeaths()
        {
            yield return EnterBattle(MageAsset, Attack("Hero1_Nova"));
            hero.enabled = false;
            var stagedSpider = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Spider.asset"));
            stagedSpider.moveSpeed = 0f;
            stagedSpider.sidestep.enabled = false;
            stagedSpider.attacks = Array.Empty<EnemyAttackSlot>();

            Vector2[] positions = { new(-1.65f, .8f), new(1.65f, .8f), new(-1.1f, -1.35f), new(1.1f, -1.35f) };
            EnemyActor[] spiders = positions.Select(offset => Place(stagedSpider, offset)).ToArray();
            SpriteRenderer[] sprites = spiders.Select(spider => spider.transform.Find("Visual").GetComponent<SpriteRenderer>()).ToArray();
            Sprite[] finalFrames = spiders.Select(spider => spider.GetComponent<EnemySpriteAnimation>().DeathFrames[^1]).ToArray();
            float[] initialAlphas = sprites.Select(sprite => sprite.color.a).ToArray();
            yield return Observe();

            int kills = run.Kills;
            hero.enabled = true;
            yield return Until(() => spiders.All(spider => spider != null && spider.IsDead),
                "A single Nova kills the four staged spiders");
            Require(run.Kills == kills + spiders.Length && spawner.AliveCount == 0 &&
                spiders.All(spider => !spider.GetComponent<Rigidbody2D>().simulated),
                "Kills count and the four enemy bodies leave combat immediately");

            yield return Until(() => sprites.Select((sprite, index) => sprite != null && sprite.sprite == finalFrames[index]).All(value => value),
                "Each spider reaches the final frame of its death animation");
            yield return new WaitForSeconds(EnemyActor.CorpseHoldSeconds * .65f);
            Require(sprites.Select((sprite, index) => sprite != null && sprite.sprite == finalFrames[index] &&
                Mathf.Approximately(sprite.color.a, initialAlphas[index])).All(value => value),
                "All four corpses hold their final pose at full opacity");
            yield return Until(() => sprites.Select((sprite, index) => sprite != null && sprite.sprite == finalFrames[index] &&
                sprite.color.a > 0f && sprite.color.a < initialAlphas[index] * .9f).All(value => value),
                "The final sprites fade through partial opacity before removal");
            yield return Until(() => spiders.All(spider => spider == null), "All four corpses are removed after the fade");
            Require(run.Kills == kills + spiders.Length, "Removing the corpses never counts a second kill");
        }

        private IEnumerator SpiderFoxCombo()
        {
            var idleSword = Copy(Attack("Elf_SwordSlash"));
            idleSword.ranks = new[] { new AttackStats { range = 0f, damage = 0f } };
            yield return EnterBattle(ElfAsset, idleSword);
            var runner = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Runner.asset"));
            var sprint = Copy((MovementAttackDefinition)Attack("FoxSprint"));
            sprint.charge.cooldownStagger = 0f;
            runner.attacks = runner.attacks.Select(slot => slot.definition is MovementAttackDefinition
                ? new EnemyAttackSlot { definition = sprint, rank = slot.rank }
                : slot).ToArray();

            EnemyActor webCaster = SpawnMotherReadyToWeb(Vector2.left * 3.1f);
            float webRange = webCaster.Attacks.Single(attack => attack.Definition is WebAttackDefinition).Stats.range;
            Require(Vector2.Distance(webCaster.Origin.position, hero.Origin.position) > webRange,
                "The Spider Mother starts beyond her web's cast range and must approach");
            EnemyActor fox = Place(runner, Vector2.right * 2f);
            webCaster.enabled = false;
            fox.enabled = false;
            yield return Observe();
            webCaster.enabled = true;
            yield return Until(() => hero.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.Immobilized),
                "The Spider Mother approaches and roots the hero before the fox charges");
            var snare = FindFirstObjectByType<SpiderSnareVisual>();
            Require(snare != null && Vector3.Distance(snare.transform.position, hero.Origin.position) < .02f &&
                snare.GetComponentsInChildren<MeshRenderer>().Count(renderer =>
                    renderer.sharedMaterial != null && !ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader)) == 2,
                "The web forms animated ground threads and bindings around the hero's feet");
            webCaster.enabled = false;
            float healthAfterWeb = hero.Health.Current;
            var heroBody = hero.GetComponent<Rigidbody2D>();
            float trappedX = heroBody.position.x;
            var foxBody = fox.GetComponent<Rigidbody2D>();
            fox.enabled = true;
            yield return Until(() => GameObject.Find("Sprint warning") != null, "The fox aims its dash at the trapped hero");
            yield return Until(() => foxBody.linearVelocity.x < -sprint.charge.speed * .8f,
                "The fox sprints straight toward the hero");
            yield return Until(() => ((ICombatBody)fox).Body.IsPhasing && heroBody.position.x < trappedX - .06f,
                "The passing fox pushes the immobilized hero along the charge");
            yield return Until(() => foxBody.position.x < hero.Origin.position.x - .45f,
                "The fox runs straight through the trapped hero");
            Require(hero.Health.Current == healthAfterWeb && hero.Health.Statuses.MovementSpeedMultiplier == 0f &&
                ((ICombatBody)fox).Body.IsPhasing,
                "The dash itself deals no damage to the trapped hero");
            yield return Until(() => snare == null && hero.Health.Statuses.MovementSpeedMultiplier > 0f,
                "The binding at the feet vanishes when movement returns");
            yield return Until(() => hero.Health.Current < healthAfterWeb, "The fox turns back and lands its separate melee attack");
            AttackInstance bite = fox.Attacks.Single(attack => attack.Definition is MeleeAttackDefinition);
            Require(Mathf.Approximately(healthAfterWeb - hero.Health.Current, bite.Stats.damage) &&
                !((ICombatBody)fox).Body.IsPhasing, "The damage comes from the regular attack after sprint recovery");
            yield return Observe();
        }

        private EnemyActor SpawnMotherReadyToWeb(Vector2 offset)
        {
            EnemyActor mother = Spawn("Enemy_SpiderMother", offset);
            AttackDefinition web = Attack("SpiderWeb");
            mother.Attacks.Single(attack => attack.Definition == web).StartCooldown(0f);
            mother.Attacks.Single(attack => attack.Definition is BroodAttackDefinition).StartCooldown(15f);
            return mother;
        }

        private static bool IsMotherInWebCastPose(EnemyActor mother) =>
            mother.VisualSprite.sprite.name is "Spider_06" or "Spider_07" &&
            mother.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude < .01f;

        private IEnumerator VerifyOpeningStream(EnemyConfig spider)
        {
            var opening = manager.Waves.CurrentWave;
            Require(opening.Number == 1 && opening.SurviveByTime &&
                opening.ForcedGroups.All(group => group.entries.All(entry => entry.enemy != spider)) &&
                opening.SpawnTable.entries.Any(entry => entry.enemy == spider && entry.GetWeight(1) > 0f),
                "Spiders join the normal edge stream without a guaranteed opening swarm");
            yield return Until(() => spawner.AliveCount != 0, "The real stage starts with an ordinary edge spawn");
            int largestOpeningPack = opening.SpawnTable.entries
                .Where(entry => entry.enemy != null && entry.GetWeight(1) > 0f)
                .Max(entry => entry.packSize);
            Require(spawner.AliveCount >= 1 && spawner.AliveCount <= largestOpeningPack && !spawner.HasActivePortal,
                "The first edge arrival contains at most one authored pack");
            yield return ClearArena();
            EnemyActor sample = spawner.Spawn(spider);
            Require(sample.Attacks.Count == 1 && sample.Attacks[0].Definition == Attack("SpiderBite"),
                "The real ordinary spider equips only its bite");
            var visual = sample.transform.Find("Visual").GetComponent<SpriteRenderer>();
            Require(sample.Health.Max <= 5f && Mathf.Abs(visual.transform.lossyScale.x) <= .30f &&
                sample.GetComponent<Rigidbody2D>().interpolation == RigidbodyInterpolation2D.Interpolate &&
                visual.sprite.texture.mipmapCount > 1 && visual.sprite.texture.filterMode == FilterMode.Trilinear &&
                visual.sharedMaterial.HasProperty("_HighlightStrength") && visual.sharedMaterial.GetFloat("_HighlightStrength") is > 0f and <= .2f &&
                !ShaderUtil.ShaderHasError(visual.sharedMaterial.shader),
                "The small spiders use interpolated movement, trilinear mipmaps and subdued highlights");
            yield return ClearArena();
        }

        private IEnumerator VerifySpiderPursuit(EnemyConfig spiderConfig)
        {
            var scout = Copy(spiderConfig);
            scout.attacks = Array.Empty<EnemyAttackSlot>();
            scout.sidestep.enabled = false;
            var body = Place(scout, new Vector2(-4.7f, -3.3f)).GetComponent<Rigidbody2D>();
            yield return new WaitForFixedUpdate();
            Vector2 previous = body.linearVelocity;
            Vector2 start = body.position;
            float largestTurn = 0f;
            for (int step = 0; step < 36; step++)
            {
                yield return new WaitForFixedUpdate();
                Vector2 current = body.linearVelocity;
                largestTurn = Mathf.Max(largestTurn, Vector2.Angle(previous, current));
                previous = current;
            }
            Require(largestTurn < 4f &&
                Vector2.Distance(body.position, hero.Origin.position) < Vector2.Distance(start, hero.Origin.position) - 1.75f,
                "A spider runs toward the hero with gradual changes of direction");
            yield return ClearArena();
        }

        private IEnumerator VerifySpiderRetreat(EnemyConfig spiderConfig)
        {
            var biter = Copy(spiderConfig);
            biter.sidestep.cooldownRange = new Vector2(.45f, .45f);
            EnemyActor spider = Place(biter, Vector2.left * 2.7f);
            var body = spider.GetComponent<Rigidbody2D>();
            var camera = Camera.main;
            yield return Until(() => !spider.IsFlanking && body.linearVelocity.x > .25f,
                "A spider normally chases the hero");
            yield return Until(() => spider.IsWithdrawing, "The spider occasionally scuttles toward a screen edge");
            Vector2 destination = spider.FlankDestination;
            float edge = camera.WorldToViewportPoint(destination).x;
            Require(edge < 0f && Mathf.Abs(destination.y - body.position.y) < .16f &&
                GameObject.Find("Sprint warning") == null,
                "A nearby blocker in the same lane sends the retreat toward the opposite screen edge");
            yield return Until(() =>
            {
                if (spider.IsWithdrawing && spider.FlankDestination != destination)
                    throw new InvalidOperationException("The spider moved its chosen destination mid-retreat.");
                float viewport = camera.WorldToViewportPoint(body.position).x;
                return viewport < 0f || viewport > 1f;
            }, "The spider reaches beyond the chosen screen edge", 8f);
            yield return Until(() => spider.IsFlanking && !spider.IsWithdrawing,
                "The retreat turns into a run back toward the hero");
            yield return Until(() => !spider.IsFlanking, "The spider finishes its return and resumes pursuit", 8f);
            float health = hero.Health.Current;
            yield return Until(() => hero.Health.Current < health, "The returning spider can bite the hero");
            spider.enabled = false;
            yield return Observe();
            yield return ClearArena();
            yield return Until(() => hero.Health.HitProtectionRemaining == 0f,
                "Bite protection expires before the separate net encounter");
        }

        private IEnumerator ShockInterruptsActions()
        {
            var pulse = Copy(Load<StatusEffectConfig>(Configs + "Statuses/Shock.asset"));
            pulse.applicationChance = 1f;
            pulse.stunChancePerTick = 1f;
            pulse.tickInterval = .1f;
            pulse.stunDuration = .015f;
            pulse.duration = .3f;

            var clock = new StatusEffectSystem();
            Vector2 offset = Vector2.right * 2.7f;
            EnemyActor windingUp = Spawn("Enemy_Cinderbreath", offset);
            yield return Until(() => GameObject.Find("Fire cone warning") != null, "The caster starts a windup before Shock");
            GameObject warning = GameObject.Find("Fire cone warning");
            Require(windingUp.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude < .01f,
                "Enemy movement stops during the announced cast preparation");
            TriggerPulse(windingUp);
            Require(!warning.activeInHierarchy && windingUp.Attacks[0].CooldownRemainingRatio > 0f,
                "A Shock pulse cancels the real fire cone warning immediately and keeps its cooldown");
            yield return ClearArena();

            EnemyActor ready = Spawn("Enemy_Cinderbreath", offset);
            TriggerPulse(ready);
            yield return new WaitForFixedUpdate();
            Require(GameObject.Find("Fire cone warning") == null && ready.Attacks[0].CooldownRemainingRatio == 0f &&
                ready.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude < .0001f,
                "A Shock pulse between physics steps suppresses the next attack and movement step");
            yield return Until(() => GameObject.Find("Fire cone warning") != null, "The caster can act again after the interrupted step");
            yield return ClearArena();

            void TriggerPulse(EnemyActor enemy)
            {
                enemy.BindStatusEffects(clock);
                Require(enemy.Health.Statuses.TryApply(pulse, 0f), "Shock applied to a live caster");
                clock.Tick(.16f, static () => 0f);
                Require(!enemy.Health.Statuses.IsStunned, "The test pulse fully elapsed during a single status update");
            }
        }

        private IEnumerator Rewards()
        {
            yield return EnterBattle(ElfAsset);
            hero.enabled = false;
            var currency = Load<ResourceConfig>(Configs + "Crystal.asset");
            int bank = context.Player.Resources.Get(currency);
            var actorBody = hero.GetComponent<Rigidbody2D>();
            Vector2 origin = actorBody.position;
            float realChance = new SerializedObject(manager).FindProperty("crystalDropChance").floatValue;
            SetDropChance(1f);
            EnemyActor target = Dummy(Vector2.up * 8.5f);
            Vector3 deathSite = target.transform.position;
            new AttackImpact(null).Apply(target.Health, target.Health.Current);
            SetDropChance(realChance);
            var pickup = FindFirstObjectByType<CrystalPickup>();
            Require(pickup != null && Vector2.Distance(pickup.transform.position, deathSite) < .05f && run.CrystalsCollected == 0,
                "A real enemy death leaves one uncollected ground crystal stack at its position");
            yield return new WaitForSeconds(.25f);
            Require(pickup != null && run.CrystalsCollected == 0, "The stack stays uncollected outside the XP-style magnet range");
            var pickupBody = pickup.GetComponent<Rigidbody2D>();
            Park(actorBody, pickupBody.position - Vector2.up * 3.5f);
            yield return Until(() => pickup != null && Vector2.Distance(pickupBody.position, actorBody.position) < 2.4f,
                "The actual ground crystal travels toward the hero before collection");
            yield return Until(() => pickup == null && run.CrystalsCollected == 7, "The hero physically collects exactly seven crystals");
            Require(context.Player.Resources.Get(currency) == bank, "The profile wallet stays unchanged during the run");
            Park(actorBody, origin);
            yield return Until(() => run.Elapsed >= 3.2f, "The run survives into the first time reward tier");
            var grunts = Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset");
            hero.Health.SetMax(((MeleeAttackDefinition)grunts.attack).GetStats(1).damage * .5f);
            Spawn("Enemy_Grunt", Vector2.right * .55f);
            yield return Until(() => manager.Completion != null, "The next genuine melee attack defeats the hero and opens the result");
            RunCompletion paid = manager.Completion;
            int time = Mathf.Min(8, Mathf.FloorToInt(paid.Result.Elapsed / 3f));
            int total = 7 + time;
            var screen = FindFirstObjectByType<EndScreenView>();
            Require(paid.Result.State == RunState.Lost && context.Player.Resources.Get(currency) == bank + total &&
                screen.GetComponentsInChildren<RunRewardRow>().Length == 2,
                "A real defeat credits pickups and time and renders the two reward rows");
            var provider = (RunRewardProvider)new SerializedObject(manager).FindProperty("rewardProvider").objectReferenceValue;
            context.RunCompletion.Complete(run.CreateResult(), provider);
            Require(context.Player.Resources.Get(currency) == bank + total, "Submitting the same completed run again does not double-credit the wallet");
            yield return Observe();
            int oldScene = SceneManager.GetActiveScene().handle;
            Click(ButtonNamed(screen, "RetryButton"));
            yield return Until(() => SceneManager.GetActiveScene().handle != oldScene && Time.timeScale == 1f,
                "Retry loads an actually fresh Game scene and resumes its clock");
            yield return Until(() => FindFirstObjectByType<RunManager>()?.CurrentRun != null, "The retry has a new run controller");
            BindBattle();
            Require(run.CrystalsCollected == 0 && context.Player.Resources.Get(currency) == bank + total,
                "Retry resets only the run's crystal counter");
            yield return ClearArena();
            yield return FinalWaveSweepsPickups();
            Require(manager.Completion.Rewards.Lines.Any(line => line.Reason == "За победу" && line.Reward.amount == 10),
                "The victory result adds its ten-crystal win bonus");
            Require(provider.GetRewards(new RunResult(RunState.Lost, 31f, 0, 0)).Items.Single().amount == 8,
                "The configured elapsed-time floor caps at eight crystals");
            var empty = provider.GetRewards(new RunResult(RunState.Lost, 2.9f, 0, 0));
            Require(empty.Items.Count == 0 && !string.IsNullOrEmpty(empty.DefeatHint), "An early empty defeat has a helpful crystal note and no reward");

            Require(provider.GetRewards(new RunResult(RunState.Won, 180f, 144, 0, crystalsCollected: 14))
                .Items.Single().resource == currency,
                "Victory, kills and time do not grant any of the reserved materials");
            VerifyMaterialProfile();

            void SetDropChance(float amount)
            {
                var settings = new SerializedObject(manager);
                settings.FindProperty("crystalDropChance").floatValue = amount;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private IEnumerator FinalWaveSweepsPickups()
        {
            hero.enabled = false;
            var stage = (StageConfig)new SerializedObject(manager).FindProperty("config").objectReferenceValue;
            var rules = Copy(stage.Waves);
            rules.surviveEachWave = false;
            rules.duration = AnimationCurve.Constant(1f, 10f, 0f);
            rules.enemyCount = AnimationCurve.Constant(1f, 10f, 1f);
            rules.maxAlive = AnimationCurve.Constant(1f, 10f, 1f);
            rules.groupChance = AnimationCurve.Constant(1f, 10f, 0f);
            rules.modifiers = Array.Empty<WaveModifier>();
            rules.spawnTable = Copy(rules.spawnTable);

            var grunt = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            grunt.moveSpeed = 0f;
            grunt.attack = null;
            grunt.attacks = Array.Empty<EnemyAttackSlot>();
            grunt.xpReward = run.XpToNext + Mathf.CeilToInt(stage.levelBaseXp * stage.levelGrowth);
            rules.spawnTable.entries = new[] { new EnemySpawnEntry { enemy = grunt } };

            var drop = new SerializedObject(manager);
            drop.FindProperty("crystalDropChance").floatValue = 1f;
            drop.ApplyModifiedPropertiesWithoutUndo();
            manager.Waves.Initialize(rules, 1);
            yield return Until(() => spawner.AliveCount == 1, "The shortened final wave spawns its one real enemy");

            var target = FindFirstObjectByType<EnemyActor>();
            var targetBody = target.GetComponent<Rigidbody2D>();
            Vector2 origin = hero.Origin.position;
            Vector2 remote = origin + Vector2.right * 24f;
            Park(targetBody, remote);
            yield return Until(() => Vector2.Distance(origin, targetBody.position) < 20.5f,
                "The final off-camera foe is returned near the fight");
            Vector3 viewport = Camera.main.WorldToViewportPoint(targetBody.position);
            Require(spawner.AliveCount == 1 && manager.Waves.RemainingEnemies == 1 && run.Kills == 0 &&
                (viewport.x < 0f || viewport.x > 1f || viewport.y < 0f || viewport.y > 1f),
                "A straggler keeps its identity and place in the wave quota after an off-camera move");
            Park(targetBody, remote);

            bool xpPaused = false;
            run.LevelUp += _ => xpPaused = Time.timeScale == 0f;
            new AttackImpact(null).Apply(target.Health, target.Health.Current);
            CrystalPickup crystal = FindFirstObjectByType<CrystalPickup>();
            Require(crystal != null && Vector2.Distance(crystal.transform.position, origin) > 20f && run.CrystalsCollected == 0,
                "The last enemy drops a crystal outside the normal magnet range");
            yield return Until(() => crystal != null && Vector2.Distance(crystal.transform.position, origin) < 18f &&
                manager.Completion == null, "The final wave visibly sweeps in a distant pickup before the result");
            var choices = FindFirstObjectByType<LevelUpView>();
            yield return Until(() => choices.CanChoose, "The closing wave waits for the first earned card");
            Require(run.Level == 3 && manager.Completion == null && xpPaused && run.CrystalsCollected == 7,
                "The closing sweep grants both levels and the crystal before showing victory");
            yield return ChooseClosingWaveStat(choices);
            yield return Until(() => choices.CanChoose, "The second earned card is shown after the first selection");
            Require(manager.Completion == null, "Victory still waits for the queued card");
            yield return ChooseClosingWaveStat(choices);
            yield return Until(() => manager.Completion != null, "The real final wave opens the victory result after the sweep");
            Require(run.Level == 3 && run.StatUpgrades.Sum(stat => run.GetStatRank(stat.stat)) == 2 &&
                manager.Completion.Result.State == RunState.Won &&
                manager.Completion.Result.CrystalsCollected == 7 && run.CrystalsCollected == 7,
                "Both upgrades and the crystal stack are credited before victory");
        }

        private static void VerifyMaterialProfile()
        {
            GameCatalog catalog = GameCatalog.Load();
            string[] ids = { "crystals", "aether", "iron_ore", "spell_dust",
                "relic_shards", "ritual_ink", "rune_stones", "mastery_seals" };
            Require(catalog.resources.Select(resource => resource.id).ToHashSet().SetEquals(ids) &&
                catalog.resources.Length == ids.Length && catalog.resources.All(resource => resource.icon != null),
                "All eight resource definitions remain catalogued with their icons");

            var storage = new DemoStorage();
            var profile = GameContext.LoadProfile(catalog, storage);
            Require(ids.All(id => storage.Load().resources.Exists(resource => resource.id == id && resource.amount == 0)),
                "A new saved profile starts with zero balances for all catalogued tokens");
            ProfileState saved = storage.Load();
            saved.version = 4;
            saved.heroes[0].damageLevel = 2;
            saved.resources.RemoveAll(resource => resource.id != "iron_ore");
            saved.resources[0].amount = 17;
            storage.Save(saved);
            profile.Load();
            Require(profile.Player.Resources.Get("iron_ore") == 17 && profile.Player.SelectedHero.DamageLevel == 2 &&
                ids.All(id => storage.Load().resources.Exists(resource => resource.id == id)),
                "Loading an old profile keeps saved materials and training and adds every missing balance");
        }

        private IEnumerator Hub()
        {
            var mage = Load<HeroConfig>(MageAsset);
            var elf = Load<HeroConfig>(ElfAsset);
            ResetProfile(mage);
            var currency = Load<ResourceConfig>(Configs + "Crystal.asset");
            var prices = Load<ShopConfig>(Configs + "ShopConfig_Default.asset");
            int totalPrice = prices.damageUpgradeCosts[0] + prices.healthUpgradeCosts[0] + prices.attackSpeedUpgradeCosts[0];
            int balance = totalPrice + 25;
            context.Player.Resources.Add(currency, balance);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return WaitForScene("MainMenu");
            VerifySceneScalers();
            var input = InputSystem.settings;
            var originalFocus = input.editorInputBehaviorInPlayMode;
            var originalBackgroundInput = input.backgroundBehavior;
            bool originalBackgroundMode = Application.runInBackground;
            Application.runInBackground = true;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            restoreHubInput = () =>
            {
                restoreHubInput = null;
                if (keyboard.added)
                    InputSystem.RemoveDevice(keyboard);
                input.editorInputBehaviorInPlayMode = originalFocus;
                input.backgroundBehavior = originalBackgroundInput;
                Application.runInBackground = originalBackgroundMode;
            };
            try
            {
                yield return Visit(keyboard, "Merchant stall", "Shop");
                var shop = FindFirstObjectByType<ShopView>();
                VerifySceneScalers();
                Rect shopBack = VerifyBackButton(SerializedButton(shop, "backButton"));
                Require(shop != null && shop.GetComponentsInChildren<TMP_Text>().Any(label => label.text == balance.ToString()),
                    "The actual merchant shop shows the profile's spendable balance");
                long revision = context.Profile.CurrentRevision;
                Click(SerializedButton(shop, "damageButton"));
                Click(SerializedButton(shop, "healthButton"));
                Click(SerializedButton(shop, "speedButton"));
                context.Profile.Load();
                Hero purchased = context.Player.SelectedHero;
                Require(purchased.Id == mage.id && purchased.DamageLevel == 1 && purchased.HealthLevel == 1 &&
                    purchased.AttackSpeedLevel == 1 && context.Player.Resources.Get(currency) == balance - totalPrice &&
                    context.Profile.CurrentRevision == revision + 3 && context.Profile.HasPendingChanges,
                    "All three actual shop buttons debit the right price and save hero upgrades and their cloud revision");
                Click(SerializedButton(shop, "backButton"));
                var loading = FindFirstObjectByType<SceneLoadingView>();
                Require(context.Flow.IsLoading && loading != null && loading.GetComponent<CanvasGroup>().blocksRaycasts &&
                    loading.GetComponentInChildren<TMP_Text>().text == "Загрузка…" && !context.Flow.OpenMenu(),
                    "The actual Shop return shows the loading screen and rejects duplicate navigation while pending");
                yield return WaitForScene("MainMenu");
                Require(!context.Flow.IsLoading && (loading == null || !loading.GetComponent<CanvasGroup>().blocksRaycasts),
                    "The loading screen releases input as soon as the real scene activates");
                Require(NearStation("Merchant stall"), "The Shop returns the walker to the merchant's entrance");

                yield return Visit(keyboard, "Profile journal", "Profile");
                var profile = FindFirstObjectByType<ProfileDisplayView>();
                Require(profile != null, "The world journal opens the actual Journal scene");
                VerifySceneScalers();
                Require(SameButtonBounds(VerifyBackButton(SerializedButton(profile, "backButton")), shopBack),
                    "Shop and Journal use the same return button size and margins");
                yield return CheckBestiary(profile);
                Click(SerializedButton(profile, "backButton"));
                yield return WaitForScene("MainMenu");

                yield return Visit(keyboard, "Tavern entrance", "Tavern");
                var tavern = FindFirstObjectByType<TavernController>();
                VerifySceneScalers();
                Button tavernBack = SerializedButton(tavern, "backButton");
                Require(SameButtonBounds(VerifyBackButton(tavernBack), shopBack),
                    "The Tavern uses the same return button size and margins as Shop and Journal");
                VerifyTavernPreview(tavernBack);
                var portraits = FindObjectsByType<TavernPortraitView>(FindObjectsSortMode.None);
                var alternate = portraits.Single(portrait => portrait.HeroId == elf.id);
                Require(portraits.Length == 2 && portraits.All(portrait => portrait.Icon.sprite != null), "The actual Tavern shows both starter portraits");
                var wizardPortrait = portraits.Single(portrait => portrait.HeroId == mage.id).Icon.sprite;
                var wizardPreview = FindFirstObjectByType<HeroAnimationPresenter>().transform.Find("Visual").GetComponent<SpriteRenderer>();
                Require(HasFrame(wizardPreview, "idle") && wizardPortrait.name == "tavern_portrait" &&
                    AssetDatabase.GetAssetPath(wizardPortrait) == "Assets/Characters/winged_mage_atlas.png",
                    "The actual Tavern uses the wizard's new portrait and full-body sprites from the same artwork");
                Click(alternate.GetComponentInChildren<Button>());
                Require(context.Player.SelectedHero.Id == elf.id, "Selecting the actual portrait changes the isolated profile's hero");
                yield return null;
                yield return null;
                VerifyTavernPreview(tavernBack);
                yield return Observe();
                Click(tavernBack);
                yield return WaitForScene("MainMenu");
                Require(NearStation("Tavern entrance"), "The Tavern returns the new avatar to its door");
                yield return Visit(keyboard, "Battle portal", "Game");
                yield return Until(() => HeroActor.Instance != null && HeroActor.Instance.Hero?.Id == elf.id,
                    "The world portal enters the actual Game scene with the selected Elf");
                yield return CheckPurchasedHeroUpgrades(mage, elf);
            }
            finally
            {
                restoreHubInput?.Invoke();
            }
        }

        private IEnumerator WingedMage()
        {
            AttackDefinition missile = Attack("Hero1_MagicMissile");
            var brood = (BroodAttackDefinition)Attack("SpiderBrood");
            AttackDefinition aura = Attack("RegenerationAura");
            yield return EnterBattle(BroodMageAsset);
            Require(run.StartingAttacks.Select(attack => attack.Definition).SequenceEqual(new[] { missile, brood, aura }),
                "The standalone winged mage demo equips the configured missile, brood and regeneration aura");
            Dummy(Vector2.right * 2.7f);
            hero.Health.TakeDamage(12f);
            float wounded = hero.Health.Current;
            yield return Until(() => hero.Health.Current > wounded &&
                hero.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.HealOverTime),
                "The winged mage's authored regeneration aura heals him in battle");
            yield return Until(() => FindObjectsByType<EnemyActor>(FindObjectsSortMode.None)
                .Any(unit => unit.Config == brood.egg && unit.Team == CombatTeam.Player),
                "The same run lays an allied egg using the existing brood attack", brood.GetStats(1).cooldown + 1f);
            yield return Observe();
        }

        private IEnumerator PlayableSpiderMother()
        {
            var playable = Load<HeroConfig>(SpiderMotherAsset);
            var mother = Load<EnemyConfig>(Configs + "Enemies/Enemy_SpiderMother.asset");
            Sprite originalSprite = mother.prefab.transform.Find("Visual").GetComponent<SpriteRenderer>().sprite;
            Require(originalSprite != null && playable.portrait == originalSprite,
                "The playable Spider Mother uses the original enemy sprite as her portrait");

            var bite = (MeleeAttackDefinition)Attack("SpiderVenomBite");
            var web = (WebAttackDefinition)Attack("SpiderWeb");
            var brood = playable.startingAttacks.OfType<BroodAttackDefinition>().Single();
            Sprite[] abilityIcons = { bite.Icon, web.Icon, brood.Icon };
            Require(abilityIcons.All(IsSquareIllustration) && abilityIcons.Distinct().Count() == abilityIcons.Length,
                "The three Spider Mother abilities each have their own square illustration");
            var poison = Load<StatusEffectConfig>(Configs + "Statuses/Poison.asset");
            Require(playable.baseAttack == bite && bite.StatusOnHit == poison && poison.kind == StatusEffectKind.DamageOverTime &&
                !poison.isPositive && poison.icon != null && poison.activeVfx != null,
                "The starter bite references the authored poison status, icon and visual effect");
            yield return EnterBattleFromTavern(playable, new AttackDefinition[] { bite, brood }, originalSprite);
            Require(run.FindAttack(web) == null && playable.availableAttacks.Contains(web) && !WebAppearsInHud(),
                "The Spider Mother begins without the web in her active loadout and HUD");

            var nearby = Dummy(Vector2.right * .45f);
            yield return Until(() => nearby.Health.Statuses.Active.Any(effect => effect.Config == poison),
                "The equipped bite poisons an enemy in close combat");
            float bitten = nearby.Health.Current;
            Require(Mathf.Abs(nearby.Health.Max - bitten - bite.GetStats(1).damage) < .001f,
                "The bite deals its separate direct hit before the first poison tick");
            Park(nearby.GetComponent<Rigidbody2D>(), (Vector2)hero.Origin.position + Vector2.right * 5f);
            yield return Until(() => nearby.GetComponentsInChildren<VfxEffect>()
                .Any(effect => effect.name == poison.activeVfx.name + "(Clone)"), "The poisoned enemy displays the authored effect");
            yield return Until(() => nearby.Health.Current < bitten, "Poison ticks after the enemy leaves bite range", poison.tickInterval + 1f);
            Require(Mathf.Abs(bitten - nearby.Health.Current - poison.amountPerTick) < .001f,
                "The following health loss matches the authored poison tick");
            nearby.Despawn();

            AttackStats firstWeb = run.GetEffectiveStats(web, 1);
            yield return Choose(web, string.Format(CultureInfo.GetCultureInfo("ru-RU"), "Урон {0:0.##}\nОткат {1:0.##} с",
                firstWeb.damage, firstWeb.cooldown), "Новое", new AttackDefinition[] { bite, web, brood });
            yield return Until(WebAppearsInHud, "Learning the web adds the actual ability icon to the HUD");

            var webTarget = Dummy(Vector2.right * 1.8f);
            yield return Until(() => webTarget.Health.Statuses.Active.Any(effect => effect.Config == web.StatusOnHit),
                "The newly learned web projectile catches an enemy beyond bite range");
            Require(webTarget.Health.Statuses.MovementSpeedMultiplier == 0f &&
                Mathf.Abs(webTarget.Health.Max - webTarget.Health.Current - web.GetStats(1).damage) < .001f,
                "The shared web deals its impact damage and roots the enemy");
            yield return Observe();
            webTarget.Despawn();

            var eggs = new System.Collections.Generic.List<EnemyActor>();
            var hatchlings = new System.Collections.Generic.List<EnemyActor>();
            float interval = brood.GetStats(1).cooldown;
            float firstEggTime = 0f;
            float secondEggTime = 0f;
            spawner.Spawned += TrackBrood;
            try
            {
                yield return Until(() => eggs.Count >= 1,
                    "The playable Spider Mother automatically lays an allied egg without an opponent", interval + 1f);
                yield return Until(() => eggs.Count >= 2,
                    "The playable Spider Mother lays again on the same cooldown without a target", interval + 1f);
                EnemyActor firstEgg = eggs[0];
                EnemyActor secondEgg = eggs[1];
                Require(Mathf.Abs(secondEggTime - firstEggTime - interval) < .1f &&
                    firstEgg != null && !firstEgg.IsDead && secondEgg != null && !secondEgg.IsDead &&
                    Vector2.Distance(firstEgg.Origin.position, secondEgg.Origin.position) > .3f,
                    "The faster timer lays a second visible egg while the first is still intact");

                Vector2 eggPosition = firstEgg.Origin.position;
                int previouslyHatched = hatchlings.Count;
                yield return Until(() => hatchlings.Count >= previouslyHatched + brood.hatchCount,
                    "The playable Spider Mother's egg hatches the authored number of nearby friendly spiders", brood.hatchSeconds + 1f);
                Require(hatchlings.Skip(previouslyHatched).Take(brood.hatchCount)
                    .All(unit => Vector2.Distance(unit.Origin.position, eggPosition) < 1.4f),
                    "The hatchlings arrive around their own egg");
            }
            finally
            {
                spawner.Spawned -= TrackBrood;
            }
            yield return Observe();
            yield return VerifySpiderUpgrades(bite, web, brood);
            yield return VerifySpiderOpening(bite, brood);

            bool WebAppearsInHud() => FindObjectsByType<TakenUpgradeTile>(FindObjectsSortMode.None)
                .Any(tile => new SerializedObject(tile).FindProperty("artwork").objectReferenceValue is Image icon &&
                    icon.enabled && icon.sprite == web.Icon);

            void TrackBrood(EnemyActor unit)
            {
                if (unit.Team != CombatTeam.Player)
                    return;

                if (unit.Config == brood.egg && hero.TargetOrigin == null)
                {
                    if (eggs.Count == 0)
                        firstEggTime = Time.time;
                    else if (eggs.Count == 1)
                        secondEggTime = Time.time;
                    eggs.Add(unit);
                }
                else if (unit.Config == brood.hatchling)
                    hatchlings.Add(unit);
            }
        }

        private IEnumerator VerifySpiderOpening(MeleeAttackDefinition bite, BroodAttackDefinition brood)
        {
            yield return EnterBattle(SpiderMotherAsset);
            var spider = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Spider.asset"));
            spider.maxHealth = 100f;
            spider.movement = EnemyMovement.Stationary;
            spider.sidestep.enabled = false;
            spider.attack = null;
            spider.attacks = Array.Empty<EnemyAttackSlot>();
            EnemyActor[] pack = { Place(spider, new Vector2(.66f, -.3f)), Place(spider, new Vector2(.66f, .3f)),
                Place(spider, new Vector2(1.05f, -.3f)), Place(spider, new Vector2(1.05f, .3f)) };

            yield return Until(() => pack.Any(Poisoned), "The starting bite immediately poisons a close pack", 1f);
            float damage = bite.GetStats(1).damage;
            Require(pack.Count(Poisoned) == 1 + bite.cleaveTargets &&
                pack.Count(unit => Mathf.Approximately(unit.Health.Max - unit.Health.Current, damage)) == 1 &&
                pack.Count(unit => Mathf.Approximately(unit.Health.Max - unit.Health.Current, damage * bite.cleaveStrength)) == bite.cleaveTargets,
                "A single starting bite deals full damage to one spider and reduced damage to two neighbors");

            Require(brood != Attack("SpiderBrood") && brood.firstLayDelay < 1f && hero.MoveSpeed > spider.moveSpeed,
                "The playable Mother starts her clutch early and can retreat from an ordinary spider");
            yield return Until(() => FindObjectsByType<EnemyActor>(FindObjectsSortMode.None)
                    .Any(unit => unit.Config == brood.egg && unit.Team == CombatTeam.Player),
                "The first allied egg appears early in the live battle", 1.5f);

            bool Poisoned(EnemyActor unit) => unit.Health.Statuses.Active.Any(effect => effect.Config == bite.StatusOnHit);
        }

        private IEnumerator VerifySpiderUpgrades(MeleeAttackDefinition bite, WebAttackDefinition web, BroodAttackDefinition brood)
        {
            AttackDefinition[] expectedOffers = { bite, web, brood };
            var cardCulture = CultureInfo.GetCultureInfo("ru-RU");
            AttackStats nextBrood = brood.GetStats(2);
            yield return Choose(brood, string.Format(cardCulture, "Откат {0:0.##} с", nextBrood.cooldown), "Ранг 2", expectedOffers);
            AttackStats nextWeb = web.GetStats(2);
            yield return Choose(web, string.Format(cardCulture, "Урон {0:0.##}\nОткат {1:0.##} с",
                nextWeb.damage, nextWeb.cooldown), "Ранг 2", expectedOffers);

            DespawnAllies();
            yield return ClearArena();
            float firstLayingTime = -1f;
            float secondLayingTime = -1f;
            spawner.Spawned += TrackLaying;
            try
            {
                yield return Until(() => secondLayingTime >= 0f, "The upgraded brood lays two timed clutches",
                    brood.GetStats(1).cooldown + nextBrood.cooldown + 1f);
                Require(nextBrood.cooldown < brood.GetStats(1).cooldown &&
                    Mathf.Abs(secondLayingTime - firstLayingTime - nextBrood.cooldown) < .1f,
                    "The actual brood timer uses the selected rank's shorter cooldown");
            }
            finally
            {
                spawner.Spawned -= TrackLaying;
            }

            DespawnAllies();
            yield return ClearArena();
            float extendedRange = (web.GetStats(1).range + nextWeb.range) * .5f;
            var target = Dummy(Vector2.right * extendedRange);
            ActiveStatusEffect root = null;
            yield return Until(() => (root = target.Health.Statuses.Active.FirstOrDefault(effect => effect.Config == web.StatusOnHit)) != null,
                "The upgraded web reaches farther than the first rank", nextWeb.cooldown + 1f);
            float expectedRoot = web.StatusOnHit.duration * nextWeb.statusDurationMultiplier * web.GetStatusDurationMultiplier(CombatTeam.Player);
            Require(Mathf.Abs(target.Health.Max - target.Health.Current - nextWeb.damage) < .001f &&
                root.RemainingSeconds > web.StatusOnHit.duration && Mathf.Abs(root.RemainingSeconds - expectedRoot) < .1f,
                "The actual web projectile deals the upgraded impact damage and roots for longer");
            yield return Observe();

            void DespawnAllies()
            {
                foreach (EnemyActor unit in FindObjectsByType<EnemyActor>(FindObjectsSortMode.None))
                    if (unit.Team == CombatTeam.Player && !unit.IsDead)
                        unit.Despawn();
            }

            void TrackLaying(EnemyActor unit)
            {
                if (unit.Config != brood.egg || unit.Team != CombatTeam.Player)
                    return;

                if (firstLayingTime < 0f)
                    firstLayingTime = Time.time;
                else if (secondLayingTime < 0f)
                    secondLayingTime = Time.time;
            }
        }

        private IEnumerator AllAbilitiesHero()
        {
            HeroConfig tester = Load<HeroConfig>(AbilityTesterAsset);
            AttackDefinition[] illustrated = { Attack("SpiderVenomBite"), Attack("FoxSprint"), Attack("OgreCharge"), Attack("SpiderFlank") };
            Require(illustrated.Select(attack => attack.displayName).SequenceEqual(new[] { "Ядовитый укус", "Прямой рывок", "Таран", "Боковой манёвр" }) &&
                illustrated.All(attack => IsSquareIllustration(attack.Icon) && !string.IsNullOrWhiteSpace(attack.Description)) &&
                illustrated.Select(attack => attack.Icon).Distinct().Count() == illustrated.Length,
                "The renamed reusable abilities have distinct square icons and a short description of their action");
            var allAbilities = AssetDatabase.FindAssets(string.Empty, new[] { Configs + "Attacks" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AttackDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null).ToHashSet();
            GameCatalog catalog = GameCatalog.Load();
            Require(catalog.StartingHeroes.ElementAt(3) == tester && tester.chooseFromAllAttacks &&
                tester.availableAttacks.Length == allAbilities.Count && allAbilities.SetEquals(tester.availableAttacks),
                "The fourth Tavern hero can choose every authored attack definition");
            yield return EnterBattleFromTavern(tester, new[] { tester.baseAttack });
            var cone = (FireConeAttackDefinition)Attack("FireCone");
            yield return ChooseFromEveryAbility(cone, allAbilities);

            EnemyActor target = Dummy(Vector2.right * 3.8f);
            bool hitByCone = false;
            target.Health.Damaged += damage => hitByCone |= Mathf.Approximately(damage, cone.GetStats(1).damage);
            yield return Until(() => run.FindAttack(cone).CooldownRemainingRatio > 0f, "The hero starts preparing the unlocked cone");
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;
            Vector2 start = hero.Origin.position;
            try
            {
                movement.Publish(Vector2.right);
                yield return Until(() => hero.Origin.position.x > start.x + .28f && GameObject.Find("Fire cone burst") == null,
                    "Holding movement advances the hero while the cone is being prepared");
                Require(GameObject.Find("Fire cone warning") == null, "The hero's cone does not create an enemy attack warning");
                yield return Until(() => hitByCone && GameObject.Find("Fire cone burst") != null &&
                    target.Health.Statuses.Active.Any(effect => effect.Config == cone.StatusOnHit),
                    "The unlocked cone hits and burns an enemy while the hero keeps moving");
                Require(GameObject.Find("Fire cone warning") == null &&
                    Vector2.Distance(GameObject.Find("Fire cone burst").transform.position, hero.Origin.position) < .27f,
                    "The player's cone releases its flames from the position reached during preparation");
            }
            finally
            {
                movement.Publish(Vector2.zero);
            }
            yield return Observe();
            yield return VerifyCreatureBlocking();
            yield return VerifyTesterMovement();
        }

        private IEnumerator VerifyCreatureBlocking()
        {
            yield return EnterBattle(AbilityTesterAsset);
            var heroBody = hero.GetComponent<Rigidbody2D>();
            var heroCollider = hero.GetComponent<Collider2D>();
            Vector2 start = heroBody.position;
            EnemyActor blocker = Dummy(Vector2.right * 2f);
            blocker.enabled = false;
            var blockerBody = blocker.GetComponent<Rigidbody2D>();
            var blockerCollider = blocker.GetComponent<Collider2D>();
            Vector2 blockerStart = blockerBody.position;
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;

            try
            {
                movement.Publish(Vector2.right);
                yield return Until(() => heroCollider.Distance(blockerCollider).distance < .04f,
                    "Walking toward a stationary monster reaches its collision footprint");
                yield return new WaitForSeconds(.3f);
                Require(heroCollider.Distance(blockerCollider).distance >= -.02f &&
                    Vector2.Distance(blockerBody.position, blockerStart) < .02f && heroBody.position.x > start.x + .5f,
                    "Continued movement is blocked by the stationary monster without shoving it");

                float contactY = heroBody.position.y;
                movement.Publish(new Vector2(1f, 1f).normalized);
                yield return Until(() => heroBody.position.y > contactY + .2f,
                    "Diagonal input slides the hero along the stationary monster");
                Require(heroCollider.Distance(blockerCollider).distance >= -.02f &&
                    Vector2.Distance(blockerBody.position, blockerStart) < .02f,
                    "Sliding keeps both footprints separate and the blocker in place");
            }
            finally
            {
                movement.Publish(Vector2.zero);
            }

            yield return ClearArena();
            Park(heroBody, start);

            var obstacle = new GameObject("Movement test obstacle") { layer = LayerMask.NameToLayer("WorldProps") };
            obstacle.transform.position = start + Vector2.right * 2f;
            var wall = obstacle.AddComponent<BoxCollider2D>();
            wall.size = new Vector2(1f, 4f);
            Physics2D.SyncTransforms();
            try
            {
                movement.Publish(Vector2.right);
                yield return Until(() => heroCollider.Distance(wall).distance < .04f,
                    "Walking toward a solid world prop reaches its collision edge");
                yield return new WaitForSeconds(.3f);
                float clearance = heroCollider.Distance(wall).distance;
                Require(clearance is >= -.02f and < .04f && Mathf.Abs(heroBody.linearVelocity.x) < .01f,
                    $"The new movement still stops against solid terrain (clearance {clearance:0.000}, speed {heroBody.linearVelocity.x:0.000})");
            }
            finally
            {
                movement.Publish(Vector2.zero);
                obstacle.SetActive(false);
                Destroy(obstacle);
            }

            Park(heroBody, start);
            hero.enabled = false;

            var chaserData = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            chaserData.movement = EnemyMovement.ChaseHero;
            chaserData.attack = null;
            chaserData.attacks = Array.Empty<EnemyAttackSlot>();
            var chaserCollider = Place(chaserData, Vector2.right * 2f).GetComponent<Collider2D>();
            yield return Until(() => heroCollider.Distance(chaserCollider).distance < .04f,
                "A chasing enemy reaches the stationary hero's footprint");
            yield return new WaitForSeconds(.3f);
            Require(heroCollider.Distance(chaserCollider).distance >= -.02f && Vector2.Distance(heroBody.position, start) < .02f,
                "A walking enemy cannot shove or overlap the stationary hero");

            yield return ClearArena();
            var brood = (BroodAttackDefinition)Attack("SpiderBrood");
            EnemyActor firstEgg = spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Player, start, 1, 4f);
            EnemyActor secondEgg = spawner.TrySpawnHatchery(brood.egg, brood.hatchling, CombatTeam.Player, start, 1, 4f);
            Require(firstEgg != null && secondEgg != null, "Both hatcheries spawn even when they request the same spot as the hero");
            var first = firstEgg.GetComponent<Collider2D>();
            var second = secondEgg.GetComponent<Collider2D>();
            Require(heroCollider.Distance(first).distance >= -.02f && heroCollider.Distance(second).distance >= -.02f &&
                first.Distance(second).distance >= -.02f && Vector2.Distance(heroBody.position, start) < .02f,
                "Two same-frame spawns receive free footprints without relocating the existing hero");
        }

        private IEnumerator VerifyTesterMovement()
        {
            var sprint = (MovementAttackDefinition)Attack("FoxSprint");
            yield return EnterBattle(AbilityTesterAsset, sprint);
            var body = hero.GetComponent<Rigidbody2D>();
            Vector2 start = body.position;
            EnemyActor target = Dummy(Vector2.right * 3f);
            var movement = (Vector2Channel)new SerializedObject(hero).FindProperty("move").objectReferenceValue;
            yield return Until(() => run.FindAttack(sprint).CooldownRemainingRatio > 0f,
                "The hero begins aiming a straight sprint");
            try
            {
                movement.Publish(Vector2.up);
                yield return Until(() => body.position.y > start.y + .15f && body.linearVelocity.y > 0f,
                    "The hero can still walk during the sprint's preparation");
                Require(GameObject.Find("Sprint warning") == null, "A player sprint does not display an enemy ground warning");
            }
            finally
            {
                movement.Publish(Vector2.zero);
            }
            Park(target.GetComponent<Rigidbody2D>(), start + new Vector2(3f, 3f));
            yield return Until(() => body.linearVelocity.x > sprint.charge.speed * .5f,
                "Only the active sprint takes over the hero's movement");
            float laneY = body.position.y;
            yield return Until(() => body.position.x > start.x + sprint.charge.distance - .18f,
                "The hero completes the fixed-length sprint after the target moves sideways");
            yield return Until(() => body.linearVelocity.sqrMagnitude < .01f,
                "The hero stops after the sprint");
            Require(Mathf.Abs(body.position.y - laneY) < .15f &&
                Mathf.Abs(body.position.x - start.x - sprint.charge.distance) < .16f,
                "The straight path and distance stay fixed throughout the actual sprint");
            yield return Observe();

            var charge = (MovementAttackDefinition)Attack("OgreCharge");
            yield return EnterBattle(AbilityTesterAsset, charge);
            body = hero.GetComponent<Rigidbody2D>();
            target = Dummy(Vector2.right * 3f);
            target.enabled = false;
            target.GetComponent<Rigidbody2D>().linearVelocity = Vector2.up * 1.8f;
            yield return Until(() => body.linearVelocity.x > 0f && body.linearVelocity.y > .25f &&
                Mathf.Abs(body.linearVelocity.magnitude - charge.charge.speed) < .1f,
                "The hero's ogre charge uses the authored speed and leads a moving enemy");
            yield return Observe();
            yield return VerifyRamImpact(charge);

            var flank = (MovementAttackDefinition)Attack("SpiderFlank");
            yield return EnterBattle(AbilityTesterAsset, flank);
            body = hero.GetComponent<Rigidbody2D>();
            Camera camera = Camera.main;
            camera.GetComponent<CameraFollow>().enabled = false;
            target = Dummy(new Vector2(3f, .55f));
            yield return Until(() =>
            {
                float x = camera.WorldToViewportPoint(body.position).x;
                return x < 0f || x > 1f;
            }, "The hero's spider maneuver goes beyond one horizontal edge of the original viewport", 7f);
            yield return Until(() => Vector2.Distance(body.position, target.Origin.position) < 1.1f,
                "The same spider maneuver returns from beyond the screen toward the target", 7f);
            yield return Observe();

            yield return EnterBattle(AbilityTesterAsset);
            hero.enabled = false;
            camera = Camera.main;
            var enemyConfig = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            enemyConfig.movement = EnemyMovement.ChaseHero;
            enemyConfig.attack = null;
            enemyConfig.attacks = new[] { new EnemyAttackSlot { definition = flank, rank = 1 } };
            EnemyActor enemy = Place(enemyConfig, new Vector2(3f, .55f));
            yield return Until(() =>
            {
                float x = camera.WorldToViewportPoint(enemy.Origin.position).x;
                return enemy.IsUsingMovementAbility && (x < 0f || x > 1f);
            }, "A regular enemy can use the same flank as an equipped ability", 7f);
            Vector3 offscreen = enemy.Origin.position;
            spawner.TryReturnStraggler();
            Require(Vector3.Distance(enemy.Origin.position, offscreen) < .02f,
                "Straggler relocation respects the flank of an enemy using the shared ability");
            yield return Until(() => Vector2.Distance(enemy.Origin.position, hero.Origin.position) < 1.1f,
                "The enemy returns toward the hero under the same movement logic", 7f);
            yield return Observe();
        }

        private IEnumerator VerifyRamImpact(MovementAttackDefinition ram)
        {
            yield return EnterBattle(AbilityTesterAsset, ram);
            EnemyActor target = Dummy(Vector2.right * 3.2f);
            var targetBody = target.GetComponent<Rigidbody2D>();
            float originalPosition = targetBody.position.x;
            float targetHealth = target.Health.Current;
            float casterHealth = hero.Health.Current;
            yield return Until(() => run.FindAttack(ram).CooldownRemainingRatio > 0f && GameObject.Find("Ram acceleration") == null,
                "The hero prepares the ram before the acceleration effect starts");
            hero.Health.TakeDamage(1f);
            Require(GameObject.Find("Ram warning") == null && !hero.Health.IsInvulnerable &&
                Mathf.Approximately(hero.Health.Current, casterHealth - 1f),
                "Preparing the player ram leaves the caster vulnerable and shows no ground warning");

            yield return Until(() => GameObject.Find("Ram acceleration") != null && GameObject.Find("Ram warning") == null,
                "The hero's ram has its launch and acceleration effect during the actual rush");
            hero.Health.Tick(1f);
            casterHealth = hero.Health.Current;
            hero.Health.TakeDamage(5f);
            Require(hero.Health.IsInvulnerable && Mathf.Approximately(hero.Health.Current, casterHealth),
                "Damage fails while the caster is rushing");
            yield return Until(() => target.Health.Statuses.IsStunned &&
                target.Health.Statuses.Active.Any(effect => effect.Kind == StatusEffectKind.Stun) &&
                target.GetComponentInChildren<StunOrbitVfx>() != null,
                "The contact hit applies the separate stun and displays the stars over the target");
            Require(ram.StatusOnHit != null && ram.StatusOnHit.icon != null && ram.StatusOnHit.activeVfx != null,
                "The stun has its own icon and continuing target effect");
            yield return Until(() => targetBody.position.x > originalPosition + .35f,
                "The contacted target is knocked back along the ram path");
            yield return Until(() => GameObject.Find("Ram acceleration") == null, "The acceleration effect ends with the rush");
            Require(Mathf.Approximately(target.Health.Current, targetHealth - ram.GetStats(1).damage),
                "One rush damages the same target once even across several physics ticks");
            hero.Health.TakeDamage(5f);
            Require(!hero.Health.IsInvulnerable && Mathf.Approximately(hero.Health.Current, casterHealth - 5f),
                "Ram recovery leaves the caster vulnerable again");
            yield return Until(() => !target.Health.Statuses.IsStunned && target.GetComponentInChildren<StunOrbitVfx>() == null,
                "The separate stun and its effect expire on the same timer");
            yield return Observe();
        }

        private IEnumerator ChooseFromEveryAbility(AttackDefinition choice, System.Collections.Generic.HashSet<AttackDefinition> expected)
        {
            var view = FindFirstObjectByType<LevelUpView>();
            hero.GainXP(run.XpToNext);
            yield return Until(() => view.CanChoose, "The all-abilities cards animate into an interactable state");
            Require(Time.timeScale == 0f, "Gameplay remains paused while browsing all eligible abilities");
            var panel = (RectTransform)view.transform.Find("Modal/Upgrade panel");
            var row = panel.Find("Upgrade choices");
            Button previous = panel.Find("Previous page").GetComponent<Button>();
            Button next = panel.Find("Next page").GetComponent<Button>();
            var seen = new System.Collections.Generic.HashSet<AttackDefinition>();
            int commonCards = 0;
            int choicePage = -1;
            int page = 0;
            while (true)
            {
                var cards = row.Cast<Transform>().Where(card => card.gameObject.activeSelf).ToArray();
                Require(cards.Length is >= 1 and <= 3, "Each page reuses the visible upgrade cards");
                foreach (Transform card in cards)
                {
                    string title = card.Find("Title").GetComponent<TMP_Text>().text;
                    Sprite icon = card.Find("Spell icon").GetComponent<Image>().sprite;
                    if (IsCommonUpgradeCard(card))
                    {
                        commonCards++;
                        Require(page == 0 && icon != null, "A common upgrade appears on the first all-abilities page");
                        continue;
                    }
                    AttackDefinition definition = expected.Single(ability => ability.displayName == title && ability.CardArt == icon);
                    Require(seen.Add(definition), "The offer is displayed once across all pages: " + definition.displayName);
                    if (!string.IsNullOrWhiteSpace(definition.Description))
                    {
                        var description = card.Find("Description").GetComponent<TMP_Text>();
                        description.ForceMeshUpdate();
                        Require(description.text.StartsWith(definition.Description.Trim() + "\n", StringComparison.Ordinal) &&
                            description.text.Contains("Откат") && !description.isTextTruncated,
                            "The card fits both the authored behavior and numeric stats: " + definition.displayName);
                    }
                    if (definition == choice)
                        choicePage = page;
                }

                if (!next.isActiveAndEnabled || !next.IsInteractable())
                    break;

                Click(next);
                page++;
                yield return null;
            }
            Require(page > 0 && choicePage >= 0 && seen.SetEquals(expected) && commonCards == 1,
                "Every authored ability and one common upgrade are reachable in the real upgrade UI");
            while (page > choicePage)
            {
                Click(previous);
                page--;
                yield return null;
            }
            var selected = row.Cast<Transform>().Single(card => card.gameObject.activeSelf &&
                card.Find("Title").GetComponent<TMP_Text>().text == choice.displayName);
            Click(selected.GetComponent<Button>());
            yield return Until(() => Time.timeScale == 1f && run.FindAttack(choice)?.Rank == 1,
                "Choosing an ability on a later page adds that exact attack to the hero's equipped loadout");
        }

        private static bool IsSquareIllustration(Sprite sprite) =>
            sprite != null && sprite.rect.width >= 256f && Mathf.Approximately(sprite.rect.width, sprite.rect.height);

        private IEnumerator EnterBattleFromTavern(HeroConfig selected, AttackDefinition[] expected, Sprite expectedIdle = null)
        {
            var mage = Load<HeroConfig>(MageAsset);
            var elf = Load<HeroConfig>(ElfAsset);
            var winged = Load<HeroConfig>(BroodMageAsset);
            var spider = Load<HeroConfig>(SpiderMotherAsset);
            HeroConfig[] previousStarters = { mage, elf, winged };
            HeroConfig[] firstHeroes = { elf, mage, spider };
            GameCatalog catalog = GameCatalog.Load();
            HeroConfig[] roster = catalog.StartingHeroes.ToArray();
            Require(roster.Take(firstHeroes.Length).SequenceEqual(firstHeroes) && !catalog.heroes.Contains(winged),
                "The shared roster lists the Spider Mother third and excludes the retired winged mage");
            ProfileService fresh = GameContext.LoadProfile(catalog, new DemoStorage());
            Require(fresh.Player.Heroes.Select(hero => hero.Config).ToHashSet().SetEquals(roster),
                "A new profile receives only the current starter heroes");

            var previousProfile = new ProfileFactory(previousStarters).Create();
            previousProfile.selectedHeroId = winged.id;
            previousProfile.heroes.Single(hero => hero.id == winged.id).globalLevel = 5;
            var storage = new DemoStorage();
            storage.Save(previousProfile);
            ProfileService profile = GameContext.LoadProfile(catalog, storage);
            Require(profile.Player.SelectedHero.Config == elf && !profile.Player.SelectHero(winged.id) &&
                profile.Player.Heroes.Select(hero => hero.Config).ToHashSet().SetEquals(roster) &&
                storage.Load().heroes.Count(hero => hero.id == spider.id) == 1,
                "The previous profile gains the Spider Mother once and falls back from the retired hero to the Elf");
            Require(storage.Load().selectedHeroId == elf.id && storage.Load().heroes.Single(hero => hero.id == winged.id).globalLevel == 5,
                "The fallback is saved alongside the retired hero's original progression");
            previousProfile.sync.revision = profile.CurrentRevision + 1;
            profile.ReplaceState(previousProfile);
            Require(profile.Player.SelectedHero.Config == elf && !profile.Player.SelectHero(winged.id) &&
                storage.Load().heroes.Single(hero => hero.id == winged.id).globalLevel == 5,
                "A restored profile also replaces the retired selection while preserving its progression");
            UseProfile(profile);

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return WaitForScene("MainMenu");
            var avatar = GameObject.Find("Menu hero").transform;
            Require(context.Flow.OpenTavern(new GameFlowService.HubReturnState(avatar.position.x, Camera.main.transform.position)),
                "The ordinary hub flow opens the Tavern with the migrated profile");
            yield return WaitForScene("Tavern");
            var tavern = FindFirstObjectByType<TavernController>();
            var portraits = FindObjectsByType<TavernPortraitView>(FindObjectsSortMode.None)
                .OrderBy(portrait => portrait.transform.GetSiblingIndex()).ToArray();
            Require(portraits.Select(portrait => portrait.HeroId).SequenceEqual(roster.Select(config => config.id)) &&
                portraits.Select(portrait => portrait.Icon.sprite).SequenceEqual(roster.Select(config => config.portrait)) &&
                portraits.All(portrait => portrait.Icon.sprite != null),
                "The actual Tavern shows the authored portraits in catalog order after loading the old save");
            Canvas.ForceUpdateCanvases();
            var safe = (RectTransform)portraits[0].GetComponentInParent<ScreenSafeArea>().transform;
            foreach (TavernPortraitView portrait in portraits)
            {
                Rect bounds = RectIn((RectTransform)portrait.GetComponentInChildren<Button>().transform, safe);
                Require(safe.rect.Contains(bounds.min) && safe.rect.Contains(bounds.max),
                    $"The Tavern portrait for {portrait.HeroId} fits inside the safe area");
            }
            Click(portraits.Single(portrait => portrait.HeroId == selected.id).GetComponentInChildren<Button>());
            yield return null;
            yield return null;

            var details = FindFirstObjectByType<TavernStatsView>();
            var preview = FindFirstObjectByType<TavernPreviewView>().transform.Find("Visual").GetComponent<SpriteRenderer>();
            Image[] abilityIcons = details.GetComponentsInChildren<Image>();
            Require(profile.Player.SelectedHero.Config == selected &&
                (expectedIdle != null ? preview.sprite == expectedIdle : HasFrame(preview, "idle")) &&
                preview.sharedMaterial == selected.spriteMaterial &&
                details.GetComponentsInChildren<TMP_Text>().Any(label => label.text == selected.displayName) &&
                expected.All(attack => attack.Icon != null && abilityIcons.Any(icon => icon.name == attack.id && icon.sprite == attack.Icon)),
                "The selected hero uses the authored preview and displays the configured starting abilities");
            Button back = SerializedButton(tavern, "backButton");
            VerifyTavernPreview(back);
            yield return Observe();
            Click(back);
            yield return WaitForScene("MainMenu");
            profile.Load();
            Require(profile.Player.SelectedHero.Config == selected && profile.Player.Heroes.Count == roster.Length,
                "The selection survives leaving the Tavern and reloading the saved profile");

            Require(context.Flow.StartGame(), "The normal battle flow starts a run for the saved hero");
            yield return Until(() => HeroActor.Instance != null && HeroActor.Instance.Hero?.Config == selected,
                "The Game scene instantiates the hero selected in the Tavern");
            BindBattle();
            Require(run.StartingAttacks.Select(attack => attack.Definition).SequenceEqual(expected),
                "The real run equips the selected hero's configured starting abilities in order");
            yield return ClearArena();
        }

        private IEnumerator CheckPurchasedHeroUpgrades(HeroConfig mage, HeroConfig elf)
        {
            BindBattle();
            Require(Mathf.Approximately(hero.Health.Max, elf.maxHealth) &&
                Mathf.Approximately(run.StartingAttacks[0].Stats.damage, elf.baseAttack.GetStats(1).damage),
                "The purchase belongs to the mage and does not change the elf's build");

            Require(context.Player.SelectHero(mage.id), "Select the mage from the same saved profile for a new run");
            context.Save();
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Until(() => HeroActor.Instance != null && HeroActor.Instance.Hero?.Id == mage.id,
                "The actual Game scene starts a fresh mage run with the persisted shop upgrades");
            BindBattle();
            AttackInstance starter = run.StartingAttacks[0];
            AttackStats baseStats = starter.Definition.GetStats(1);
            float expectedDamage = baseStats.damage * 1.1f;
            Require(Mathf.Approximately(hero.Health.Max, mage.maxHealth * 1.1f) &&
                Mathf.Approximately(starter.Stats.damage, expectedDamage) &&
                Mathf.Approximately(starter.Stats.cooldown, baseStats.cooldown / 1.08f),
                "The real run receives the purchased extra health, damage and attack cadence");

            yield return ClearArena();
            EnemyActor target = Dummy(new Vector2(0f, 3f));
            yield return Until(() => target.Health.Current < target.Health.Max, "The boosted starting projectile hits in the Game scene");
            Require(Mathf.Abs(target.Health.Max - target.Health.Current - expectedDamage) < .002f,
                "An actual missile deals the increased purchased damage");

            var fireball = Attack("Hero1_Fireball");
            Require(run.AddAttack(fireball) && run.UpgradeAttack(starter.Definition),
                "A later unlock and a rank upgrade use the same run modifiers");
            AttackStats unlockedStats = run.FindAttack(fireball).Stats;
            AttackStats nextRank = starter.Definition.GetStats(2);
            Require(Mathf.Approximately(unlockedStats.damage, fireball.GetStats(1).damage * 1.1f) &&
                Mathf.Approximately(unlockedStats.cooldown, fireball.GetStats(1).cooldown / 1.08f) &&
                Mathf.Approximately(starter.Stats.damage, nextRank.damage * 1.1f) &&
                Mathf.Approximately(starter.Stats.cooldown, nextRank.cooldown / 1.08f),
                "New and upgraded attacks keep the shop bonuses without changing the authored rank");
        }

        private IEnumerator CheckBestiary(ProfileDisplayView profile)
        {
            var navigation = profile.transform.Find("Safe profile navigation");
            var profileTab = navigation.Find("Profile tab").GetComponent<Button>();
            var bestiaryTab = navigation.Find("Bestiary tab").GetComponent<Button>();
            var bestiary = navigation.Find("Bestiary");
            var profileDetails = profile.GetComponentsInChildren<Transform>(true).Single(item => item.name == "Profile panel");
            Require(profileTab.isActiveAndEnabled && bestiaryTab.isActiveAndEnabled && profileDetails.gameObject.activeInHierarchy,
                "The actual Journal opens the player's profile and exposes both tabs");
            Click(bestiaryTab);
            yield return Until(() => bestiary.gameObject.activeInHierarchy && !profileDetails.gameObject.activeInHierarchy,
                "The Bestiary tab opens its actual panel");

            StageConfig stage = Load<StageConfig>(Configs + "Stage_1.asset");
            var generator = new WaveGenerator();
            var waves = Enumerable.Range(1, stage.waveCount).Select(number => generator.Create(number, stage.Waves)).ToArray();
            var enemies = waves.SelectMany(wave => wave.SpawnTable.entries.Select(entry => entry.enemy)
                .Concat(wave.Groups.Concat(wave.ForcedGroups).SelectMany(group => group.entries.Select(entry => entry.enemy))))
                .Where(config => config != null).Distinct().OrderBy(config => config.DangerLevel).ToArray();
            var roster = bestiary.Find("Enemy roster");
            var dossier = bestiary.Find("Enemy dossier");
            var buttons = roster.GetComponentsInChildren<Button>();
            Require(enemies.Length >= 5 && buttons.Length == enemies.Length &&
                new[] { 1, 2, 3, 4, 5 }.All(level => enemies.Any(config => config.DangerLevel == level)),
                "The Bestiary shows the actual Stage roster with authored threat levels from one to five");
            var spider = Load<EnemyConfig>(Configs + "Enemies/Enemy_Spider.asset");
            var firstWave = waves[0];
            Require(enemies.Contains(spider) && firstWave.SpawnTable.entries.Any(entry => entry.enemy == spider && entry.GetWeight(1) > 0f),
                "The Spider is in the Bestiary and can arrive from the edge during wave one");
            var mother = Load<EnemyConfig>(Configs + "Enemies/Enemy_SpiderMother.asset");
            var motherWaves = waves.Where(wave => wave.ForcedGroups.SelectMany(group => group.entries)
                .Any(entry => entry.enemy == mother)).Select(wave => wave.Number);
            Require(enemies.Contains(mother) && motherWaves.SequenceEqual(new[] { 2, 4, 6, 8, 10 }),
                "The forest schedules the Spider Mother from wave two and includes it in the Bestiary");

            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)dossier).GetWorldCorners(corners);
            float dossierTop = corners[1].y;
            ((RectTransform)roster).GetWorldCorners(corners);
            Vector3 rosterMin = corners[0];
            Vector3 rosterMax = corners[2];
            foreach (EnemyConfig config in enemies)
            {
                var button = buttons.Single(row => row.name == "Enemy " + config.name);
                ((RectTransform)button.transform).GetWorldCorners(corners);
                Require(corners[0].x >= rosterMin.x && corners[0].y >= rosterMin.y && corners[0].y > dossierTop &&
                    corners[2].x <= rosterMax.x && corners[2].y <= rosterMax.y + .01f,
                    "The Bestiary portrait fits above the dossier for " + config.displayName);
                Click(button);
                yield return null;
                var enemy = new Enemy(config);
                var currentName = dossier.Find("Enemy name").GetComponent<TMP_Text>();
                var description = dossier.Find("Enemy description").GetComponent<TMP_Text>();
                var illustration = dossier.Find("Enemy illustration").GetComponent<Image>();
                var portrait = button.transform.Find("Enemy portrait").GetComponent<Image>();
                var actualSprite = config.prefab.transform.Find("Visual")?.GetComponent<SpriteRenderer>()?.sprite;
                var stars = dossier.Find("Danger stars");
                Require(currentName.text == config.displayName && description.text == enemy.Description &&
                    !string.IsNullOrWhiteSpace(enemy.Description) && actualSprite != null && illustration.sprite == actualSprite &&
                    portrait.sprite == actualSprite && stars.Cast<Transform>().Count(star => star.gameObject.activeSelf) == enemy.DangerLevel,
                    "The actual dossier shows the authored sprite, description and threat for " + config.displayName);

                Transform abilities = dossier.Find("Enemy abilities");
                var labels = abilities.GetComponentsInChildren<TMP_Text>();
                var icons = abilities.GetComponentsInChildren<Image>();
                Require(enemy.Attacks.Count > 0 && enemy.Attacks.All(attack =>
                        !string.IsNullOrWhiteSpace(attack.Definition.displayName) && attack.Definition.Icon != null &&
                        labels.Any(label => label.text.Contains(attack.Definition.displayName)) &&
                        icons.Any(image => image.sprite == attack.Definition.Icon)),
                    "The dossier lists the live attack names and icons for " + config.displayName);
                yield return Observe();
            }

            var rangeFixture = Copy(enemies[0]);
            rangeFixture.dangerLevel = 0;
            bool lowerClamp = new Enemy(rangeFixture).DangerLevel == 1;
            rangeFixture.dangerLevel = 6;
            Require(lowerClamp && new Enemy(rangeFixture).DangerLevel == 5, "Legacy or out-of-range danger data resolves within the one-to-five range");

            Click(profileTab);
            yield return Until(() => !bestiary.gameObject.activeInHierarchy && profileDetails.gameObject.activeInHierarchy,
                "The Profile tab restores the player's Journal details");
        }

        private IEnumerator Visit(Keyboard keyboard, string landmark, string sceneName)
        {
            var avatar = GameObject.Find("Menu hero");
            var station = GameObject.Find(landmark);
            Require(avatar != null && station != null, "The hub has an authored " + landmark);
            keyboard.MakeCurrent();
            Key direction = station.transform.position.x < avatar.transform.position.x ? Key.LeftArrow : Key.RightArrow;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(direction));
            InputSystem.Update();
            yield return Until(() => SceneManager.GetActiveScene().name == sceneName ||
                avatar != null && station != null && Mathf.Abs(avatar.transform.position.x - station.transform.position.x) < .25f,
                "A real movement input reaches " + landmark, 12f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
            yield return WaitForScene(sceneName);
        }

        private IEnumerator WaitForScene(string name)
        {
            yield return Until(() => SceneManager.GetActiveScene().name == name, "Loaded the actual " + name + " scene");
            yield return null;
            yield return null;
        }

        private static bool NearStation(string name) => Mathf.Abs(GameObject.Find("Menu hero").transform.position.x -
            GameObject.Find(name).transform.position.x) < .65f;

        private IEnumerator Choose(AttackDefinition attack, string description, string status, AttackDefinition[] expectedOffers = null)
        {
            int nextRank = (run.FindAttack(attack)?.Rank ?? 0) + 1;
            var view = FindFirstObjectByType<LevelUpView>();
            while (!TryGainXpWithOffer(offer => offer.Definition == attack))
            {
                int nextLevel = run.Level + 1;
                Require(nextLevel % 3 == 0 || nextLevel % 5 == 0,
                    "The ordinary ability offer remains available outside a milestone level");
                yield return ChooseBuildCommon(view);
            }
            yield return Until(() => view.CanChoose, "The actual level-up cards animate into an interactable state");
            Require(Time.timeScale == 0f, "Gameplay remains paused during the level-up choice");
            var viewport = (RectTransform)view.transform.Find("Modal");
            var panel = (RectTransform)viewport.Find("Upgrade panel");
            Rect panelBounds = RectIn(panel, viewport);
            Require(viewport.rect.Contains(panelBounds.min) && viewport.rect.Contains(panelBounds.max),
                "The enlarged upgrade panel fits the same safe-area layout in the active orientation");
            Transform row = panel.Find("Upgrade choices");
            var visibleCards = row.Cast<Transform>().Where(button => button.gameObject.activeSelf).ToArray();
            Require(visibleCards.Length is 3 or 4 && visibleCards.Any(IsCommonUpgradeCard),
                "The real level-up screen reserves a slot for a common upgrade");
            var skillCards = visibleCards.Where(card => card.name != "Choice 4" && !IsCommonUpgradeCard(card) && !IsClassUpgradeCard(card))
                .SelectMany(VisibleCardChoices).ToArray();
            if (expectedOffers != null)
                Require(skillCards.All(card => expectedOffers.Any(offer =>
                        card.Find("Spell icon").GetComponent<Image>().sprite == offer.CardArt)),
                    "Spider Mother keeps her own attacks among the available skill cards");
            Transform rankSlot = visibleCards.FirstOrDefault(button => button.name == "Choice 4");
            Transform[] ranks = rankSlot != null ? rankSlot.Cast<Transform>().Where(button =>
                button.gameObject.activeSelf && button.name.StartsWith("Rank choice ", StringComparison.Ordinal)).ToArray() : Array.Empty<Transform>();
            if (rankSlot != null && ranks.Length == 0)
                ranks = new[] { rankSlot };
            Transform card = skillCards.Concat(ranks).Single(button =>
                button.Find("Title").GetComponent<TMP_Text>().text == attack.displayName &&
                button.Find("Spell icon").GetComponent<Image>().sprite == attack.CardArt);
            string shownDescription = card.Find("Description").GetComponent<TMP_Text>().text;
            if (ranks.Contains(card))
                shownDescription = System.Text.RegularExpressions.Regex.Replace(shownDescription, @"\d+(?:[,.]\d+)? → ", string.Empty);
            Require(card.Find("Title").GetComponent<TMP_Text>().text == attack.displayName &&
                shownDescription == description &&
                card.Find("Attack status").GetComponent<TMP_Text>().text == status,
                "The actual upgrade card shows the authored name and the effective stats for " + attack.displayName);
            yield return Observe();
            Click(card.GetComponent<Button>());
            yield return Until(() => Time.timeScale == 1f && run.FindAttack(attack)?.Rank == nextRank,
                "The chosen attack rank becomes active and the run resumes");
        }

        private IEnumerator Observe()
        {
            if (!batch)
                yield return new WaitForSecondsRealtime(IsShowcase(scenario) || scenario == MechanicsScenario.Showcases ? 2f : .9f);
        }

        private AttackDefinition DeterministicStatus(AttackDefinition authored, bool stun = false)
        {
            var spell = Copy(authored);
            var status = Copy(authored.StatusOnHit);
            status.applicationChance = 1f;
            if (stun)
                status.stunChancePerTick = 1f;
            var properties = new SerializedObject(spell);
            properties.FindProperty("statusOnHit").objectReferenceValue = status;
            properties.ApplyModifiedPropertiesWithoutUndo();
            return spell;
        }

        private EnemyActor Dummy(Vector2 offset)
        {
            var config = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            config.moveSpeed = 0f;
            config.attack = null;
            config.attacks = Array.Empty<EnemyAttackSlot>();
            EnemyActor enemy = Place(config, offset);
            enemy.Health.SetMax(1200f);
            return enemy;
        }

        private EnemyActor Spawn(string name, Vector2 offset) => Place(Load<EnemyConfig>(Configs + "Enemies/" + name + ".asset"), offset);

        private EnemyActor Place(EnemyConfig asset, Vector2 offset)
        {
            EnemyActor enemy = spawner.Spawn(asset);
            Park(enemy.GetComponent<Rigidbody2D>(), (Vector2)hero.transform.position + offset);
            return enemy;
        }

        private static void Park(Rigidbody2D body, Vector2 position)
        {
            body.interpolation = RigidbodyInterpolation2D.None;
            body.linearVelocity = Vector2.zero;
            body.position = position;
            body.transform.position = new Vector3(position.x, position.y, body.transform.position.z);
            Physics2D.SyncTransforms();
        }

        private static AttackDefinition Attack(string name) => Load<AttackDefinition>(Configs + "Attacks/" + name + ".asset");

        private static Button ButtonNamed(Component owner, string name) => owner.GetComponentsInChildren<Button>().Single(button => button.name == name);

        private static Button SerializedButton(Component owner, string field) =>
            (Button)new SerializedObject(owner).FindProperty(field).objectReferenceValue;

        private static void Click(Button button)
        {
            Require(button != null && button.isActiveAndEnabled && button.IsInteractable(), "The actual button is interactable");
            button.onClick.Invoke();
        }
    }
}
#endif
