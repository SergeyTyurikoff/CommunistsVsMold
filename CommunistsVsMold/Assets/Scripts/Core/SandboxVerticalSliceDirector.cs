using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Нейтральный технический маршрут Sandbox: обязательная тройка врагов, затем
    /// существующий раш, технический босс и край-выход. Не содержит сюжетных имён,
    /// диалогов или переходов между будущими частями игры.
    /// </summary>
    public class SandboxVerticalSliceDirector : MonoBehaviour
    {
        public enum RoutePhase { Disabled, OpeningFight, Rush, Boss, Complete }

        [Header("Включение")]
        [SerializeField] bool enabledForBiomeOneOnly = true;

        [Header("Стартовая комната")]
        [SerializeField] Vector2 zombieSpawn = new Vector2(12f, 1.1f);
        [SerializeField] Vector2 runnerSpawn = new Vector2(16f, 1.1f);
        [SerializeField] Vector2 shooterSpawn = new Vector2(20f, 1.1f);

        [Header("Ворота")]
        [SerializeField] float rushGateX = 26f;
        [SerializeField] float bossGateX = 37.5f;
        // Достаточно высоко для двойного прыжка: последовательность нельзя обойти
        // перепрыгиванием через технический коллайдер.
        [SerializeField, Min(1f)] float gateHeight = 20f;
        [SerializeField, Min(0.05f)] float gateWidth = 0.3f;

        public RoutePhase Phase { get; private set; } = RoutePhase.Disabled;

        readonly List<Health> openingEnemies = new List<Health>();
        GameObject rushGate;
        GameObject bossGate;
        RushManager rush;
        ExitPortal exitPortal;

        IEnumerator Start()
        {
            // LevelBuilder создаёт геометрию в Start; ждём кадр, чтобы не смешивать
            // временные коллайдеры с пересборкой уровня.
            yield return null;

            if (enabledForBiomeOneOnly &&
                (BiomeManager.Instance == null || BiomeManager.Instance.CurrentBiome != 1))
                yield break;

            var catalog = EnemyCatalog.Instance;
            if (catalog == null)
            {
                Debug.LogError("Sandbox vertical slice requires EnemyCatalog.", this);
                yield break;
            }

            rush = RushManager.Instance;
            if (rush == null)
            {
                Debug.LogError("Sandbox vertical slice requires RushManager.", this);
                yield break;
            }

            exitPortal = FindAnyObjectByType<ExitPortal>();
            if (exitPortal == null)
            {
                Debug.LogError("Sandbox vertical slice requires ExitPortal.", this);
                yield break;
            }

            rushGate = CreateGate("SandboxRushGate", rushGateX);
            bossGate = CreateGate("SandboxBossGate", bossGateX);
            rush.OnCompleted += OnRushCompleted;
            exitPortal.OnReached += OnExitReached;

            SpawnOpeningEnemy(catalog, "zombie", zombieSpawn);
            SpawnOpeningEnemy(catalog, "runner", runnerSpawn);
            SpawnOpeningEnemy(catalog, "pistol", shooterSpawn);
            if (openingEnemies.Count != 3)
            {
                Debug.LogError("Sandbox vertical slice could not spawn zombie, runner and pistol shooter.", this);
                Cleanup();
                yield break;
            }

            Phase = RoutePhase.OpeningFight;
        }

        void OnDestroy() => Cleanup();

        void SpawnOpeningEnemy(EnemyCatalog catalog, string kind, Vector2 position)
        {
            var prefab = catalog.Get(kind);
            if (prefab == null)
            {
                Debug.LogError("Sandbox vertical slice is missing EnemyCatalog entry: " + kind, this);
                return;
            }

            var go = Instantiate(prefab, position, Quaternion.identity);
            var health = go.GetComponent<Health>();
            if (health == null)
            {
                Debug.LogError("Sandbox vertical slice enemy has no Health: " + kind, go);
                Destroy(go);
                return;
            }

            health.OnDeath += OnOpeningEnemyDeath;
            openingEnemies.Add(health);
        }

        void OnOpeningEnemyDeath()
        {
            if (Phase != RoutePhase.OpeningFight) return;

            openingEnemies.RemoveAll(h => h == null || h.IsDead);
            if (openingEnemies.Count != 0) return;

            SetGateOpen(rushGate, true);
            Phase = RoutePhase.Rush;
        }

        void OnRushCompleted()
        {
            if (Phase != RoutePhase.Rush) return;

            SetGateOpen(bossGate, true);
            Phase = RoutePhase.Boss;
        }

        void OnExitReached(int biome)
        {
            if (biome != 1 || Phase != RoutePhase.Boss) return;
            Phase = RoutePhase.Complete;
            Cleanup();
        }

        GameObject CreateGate(string gateName, float x)
        {
            var go = new GameObject(gateName);
            go.transform.position = new Vector3(x, gateHeight * 0.5f, 0f);
            int groundLayer = LayerMask.NameToLayer("Ground");
            go.layer = groundLayer >= 0 ? groundLayer : 8;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(gateWidth, gateHeight);
            return go;
        }

        static void SetGateOpen(GameObject gate, bool open)
        {
            if (gate != null) gate.SetActive(!open);
        }

        void Cleanup()
        {
            if (rush != null) rush.OnCompleted -= OnRushCompleted;
            if (exitPortal != null) exitPortal.OnReached -= OnExitReached;

            if (rushGate != null) Destroy(rushGate);
            if (bossGate != null) Destroy(bossGate);
            rushGate = null;
            bossGate = null;
        }
    }
}
