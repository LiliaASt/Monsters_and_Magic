#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;

namespace MonstersAndMagic.Verification
{
    public sealed partial class MechanicsDemoSession
    {
        private IEnumerator VerifyRadialArrivals(WaveRules rules)
        {
            const int sectorCount = 8;
            const int edgeSamples = 64;
            const int portalSamples = 48;
            Camera camera = Camera.main;
            float originalAspect = camera.aspect;
            Random.State originalRandom = Random.state;
            EnemyConfig enemyConfig = Load<EnemyConfig>(Configs + "Enemies/Enemy_Grunt.asset");
            SpawnGroupConfig group = Copy(rules.groups[0]);
            group.entries = new[] { new SpawnGroupEntry { enemy = enemyConfig, count = 1 } };
            group.spread = .35f;
            string portalName = rules.portalPrefab.name + "(Clone)";

            try
            {
                foreach (float aspect in new[] { 9f / 19f, 19f / 9f })
                {
                    camera.aspect = aspect;
                    yield return null;

                    Random.InitState(518);
                    spawner.Configure(rules);
                    var edgeSectors = new int[sectorCount];
                    var portalSectors = new int[sectorCount];
                    bool edgesAreOffscreen = true;
                    Vector3? offscreenPortal = null;

                    var entry = new EnemySpawnEntry { enemy = enemyConfig, packSize = 1 };
                    EnemyActor arrival = null;
                    void RecordEnemy(EnemyActor enemy) => arrival = enemy;

                    spawner.Spawned += RecordEnemy;
                    try
                    {
                        for (int i = 0; i < edgeSamples; i++)
                        {
                            if (spawner.SpawnEdgePack(entry, 1) != 1 || arrival == null)
                                break;

                            edgesAreOffscreen &= !InsideViewport(arrival.Origin.position);
                            edgeSectors[Sector(arrival.Origin.position)]++;
                            arrival.Despawn();
                            arrival = null;
                        }
                    }
                    finally
                    {
                        spawner.Spawned -= RecordEnemy;
                    }

                    for (int i = 0; i < portalSamples; i++)
                    {
                        if (spawner.SpawnTimedPortal(group, 1) != 1)
                            break;

                        var portal = GameObject.Find(portalName);
                        if (portal == null)
                            break;

                        Vector3 center = portal.transform.position;
                        if (!InsideViewport(center))
                            offscreenPortal ??= camera.WorldToViewportPoint(center);
                        portalSectors[Sector(center)]++;
                        spawner.StopWavePortals();
                        yield return null;
                    }

                    Require(edgesAreOffscreen && edgeSectors.Sum() == edgeSamples &&
                            edgeSectors.All(count => count is >= 5 and <= 11),
                        $"Timed edge arrivals cover all world angles offscreen at aspect {aspect:F2} ({string.Join(", ", edgeSectors)})");
                    Require(!offscreenPortal.HasValue && portalSectors.Sum() == portalSamples &&
                            portalSectors.All(count => count is >= 2 and <= 11),
                        $"Portals cover all world angles inside the visible field at aspect {aspect:F2} " +
                        $"({string.Join(", ", portalSectors)}; offscreen viewport: {offscreenPortal})");
                }
            }
            finally
            {
                camera.aspect = originalAspect;
                Random.state = originalRandom;
            }
            yield return null;

            bool InsideViewport(Vector3 position)
            {
                Vector3 viewport = camera.WorldToViewportPoint(position);
                return viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
            }

            int Sector(Vector3 position)
            {
                Vector2 offset = position - hero.Origin.position;
                float angle = Mathf.Repeat(Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg + 22.5f, 360f);
                return Mathf.FloorToInt(angle * (sectorCount / 360f));
            }
        }
    }
}
#endif
