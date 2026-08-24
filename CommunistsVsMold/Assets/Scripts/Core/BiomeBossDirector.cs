using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Режиссёр биомов и боссов (PORT_SPEC §6, §8). Хранит таблицу из 6 биомов
    /// (имя, цвет фона, префаб босса) и по смене биома спавнит босса этого биома,
    /// если он задан и нет уже живого босса. После спавна масштабирует босса под
    /// биом через <see cref="IBiomeScalable"/>.
    /// Подписка на <see cref="BiomeManager.OnBiomeChanged"/> по образцу RushManager.
    /// </summary>
    public class BiomeBossDirector : MonoBehaviour
    {
        const int ForestBiome = 1;
        // По умолчанию последний обычный спавн Леса находится на x=2520 px, босс —
        // на x=2688 px. Sandbox vertical slice задаёт свой компактный порог в инспекторе.
        [SerializeField, Min(0f)] float forestArenaThresholdWebX = 2560f;

        /// <summary>Описание одного биома: имя, фон и префаб его босса.</summary>
        [System.Serializable]
        public class BiomeDef
        {
            public string name;
            public Color bg = Color.black;
            public GameObject bossPrefab;   // назначает сборщик сцены; может быть null
        }

        [Header("Биомы (6 шт., PORT_SPEC §6)")]
        [SerializeField]
        BiomeDef[] biomes = new BiomeDef[]
        {
            new BiomeDef { name = "Лес" },
            new BiomeDef { name = "Зима" },
            new BiomeDef { name = "Пустыня" },
            new BiomeDef { name = "Болото" },
            new BiomeDef { name = "Город" },
            new BiomeDef { name = "Мавзолей" },
        };

        [Header("Спавн босса")]
        [SerializeField] Transform bossSpawn;   // где спавнить; null — относительно себя
        [SerializeField] int heroLevel = 1;     // уровень героя (для levelBoost при масштабе)

        Transform player;
        ExitPortal exitPortal;
        int activeBiome = int.MinValue;
        bool forestBossPending;
        bool forestBossSpawned;
        bool forestBossDefeated;

        /// <summary>Кол-во биомов в таблице.</summary>
        public int BiomeCount => biomes != null ? biomes.Length : 0;

        /// <summary>Лесной выход закрыт до подтверждённой гибели единственного босса.</summary>
        public bool IsExitLocked(int biome) => biome == ForestBiome && !forestBossDefeated;

        void Start()
        {
            FindSceneReferences();
            if (BiomeManager.Instance != null)
            {
                BiomeManager.Instance.OnBiomeChanged += OnBiome;
                OnBiome(BiomeManager.Instance.CurrentBiome);
            }
        }

        void OnDestroy()
        {
            if (BiomeManager.Instance != null) BiomeManager.Instance.OnBiomeChanged -= OnBiome;
        }

        void Update()
        {
            if (!forestBossPending || forestBossSpawned) return;
            if (!HasReachedForestArena()) return;

            SpawnBoss(ForestBiome);
        }

        void OnBiome(int biome)
        {
            FindSceneReferences();

            if (biome == ForestBiome)
            {
                // Повторное событие того же биома не должно заново вооружать уже пройденный бой.
                if (activeBiome != ForestBiome)
                {
                    forestBossPending = true;
                    forestBossSpawned = false;
                    forestBossDefeated = false;
                }

                activeBiome = biome;
                if (exitPortal != null) exitPortal.enabled = false;
                return;
            }

            activeBiome = biome;
            forestBossPending = false;
            SpawnBoss(biome);
        }

        void FindSceneReferences()
        {
            if (player == null)
            {
                var playerObject = GameObject.FindWithTag("Player");
                if (playerObject != null) player = playerObject.transform;
            }

            if (exitPortal == null) exitPortal = FindAnyObjectByType<ExitPortal>();
        }

        bool HasReachedForestArena()
        {
            FindSceneReferences();
            return player != null && player.position.x >= LevelMetrics.UX(forestArenaThresholdWebX);
        }

        /// <summary>
        /// Заспавнить босса указанного биома (с 1). Ничего не делает, если уже есть
        /// живой босс или у биома не задан префаб. Доступен для ручного/QA-вызова.
        /// </summary>
        public void SpawnBoss(int biome)
        {
            if (biome < 1) return;   // биом 0 — обучение, без босса

            if (biome == ForestBiome)
            {
                if (forestBossSpawned) return;
                if (!HasReachedForestArena())
                {
                    forestBossPending = true;
                    if (exitPortal != null) exitPortal.enabled = false;
                    return;
                }
            }

            // Не плодим дубль — один живой босс за раз.
            if (BossController.Active != null) return;
            if (biomes == null || biomes.Length == 0) return;

            int idx = Mathf.Clamp(biome - 1, 0, biomes.Length - 1);
            var def = biomes[idx];
            if (def == null || def.bossPrefab == null) return;

            Vector3 pos = bossSpawn != null ? bossSpawn.position : transform.position;
            Quaternion rot = bossSpawn != null ? bossSpawn.rotation : Quaternion.identity;

            var go = Instantiate(def.bossPrefab, pos, rot);
            if (go == null) return;

            if (biome == ForestBiome)
            {
                forestBossPending = false;
                forestBossSpawned = true;

                var boss = go.GetComponent<BossController>();
                if (boss != null) boss.OnDefeated += OnForestBossDefeated;
                else Debug.LogError("Forest boss prefab must contain BossController.", go);
            }

            // Масштаб под биом: levelBoost = heroLevel-1 (как договорено в задаче).
            var scalable = go.GetComponent<IBiomeScalable>();
            if (scalable != null) scalable.ApplyBiomeScale(biome, Mathf.Max(0, heroLevel - 1));
        }

        void OnForestBossDefeated()
        {
            forestBossDefeated = true;
            if (BossController.Active != null)
                BossController.Active.OnDefeated -= OnForestBossDefeated;
        }

        /// <summary>Имя биома из таблицы (с клампом); иначе "Биом N".</summary>
        public string BiomeName(int biome)
        {
            if (biomes != null && biomes.Length > 0)
            {
                int idx = Mathf.Clamp(biome - 1, 0, biomes.Length - 1);
                var def = biomes[idx];
                if (def != null && !string.IsNullOrEmpty(def.name)) return def.name;
            }
            return "Биом " + biome;
        }
    }
}
