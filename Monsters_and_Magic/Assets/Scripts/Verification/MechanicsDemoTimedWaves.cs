#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator TimedWaves()
        {
            yield return EnterBattle(ElfAsset);
            hero.enabled = false;

            var stage = Load<StageConfig>(Configs + "Stage_1.asset");
            var generator = new WaveGenerator();
            var authoredWaves = Enumerable.Range(1, stage.waveCount).Select(number => generator.Create(number, stage.Waves)).ToArray();
            Require(authoredWaves.All(wave => wave.SurviveByTime && Mathf.Approximately(wave.Duration, 60f)) &&
                authoredWaves.Select(wave => wave.SpawnInterval).Distinct().Count() >= 4 &&
                authoredWaves[0].SpawnInterval <= .5f && authoredWaves[0].MaxAlive >= 55 && authoredWaves[^1].MaxAlive >= 122 &&
                stage.Waves.ordinaryPerSpecial == 10 &&
                stage.Waves.portalInterval >= 12f && stage.Waves.portalBatchSize <= 3,
                "The actual forest uses quick one-minute horde waves, rare specialists and small portals");
            Require(stage.Waves.spawnTable.entries.Single(entry => entry.enemy.name == "Enemy_Spider").packSize == 4,
                "The actual forest sends off-screen spiders in groups of four");
            yield return VerifyRadialArrivals(stage.Waves);
            yield return VerifyDenseForestOpening(stage.Waves);
            yield return VerifyTimedPressure(stage.Waves);
            Require(stage.Waves.timedReinforcementReserve == 28 && stage.Waves.TimedEdgeCapacity(55, 0f, 60f) == 55 &&
                stage.Waves.TimedEdgeCapacity(55, 30f, 60f) is > 55 and < 83 && stage.Waves.TimedEdgeCapacity(55, 59f, 60f) == 83,
                "The actual forest releases its extra edge slots over time");
            yield return VerifyTimedReinforcements(stage.Waves);

            var rules = Copy(stage.Waves);
            rules.duration = AnimationCurve.Constant(1f, 2f, 4.7f);
            rules.spawnInterval = AnimationCurve.Linear(1f, .4f, 2f, .32f);
            rules.enemyCount = AnimationCurve.Constant(1f, 2f, 1f);
            rules.maxAlive = AnimationCurve.Constant(1f, 2f, 25f);
            rules.timedReinforcementReserve = 0;
            rules.ordinaryPerSpecial = 0;
            rules.interWaveDelay = .65f;
            rules.portalInterval = 2.2f;
            rules.portalDelay = .6f;
            rules.portalBatchSize = 3;
            rules.modifiers = Array.Empty<WaveModifier>();

            EnemyConfig edgeEnemy = TimedWaveFixture("Enemy_Grunt");
            EnemyConfig portalEnemy = TimedWaveFixture("Enemy_Spider");
            rules.spawnTable = Copy(rules.spawnTable);
            var edgeEntry = new EnemySpawnEntry { enemy = edgeEnemy };
            rules.spawnTable.entries = new[] { edgeEntry };
            var group = Copy(stage.Waves.groups[0]);
            group.entries = new[] { new SpawnGroupEntry { enemy = portalEnemy, count = 12 } };
            group.weight = AnimationCurve.Constant(1f, 2f, 1f);
            rules.groups = new[] { group };

            var arrivals = new List<(int Wave, bool Portal, float Time, bool Outside, EnemyActor Enemy, Vector2 Position)>();
            var ended = new List<int>();
            EnemyActor survivor = null;
            float survivorHealth = 0f;
            var friendlyShell = Load<EnemyConfig>(Configs + "Enemies/Enemy_SpiderEgg.asset");
            BroodAttackDefinition brood = (BroodAttackDefinition)Attack("SpiderBrood");
            EnemyConfig friendlyHatchling = Copy(brood.hatchling);
            friendlyHatchling.moveSpeed = 0f;
            friendlyHatchling.attack = null;
            friendlyHatchling.attacks = Array.Empty<EnemyAttackSlot>();
            EnemyActor allyEgg = spawner.TrySpawnHatchery(friendlyShell, friendlyHatchling, CombatTeam.Player,
                hero.Origin.position + Vector3.left * 3f, 1, 5.2f);
            Require(allyEgg != null, "A friendly egg is alive before the first timed wave");

            spawner.Spawned += Track;
            manager.Waves.WaveCompleted += CheckDeadline;
            try
            {
                manager.Waves.Initialize(rules, 2);
                Require(arrivals.Count == 0 && !spawner.HasActivePortal, "Starting the wave schedules its first arrival without an instant burst");
                yield return Until(() => arrivals.Count >= 3, "The stream crosses a one-enemy legacy quota before the first portal");
                Require(arrivals.All(item => !item.Portal && item.Outside) &&
                    arrivals.Zip(arrivals.Skip(1), (a, b) => b.Time - a.Time).All(gap => gap >= .36f) &&
                    manager.Waves.IsRunning && !spawner.HasActivePortal,
                    "Early arrivals enter from outside the camera one at a time at the configured cadence");

                var hud = FindFirstObjectByType<HUDView>();
                Transform FindObjective(string name) => hud.GetComponentsInChildren<Transform>(true).Single(item => item.name == name);
                Transform timer = FindObjective("timer objective");
                Transform flag = FindObjective("wave objective");
                Transform skull = FindObjective("kill objective");
                Require(timer.gameObject.activeInHierarchy && flag.gameObject.activeInHierarchy && !skull.gameObject.activeInHierarchy &&
                    timer.GetComponentInChildren<TMP_Text>().text.StartsWith("00:", StringComparison.Ordinal),
                    "The live HUD displays the wave clock and the remaining waves");
                Canvas.ForceUpdateCanvases();
                var objectivePanel = (RectTransform)timer.parent;
                Require(!RectIn((RectTransform)timer, objectivePanel).Overlaps(RectIn((RectTransform)flag, objectivePanel)),
                    "The time and wave indicators occupy separate places on the HUD");
                float? timeBeforePause = manager.Waves.RemainingWaveTime;
                Time.timeScale = 0f;
                yield return new WaitForSecondsRealtime(.18f);
                Require(manager.Waves.RemainingWaveTime == timeBeforePause, "The wave clock stops while the game is paused");
                Time.timeScale = 1f;

                yield return Until(() => spawner.HasActivePortal, "A real portal opens later during the stream");
                var portal = GameObject.Find("PortalSpawn(Clone)");
                Require(portal != null && manager.Waves.RemainingWaveTime < 2.6f, "The portal has its authored preview after the opening section");
                Vector3 portalPosition = portal.transform.position;
                var body = hero.GetComponent<Rigidbody2D>();
                Vector2 beforeMove = body.position;
                Park(body, beforeMove + Vector2.up * 1.4f);
                yield return new WaitForSeconds(.14f);
                Require(portal != null && Vector3.Distance(portalPosition, portal.transform.position) < .02f,
                    "A warning portal stays where it opened while the hero moves");
                Park(body, beforeMove);
                yield return Until(() => arrivals.Count(item => item.Wave == 1 && item.Portal) >= 3,
                    "The portal releases three opponents out of the twelve-member group");
                yield return Until(() => arrivals.Any(item => item.Wave == 1 && !item.Portal && item.Time > 2.5f),
                    "Ordinary edge arrivals continue later in the same wave");

                yield return Until(() => manager.Waves.RemainingWaveTime is > 0f and < .26f && !spawner.HasActivePortal,
                    "The first wave is about to reach its deadline");
                Require(spawner.AliveCount > 0 && spawner.SpawnTimedPortal(group, 1) == 1,
                    "Hostiles and a queued portal are still active before the deadline");
                survivor = arrivals.First(item => !item.Portal).Enemy;
                survivor.Health.TakeDamage(2f);
                survivorHealth = survivor.Health.Current;
                var crystalPrefab = (CrystalPickup)new SerializedObject(manager).FindProperty("crystalPickupPrefab").objectReferenceValue;
                CrystalPickup distantCrystal = Instantiate(crystalPrefab, hero.Origin.position + Vector3.right * 12f, Quaternion.identity);
                distantCrystal.Initialize(run, 4);
                yield return Until(() => manager.Waves.IsClearingTimedWave, "Zero on the timer starts the clearance phase");
                int arrivalsAtCutoff = arrivals.Count;
                Vector2 far = (Vector2)hero.Origin.position + Vector2.right * 36f;
                var survivorBody = survivor.GetComponent<Rigidbody2D>();
                Park(survivorBody, far);
                yield return new WaitForSeconds(.45f);
                Require(ended.Count == 0 && manager.Waves.CurrentWave.Number == 1 && manager.Waves.RemainingWaves == 2 &&
                    manager.Waves.RemainingWaveTime == 0f && manager.Waves.RemainingEnemies > 0 &&
                    !spawner.HasActivePortal && arrivals.Count == arrivalsAtCutoff && run.CrystalsCollected == 0 &&
                    survivor != null && survivor.isActiveAndEnabled && survivor.Health.Current == survivorHealth,
                    "Expiry preserves wounded and distant survivors, stops all wave arrivals, and waits to sweep rewards");
                Require(!timer.gameObject.activeInHierarchy && skull.gameObject.activeInHierarchy && flag.gameObject.activeInHierarchy,
                    "The HUD switches from the timer to the number of enemies left to defeat");
                KillHostiles(survivor);
                Require(manager.Waves.IsClearingTimedWave && manager.Waves.RemainingEnemies == 1 && manager.Waves.RemainingWaves == 2,
                    "The last enemy keeps the wave open");
                yield return Until(() => Vector2.Distance(far, survivorBody.position) > 10f,
                    "The last distant enemy is brought back toward the fight");
                survivor.Health.TakeDamage(survivor.Health.Current, DamageType.Magical);
                yield return Until(() => ended.Count == 1 && run.CrystalsCollected > 0,
                    "Defeating the last enemy completes the wave and sweeps the distant reward");
                Require(!timer.gameObject.activeInHierarchy && skull.GetComponentInChildren<TMP_Text>().text == "0",
                    "During the transition, the cleared HUD count stays at zero until the next clock starts");

                yield return Until(() => manager.Waves.CurrentWave.Number == 2, "The next wave starts automatically");
                Require(Mathf.Approximately(manager.Waves.CurrentWave.SpawnInterval, .32f) && manager.Waves.RemainingWaves == 1,
                    "The next wave starts its own countdown only after clearance");
                yield return Until(() => arrivals.Count(item => item.Wave == 2 && !item.Portal) >= 4,
                    "The next wave spawns an edge pack in one scheduled arrival");
                var pack = arrivals.Where(item => item.Wave == 2 && !item.Portal).Take(4).ToArray();
                Require(pack.All(item => item.Outside && item.Time == pack[0].Time && Vector2.Distance(item.Position, pack[0].Position) < 4f),
                    "The whole pack arrives together in a tight off-screen formation");
                yield return Until(() => FindObjectsByType<EnemyActor>(FindObjectsSortMode.None)
                        .Any(enemy => enemy.Team == CombatTeam.Player && enemy.Config == friendlyHatchling),
                    "The friendly egg still hatches across the wave transition");

                yield return Until(() => manager.Waves.IsClearingTimedWave && manager.Waves.CurrentWave.Number == 2,
                    "The final timer also waits for the remaining enemies", 6f);
                Require(manager.Completion == null && spawner.AliveCount > 0 && run.State == RunState.Active,
                    "Victory waits for actual clearance");
                EnemyConfig shaman = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Shaman.asset"));
                shaman.xpReward = 0;
                EnemyActor lastShaman = Place(shaman, Vector2.right * 5f);
                KillHostiles(lastShaman);
                float initialDistance = Vector2.Distance(lastShaman.Origin.position, hero.Origin.position);
                yield return Until(() => Vector2.Distance(lastShaman.Origin.position, hero.Origin.position) < initialDistance - .25f,
                    "With no allies left, the last Shaman approaches the hero during clearance");
                lastShaman.Health.TakeDamage(lastShaman.Health.Current * 2f, DamageType.Magical);
                yield return Until(() => manager.Completion != null, "The final kill after the clock opens the victory result");
                Require(ended.SequenceEqual(new[] { 1, 2 }) && run.State == RunState.Won && spawner.AliveCount == 0,
                    "Both waves completed on clearance");
            }
            finally
            {
                spawner.Spawned -= Track;
                manager.Waves.WaveCompleted -= CheckDeadline;
                Time.timeScale = 1f;
            }

            yield return VerifyTimedSpecialMix();

            void Track(EnemyActor enemy)
            {
                if (enemy.Team != CombatTeam.Enemy)
                    return;
                Vector3 point = Camera.main.WorldToViewportPoint(enemy.Origin.position);
                bool outside = point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f;
                float age = manager.Waves.CurrentWave.Duration - manager.Waves.RemainingWaveTime.GetValueOrDefault();
                arrivals.Add((manager.Waves.CurrentWave.Number, enemy.Config == portalEnemy, age, outside, enemy, enemy.Origin.position));
            }

            void CheckDeadline(WaveState wave)
            {
                ended.Add(wave.Number);
                Require(manager.Waves.RemainingWaveTime == 0f && spawner.OccupiedCount == 0 && !spawner.HasActivePortal,
                    "The wave completion event fires only when the battlefield is clear");
                if (wave.Number == 1)
                    edgeEntry.packSize = 4;
                if (wave.Number == 2)
                {
                    hero.Health.TakeDamage(hero.Health.Max * 2f);
                    Require(!hero.Health.IsDead, "Survival at the last deadline protects the completed result during pickup travel");
                }
            }

            void KillHostiles(EnemyActor except = null)
            {
                foreach (EnemyActor enemy in FindObjectsByType<EnemyActor>(FindObjectsSortMode.None))
                    if (enemy != except && enemy.Team == CombatTeam.Enemy && !enemy.IsDead)
                        enemy.Health.TakeDamage(enemy.Health.Current * 2f, DamageType.Magical);
            }

            EnemyConfig TimedWaveFixture(string name)
            {
                EnemyConfig config = Copy(Load<EnemyConfig>(Configs + "Enemies/" + name + ".asset"));
                config.moveSpeed = 0f;
                config.attack = null;
                config.attacks = Array.Empty<EnemyAttackSlot>();
                config.xpReward = 0;
                return config;
            }
        }

        private IEnumerator VerifyDenseForestOpening(WaveRules rules)
        {
            int ordinary = 0;
            int special = 0;
            void Record(EnemyActor enemy)
            {
                if (enemy.Team != CombatTeam.Enemy)
                    return;
                if (enemy.Config.isSpecial)
                    special++;
                else
                    ordinary++;
            }

            spawner.Spawned += Record;
            hero.Health.SetInvulnerability(this, true);
            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = batch ? 3f : 1f;
                manager.Waves.Initialize(rules, 1);
                yield return Until(() => manager.Waves.RemainingWaveTime <= 50f,
                    "The actual Forest completes the opening ten seconds", 13f);
                Require(ordinary >= 42 && special >= 3 && special <= ordinary / rules.ordinaryPerSpecial &&
                    spawner.OccupiedCount <= manager.Waves.CurrentWave.MaxAlive,
                    $"The actual opening delivers a dense horde within capacity ({ordinary} ordinary, {special} special)");
            }
            finally
            {
                Time.timeScale = previousScale;
                hero.Health.SetInvulnerability(this, false);
                spawner.Spawned -= Record;
            }
            yield return ClearArena();
        }

        private IEnumerator VerifyTimedPressure(WaveRules rules)
        {
            spawner.Configure(rules);
            var heroBody = hero.GetComponent<Rigidbody2D>();
            heroBody.linearVelocity = Vector2.right * 3f;
            Vector2 origin = hero.Origin.position;
            EnemyConfig grunt = Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset");
            EnemyActor leading = null;
            spawner.Spawned += TrackLeading;
            try
            {
                Require(spawner.SpawnEdgePack(new EnemySpawnEntry { enemy = grunt }, 1) == 1 &&
                    leading != null && leading.Origin.position.x > origin.x && Outside(leading.Origin.position),
                    "With the hero moving, a timed reinforcement enters ahead from beyond the screen");
            }
            finally
            {
                spawner.Spawned -= TrackLeading;
            }

            EnemyActor rear = spawner.Spawn(grunt);
            Park(rear.GetComponent<Rigidbody2D>(), origin + Vector2.left * 24f);
            rear.Health.TakeDamage(2f, DamageType.Magical);
            float wounded = rear.Health.Current;
            int alive = spawner.AliveCount;
            spawner.RefreshTimedPressure();
            Require(rear.Origin.position.x > origin.x && Outside(rear.Origin.position) && rear.Health.Current == wounded &&
                spawner.AliveCount == alive, "At capacity, a distant pursuer returns ahead with its existing health and identity");
            heroBody.linearVelocity = Vector2.zero;
            yield return ClearArena();

            EnemySpawnEntry twoSidedGrunts = rules.spawnTable.entries.Single(entry => entry.enemy == grunt);
            var edges = new HashSet<int>();
            int occupiedBeforePack = spawner.OccupiedCount;
            spawner.Spawned += TrackEdge;
            try
            {
                Require(twoSidedGrunts.packSize == 3 && twoSidedGrunts.splitAcrossEdges,
                    "The forest config sends ordinary grunts from two edges");
                int spawned = spawner.SpawnEdgePack(twoSidedGrunts, 2);
                Require(spawned == 2 && spawner.OccupiedCount - occupiedBeforePack == 2,
                    "The two-sided pack respects the remaining two spawn slots");
                Require(edges.Count == 2, "The two spawned enemies enter from different offscreen edges");
            }
            finally
            {
                spawner.Spawned -= TrackEdge;
            }
            yield return ClearArena();

            void TrackLeading(EnemyActor enemy) => leading = enemy;

            void TrackEdge(EnemyActor enemy)
            {
                Vector3 viewport = Camera.main.WorldToViewportPoint(enemy.Origin.position);
                if (viewport.x < 0f) edges.Add(0);
                else if (viewport.x > 1f) edges.Add(1);
                else if (viewport.y < 0f) edges.Add(2);
                else if (viewport.y > 1f) edges.Add(3);
            }

            static bool Outside(Vector3 position)
            {
                Vector3 point = Camera.main.WorldToViewportPoint(position);
                return point.x < 0f || point.x > 1f || point.y < 0f || point.y > 1f;
            }
        }

        private IEnumerator VerifyTimedReinforcements(WaveRules source)
        {
            var rules = Copy(source);
            rules.duration = AnimationCurve.Constant(1f, 1f, 2.8f);
            rules.spawnInterval = AnimationCurve.Constant(1f, 1f, .12f);
            rules.maxAlive = AnimationCurve.Constant(1f, 1f, 1f);
            rules.timedReinforcementReserve = 2;
            rules.ordinaryPerSpecial = 0;
            rules.portalInterval = 0f;
            rules.modifiers = Array.Empty<WaveModifier>();
            rules.spawnTable = Copy(rules.spawnTable);
            var stationary = Copy(Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset"));
            stationary.movement = EnemyMovement.Stationary;
            stationary.attacks = Array.Empty<EnemyAttackSlot>();
            stationary.attack = null;
            rules.spawnTable.entries = new[] { new EnemySpawnEntry { enemy = stationary } };

            manager.Waves.Initialize(rules, 1);
            yield return Until(() => spawner.AliveCount == 1, "A short wave fills its ordinary first slot");
            yield return new WaitForSeconds(.4f);
            Require(spawner.AliveCount == 1, "The wave keeps its opening capacity before the reinforcement slots unlock");
            yield return Until(() => spawner.AliveCount == 3 && !manager.Waves.IsClearingTimedWave,
                "The same live wave continues to spawn as its reinforcement slots unlock");
            yield return ClearArena();
        }
    }
}
#endif
