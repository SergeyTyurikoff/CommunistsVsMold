using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Простой ИИ врага-зомби: патруль → агр → подход → ближний удар.
    /// Вешается на объект-зомби (рядом должны быть Rigidbody2D, Collider2D, Health).
    /// Движение по X управляется через rb.linearVelocity, Y не трогаем (гравитация).
    /// Игрок ищется по тегу "Player"; урон наносится через PlayerController.Damage.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class ZombieAI : MonoBehaviour, IBiomeScalable
    {
        [Header("Движение")]
        [SerializeField] float moveSpeed = 2f;
        [SerializeField] float patrolHalfWidth = 3f; // полуширина зоны патруля от стартовой X

        [Header("Агр / ближний удар")]
        [SerializeField] float detectRange = 8f;
        [SerializeField] float meleeRange = 1f;
        [SerializeField] float meleeDamage = 11f;
        [SerializeField] float meleeCooldown = 0.9f;

        [Header("Читаемость атаки")]
        [SerializeField] float meleeWindup = 0.32f;      // короткая остановка предупреждает удар
        [SerializeField] float postAttackPause = 0.42f;  // окно, в которое игрок может отойти
        [SerializeField] Color windupTint = new Color(1f, 0.72f, 0.45f, 1f);

        Rigidbody2D rb;
        Health health;
        Transform playerTf;
        PlayerController pc;
        SpriteRenderer sprite;

        float startX;
        int facing = -1;
        float meleeCdTimer;
        float windupTimer;
        float recoveryTimer;
        bool windingUp;
        Color baseSpriteColor = Color.white;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) baseSpriteColor = sprite.color;
            startX = transform.position.x;

            var playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerTf = playerGo.transform;
                pc = playerGo.GetComponent<PlayerController>();
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (meleeCdTimer > 0f) meleeCdTimer -= dt;
            if (recoveryTimer > 0f) recoveryTimer -= dt;

            // Мёртв — ничего не делаем.
            if (health != null && health.IsDead)
                return;

            // Нет игрока — только патруль.
            if (playerTf == null)
            {
                Patrol();
                ApplyFacing();
                return;
            }

            float selfX = transform.position.x;
            float dx = playerTf.position.x - selfX;
            float dist = Mathf.Abs(dx);

            if (dist <= detectRange || GunfireAlarm.Hears(transform.position))
            {
                facing = dx >= 0f ? 1 : -1;

                if (windingUp)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    windupTimer -= dt;

                    // Удар происходит только если игрок не успел выйти из зоны подготовки.
                    if (dist > meleeRange * 1.15f)
                        CancelWindup();
                    else if (windupTimer <= 0f)
                    {
                        if (pc != null) pc.Damage(meleeDamage);
                        meleeCdTimer = meleeCooldown;
                        recoveryTimer = postAttackPause;
                        CancelWindup();
                    }
                }
                else if (recoveryTimer > 0f)
                {
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                }
                else if (dist <= meleeRange && meleeCdTimer <= 0f)
                {
                    windingUp = true;
                    windupTimer = meleeWindup;
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (sprite != null) sprite.color = windupTint;
                }
                else
                {
                    // Зомби остаётся медленным источником постоянного давления.
                    rb.linearVelocity = new Vector2(facing * moveSpeed, rb.linearVelocity.y);
                }
            }
            else
            {
                CancelWindup();
                Patrol();
            }

            ApplyFacing();
        }

        void CancelWindup()
        {
            windingUp = false;
            windupTimer = 0f;
            if (sprite != null) sprite.color = baseSpriteColor;
        }

        // Патруль между [startX - patrolHalfWidth; startX + patrolHalfWidth], медленнее агра.
        void Patrol()
        {
            float selfX = transform.position.x;
            if (selfX <= startX - patrolHalfWidth) facing = 1;
            else if (selfX >= startX + patrolHalfWidth) facing = -1;

            rb.linearVelocity = new Vector2(facing * moveSpeed * 0.5f, rb.linearVelocity.y);
        }

        // Поворот спрайта. Спрайт по умолчанию смотрит вправо (flipX=false → вправо).
        void ApplyFacing()
        {
            if (sprite != null)
                sprite.flipX = facing < 0;
        }

        public void ApplyBiomeScale(int biome, int boost)
        {
            moveSpeed *= BiomeScaling.EnemySpeed(biome, boost);
            meleeDamage *= BiomeScaling.EnemyDmg(biome, boost);
            GetComponent<Health>()?.ScaleMaxHp(BiomeScaling.EnemyHp(biome, boost));
        }
    }
}
