#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonstersAndMagic.Verification
{
    public enum MechanicsScenario
    {
        Missile, Fireball, FrostProjectile, Lightning, Nova, Elf, Enemies, Spider, SpiderBrood, AlliedBrood, SpiderDeaths, SpiderFoxCombo,
        Rewards, Hub, WingedMage, PlayableSpiderMother, AllAbilitiesHero, GeneralUpgrades, XpDrops, BuildTalents, TimedWaves, All,
        HeroElfShowcase, HeroMageShowcase, HeroSpiderShowcase,
        SynergyShieldCounter, SynergyGuardSpin, SynergyFrostLightning, SynergyFrostFireball, SynergyBroodWeb, SynergyWebBite,
        MonsterShaman, MonsterBrood, MonsterSpiderFox, MonsterOgreFire, Showcases,
        HatchlingGrowth, WebBuild, SpiderBuilds, ProgressionThirty, Progression, Branching
    }

    public sealed partial class MechanicsDemoSession : MonoBehaviour
    {
        public const string ScenarioKey = "MonstersAndMagic.Mechanics.Scenario";
        public const string ReportKey = "MonstersAndMagic.Mechanics.Report";
        public const string BatchKey = "MonstersAndMagic.Mechanics.Batch";
        public const string ExitCodeKey = "MonstersAndMagic.Mechanics.ExitCode";
        private const string Configs = "Assets/Configs/";
        private const string MageAsset = Configs + "Hero_WingedMage.asset";
        private const string ElfAsset = Configs + "Hero_Default.asset";
        private const string SpiderMotherAsset = Configs + "Hero_SpiderMother.asset";
        private const string BroodMageAsset = Configs + "Hero_BroodMage.asset";
        private const string AbilityTesterAsset = Configs + "Hero_AbilityTester.asset";

        private readonly List<ScriptableObject> fixtures = new();
        private readonly List<string> exceptions = new();
        private GameContext context;
        private Action restoreHubInput;
        private MechanicsScenario scenario;
        private bool batch;
        private string demoTitle;
        private GUIStyle demoTitleStyle;
        private string reportPath;
        private HeroActor hero;
        private RunManager manager;
        private EnemySpawner spawner;
        private Run run;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartRequestedSession()
        {
            if (!Enum.TryParse(SessionState.GetString(ScenarioKey, ""), out MechanicsScenario requested))
                return;

            SessionState.EraseString(ScenarioKey);
            var owner = new GameObject("Mechanics demo session");
            DontDestroyOnLoad(owner);
            var session = owner.AddComponent<MechanicsDemoSession>();
            session.scenario = requested;
            session.batch = SessionState.GetBool(BatchKey, false);
            session.reportPath = SessionState.GetString(ReportKey, "");
            var profileRoot = new GameObject("Isolated demo profile");
            profileRoot.SetActive(false);
            profileRoot.transform.SetParent(owner.transform);
            session.context = profileRoot.AddComponent<GameContext>();
            var sync = profileRoot.AddComponent<CloudSyncService>();
            typeof(GameContext).GetField("cloudSync", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(session.context, sync);
            typeof(GameContext).GetProperty(nameof(GameContext.Instance)).SetValue(null, session.context);
            session.ResetProfile(Load<HeroConfig>(MageAsset));
        }

        private IEnumerator Start()
        {
            Application.logMessageReceived += RecordException;
            var results = new List<CaseResult>();
            var cases = Enum.GetValues(typeof(MechanicsScenario)).Cast<MechanicsScenario>();
            var requested = scenario switch
            {
                MechanicsScenario.All => cases.Where(item => item < MechanicsScenario.All || IsSpiderBuild(item) ||
                    item is MechanicsScenario.ProgressionThirty or MechanicsScenario.Branching),
                MechanicsScenario.Showcases => cases.Where(IsShowcase),
                MechanicsScenario.SpiderBuilds => cases.Where(IsSpiderBuild),
                MechanicsScenario.Progression => new[] { MechanicsScenario.ProgressionThirty, MechanicsScenario.XpDrops, MechanicsScenario.Rewards },
                _ => new[] { scenario }
            };
            foreach (MechanicsScenario item in requested)
            {
                Time.timeScale = 1f;
                var result = new CaseResult { name = item.ToString() };
                results.Add(result);
                Debug.Log($"[Mechanics] Starting {item}");
                yield return Execute(CreateCase(item), result);
                Debug.Log($"[Mechanics] {(result.passed ? "PASS" : "FAIL")} {item}: {result.detail}");
            }
            int failures = results.Count(result => !result.passed);
            if (!string.IsNullOrEmpty(reportPath))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                    File.WriteAllText(reportPath, JsonUtility.ToJson(new Report { passed = failures == 0, cases = results.ToArray() }, true));
                    Debug.Log($"[Mechanics] {results.Count - failures}/{results.Count} passed. Report {reportPath}");
                }
                catch (Exception failure)
                {
                    failures++;
                    Debug.LogError($"[Mechanics] Could not write {reportPath}: {failure.Message}");
                }
            }
            SessionState.SetInt(ExitCodeKey, failures == 0 ? 0 : 1);
            if (batch)
                EditorApplication.isPlaying = false;
        }

        private IEnumerator Execute(IEnumerator test, CaseResult result)
        {
            int initialExceptions = exceptions.Count;
            var steps = new Stack<IEnumerator>();
            steps.Push(test);
            while (steps.Count > 0)
            {
                IEnumerator step = steps.Peek();
                object current;
                try
                {
                    if (!step.MoveNext())
                    {
                        (steps.Pop() as IDisposable)?.Dispose();
                        continue;
                    }
                    current = step.Current;
                }
                catch (Exception failure)
                {
                    result.detail = failure.ToString();
                    while (steps.Count > 0)
                        (steps.Pop() as IDisposable)?.Dispose();
                    yield break;
                }
                if (current is IEnumerator nested)
                    steps.Push(nested);
                else
                    yield return current;
            }
            result.passed = initialExceptions == exceptions.Count;
            result.detail = result.passed ? "All runtime assertions passed" : string.Join("\n", exceptions.Skip(initialExceptions));
        }

        private void RecordException(string message, string stack, LogType type)
        {
            if (type == LogType.Exception)
                exceptions.Add(message + "\n" + stack);
        }

        private static bool IsShowcase(MechanicsScenario item) => item > MechanicsScenario.All && item < MechanicsScenario.Showcases;

        private static bool IsSpiderBuild(MechanicsScenario item) => item > MechanicsScenario.Showcases && item < MechanicsScenario.SpiderBuilds;

        private void ShowDemoTitle(string title)
        {
            demoTitle = title;
            Debug.Log("[Mechanics] " + title);
        }

        private void OnGUI()
        {
            if (batch || string.IsNullOrEmpty(demoTitle))
                return;

            demoTitleStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            demoTitleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .027f), 17, 36);
            GUI.Label(new Rect(0f, Screen.height * .075f, Screen.width, demoTitleStyle.fontSize * 2f), demoTitle, demoTitleStyle);
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= RecordException;
            restoreHubInput?.Invoke();
            Time.timeScale = 1f;
            foreach (ScriptableObject fixture in fixtures)
                Destroy(fixture);
        }

        private void ResetProfile(HeroConfig selected)
        {
            HeroConfig other = Load<HeroConfig>(selected.id == "hero_default" ? MageAsset : ElfAsset);
            HeroConfig[] heroes = { selected, other };
            var profile = new ProfileService(new DemoStorage(), new ProfileFactory(heroes), heroes.ToDictionary(asset => asset.id));
            profile.Load();
            UseProfile(profile);
        }

        private void UseProfile(ProfileService profile)
        {
            SetContextProperty(nameof(GameContext.Profile), profile);
            var theme = Load<GameUiTheme>("Assets/Prefabs/UI/Common/Game UI Theme.asset");
            SetContextProperty(nameof(GameContext.Flow), new GameFlowService(profile, "MainMenu", "Game", theme));
            SetContextProperty(nameof(GameContext.RunCompletion), new RunCompletionService(profile));
        }

        private void SetContextProperty(string name, object value) => typeof(GameContext).GetProperty(name).SetValue(context, value);

        private IEnumerator EnterBattle(string heroPath, AttackDefinition weapon = null, bool keepWaves = false)
        {
            var config = Load<HeroConfig>(heroPath);
            if (weapon != null)
            {
                config = Copy(config);
                config.baseAttack = weapon;
                config.startingAttacks = Array.Empty<AttackDefinition>();
            }
            ResetProfile(config);
            yield return SceneManager.LoadSceneAsync("Game");
            yield return Until(() => FindFirstObjectByType<RunManager>()?.CurrentRun != null, "The Game scene initialized its authored run");
            BindBattle();
            if (!keepWaves)
                yield return ClearArena();
        }

        private void BindBattle()
        {
            manager = FindFirstObjectByType<RunManager>();
            spawner = FindFirstObjectByType<EnemySpawner>();
            hero = HeroActor.Instance;
            run = manager.CurrentRun;
        }

        private IEnumerator ClearArena()
        {
            manager.Waves.Stop();
            spawner.Stop();
            foreach (EnemyActor enemy in FindObjectsByType<EnemyActor>(FindObjectsSortMode.None))
            {
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            foreach (Projectile projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            {
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
            yield return null;
        }

        private IEnumerator Until(Func<bool> condition, string message, float seconds = 5f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Require(condition(), message);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
            Debug.Log("[Mechanics] " + message);
        }

        private T Copy<T>(T source) where T : ScriptableObject
        {
            T fixture = Instantiate(source);
            fixtures.Add(fixture);
            return fixture;
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
            ?? throw new InvalidOperationException($"Missing authored asset {path}");

        private sealed class DemoStorage : ILocalStorage<ProfileState>
        {
            private string saved;
            public bool Exists => saved != null;
            public ProfileState Load() => JsonUtility.FromJson<ProfileState>(saved);
            public void Save(ProfileState state) => saved = JsonUtility.ToJson(state);
        }

        [Serializable] private sealed class Report { public bool passed; public CaseResult[] cases; }
        [Serializable] private sealed class CaseResult { public string name; public bool passed; public string detail; }
    }
}
#endif
