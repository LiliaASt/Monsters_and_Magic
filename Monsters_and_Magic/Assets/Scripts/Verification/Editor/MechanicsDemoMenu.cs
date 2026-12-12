using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    [InitializeOnLoad]
    public static class MechanicsDemoMenu
    {
        private const string Menu = "Monsters and Magic/Демонстрации/";
        private const string PreviousSceneKey = "MonstersAndMagic.Mechanics.PreviousScene";
        private const string ActiveKey = "MonstersAndMagic.Mechanics.Active";
        private const string DeadlineKey = "MonstersAndMagic.Mechanics.Deadline";

        static MechanicsDemoMenu()
        {
            EditorApplication.playModeStateChanged += RestoreEditor;
            EditorApplication.update += CheckBatchDeadline;
        }

        [MenuItem(Menu + "Герои/Воин")] private static void HeroElf() => Launch(MechanicsScenario.HeroElfShowcase);
        [MenuItem(Menu + "Герои/Маг")] private static void HeroMage() => Launch(MechanicsScenario.HeroMageShowcase);
        [MenuItem(Menu + "Герои/Мать пауков")] private static void HeroSpider() => Launch(MechanicsScenario.HeroSpiderShowcase);

        [MenuItem(Menu + "Синергии/Воин — щит и ответный взмах")] private static void ShieldCounter() => Launch(MechanicsScenario.SynergyShieldCounter);
        [MenuItem(Menu + "Синергии/Воин — щит и круг клинков")] private static void GuardSpin() => Launch(MechanicsScenario.SynergyGuardSpin);
        [MenuItem(Menu + "Синергии/Маг — нова и цепная молния")] private static void FrostLightning() => Launch(MechanicsScenario.SynergyFrostLightning);
        [MenuItem(Menu + "Синергии/Маг — нова и огненный шар")] private static void FrostFireball() => Launch(MechanicsScenario.SynergyFrostFireball);
        [MenuItem(Menu + "Синергии/Мать пауков — паутина и кладка")] private static void BroodWeb() => Launch(MechanicsScenario.SynergyBroodWeb);
        [MenuItem(Menu + "Синергии/Мать пауков — паутина и укус")] private static void WebBite() => Launch(MechanicsScenario.SynergyWebBite);

        [MenuItem(Menu + "Монстры/Шаман — регенерация союзника")] private static void Shaman() => Launch(MechanicsScenario.MonsterShaman);
        [MenuItem(Menu + "Монстры/Паучиха — кладка и вылупление")] private static void EnemyBrood() => Launch(MechanicsScenario.MonsterBrood);
        [MenuItem(Menu + "Монстры/Мать пауков и лисичка — паутина и толчок")] private static void SpiderAndFox() => Launch(MechanicsScenario.MonsterSpiderFox);
        [MenuItem(Menu + "Монстры/Громила и огнедых — таран, стан и горение")] private static void OgreAndFire() => Launch(MechanicsScenario.MonsterOgreFire);

        [MenuItem("Monsters and Magic/Проверки/Все сценарии")] private static void All() => Launch(MechanicsScenario.All);
        [MenuItem("Monsters and Magic/Проверки/Волны")] private static void TimedWaves() => Launch(MechanicsScenario.TimedWaves);
        [MenuItem("Monsters and Magic/Проверки/Билды Матери пауков")] private static void SpiderBuilds() => Launch(MechanicsScenario.SpiderBuilds);
        [MenuItem("Monsters and Magic/Проверки/Прокачка до 30 уровня")] private static void Progression() => Launch(MechanicsScenario.Progression);
        [MenuItem("Monsters and Magic/Проверки/Развилки прокачки")] private static void Branching() => Launch(MechanicsScenario.Branching);

        // The Play Mode suite stops the editor itself when the report has been written.
        public static void Verify() => VerifyScenario(MechanicsScenario.All);

        public static void VerifyBuilds() => VerifyScenario(MechanicsScenario.BuildTalents);

        public static void VerifyTimedWaves() => VerifyScenario(MechanicsScenario.TimedWaves);

        public static void VerifyShowcases() => VerifyScenario(MechanicsScenario.Showcases);

        public static void VerifySpiderBuilds() => VerifyScenario(MechanicsScenario.SpiderBuilds);

        public static void VerifyProgression() => VerifyScenario(MechanicsScenario.Progression);

        public static void VerifyBranching() => VerifyScenario(MechanicsScenario.Branching);

        private static void VerifyScenario(MechanicsScenario scenario)
        {
            try
            {
                Launch(scenario, true);
            }
            catch (Exception failure)
            {
                Debug.LogException(failure);
                EditorApplication.Exit(1);
            }
        }

        private static void Launch(MechanicsScenario scenario, bool batch = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before starting another mechanics demonstration.");

            var startScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity");
            if (startScene == null)
                throw new InvalidOperationException("Assets/Scenes/MainMenu.unity is missing.");

            string project = Path.GetDirectoryName(Application.dataPath);
            string report = Path.GetFullPath(ReportArgument() ?? Path.Combine(project, "Library", "MechanicsDemo", "verification.json"));
            SessionState.SetString(PreviousSceneKey, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(MechanicsDemoSession.ScenarioKey, scenario.ToString());
            SessionState.SetString(MechanicsDemoSession.ReportKey, report);
            SessionState.SetBool(MechanicsDemoSession.BatchKey, batch);
            SessionState.SetInt(MechanicsDemoSession.ExitCodeKey, 1);
            if (batch)
                SessionState.SetString(DeadlineKey, (DateTime.UtcNow.Ticks + TimeSpan.TicksPerMinute * 4).ToString());
            EditorSceneManager.playModeStartScene = startScene;
            EditorApplication.isPlaying = true;
        }

        private static string ReportArgument()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-mechanicsReport");
            if (index < 0)
                return null;
            if (index + 1 == arguments.Length || arguments[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException("-mechanicsReport requires a file path.");
            return arguments[index + 1];
        }

        private static void RestoreEditor(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(ActiveKey, false))
                return;

            string previous = SessionState.GetString(PreviousSceneKey, "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(MechanicsDemoSession.ScenarioKey);
            SessionState.EraseString(DeadlineKey);
            SessionState.EraseBool(ActiveKey);
            if (SessionState.GetBool(MechanicsDemoSession.BatchKey, false))
                EditorApplication.Exit(SessionState.GetInt(MechanicsDemoSession.ExitCodeKey, 1));
        }

        private static void CheckBatchDeadline()
        {
            if (long.TryParse(SessionState.GetString(DeadlineKey, ""), out long deadline) && DateTime.UtcNow.Ticks > deadline)
            {
                Debug.LogError("[Mechanics] Batch Play Mode timed out before it could write the report.");
                EditorApplication.Exit(1);
            }
        }
    }
}
