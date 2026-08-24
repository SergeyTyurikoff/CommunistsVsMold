using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Бегун (runner, PORT_SPEC §5): быстрый ближний; прыгает к игроку (как и зомби —
    /// только они делают боевые прыжки). Патруль → агр → подход с прыжками → ближний удар.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RunnerAI : MonoBehaviour, IBiomeScalable
    {
        [Header("Движение")]
        [SerializeField] float moveSpeed = 4.5f;
        [SerializeField] float patrolHalfWidth = 3f;

        [Header("Агр / удар")]
        [SerializeField] float detectRange = 11f;
        [SerializeField] float meleeRange = 1f;
        [SerializeField] float meleeDamage = 9f;
        [SerializeField] float meleeCooldown = 0.7f;

        [Header("Прыжок к игроку")]
        [SerializeField] float jumpForce = 9f;
        [SerializeField] float jumpCooldown = 1.4f;

        [Header("Рывок: подготовка / погоня / восстановление")]
        [SerializeField] float burstWindup = 0.28f;       // заметная пауза перед ускорением
        [SerializeField] float burstDuration = 0.55f;     // короткое опасное окно
        [SerializeField] float burstRecovery = 0.85f;     // гарантированное окно для ответа
        [SerializeField] float burstSpeedMultiplier = 1.2f;
        [SerializeField] float chaseSpeedMultiplier = 0.62f;
        [SerializeField] float recoverySpeedMultiplier = 0.22f;
        [SerializeField] float burstMinRange = 2.2f;
        [SerializeField] float burstMaxRange = 8f;
        [SerializeField] Color windupTint = new Color(1f, 0.75f, 0.25f, 1f);

        Rigidbody2D rb; Health health; Transform playerTf; PlayerController pc; SpriteRenderer sprite;
        enum BurstState { Chase, Windup, Burst, Recovery }

        float startX; int facing = -1; int burstFacing = -1; float meleeCd, jumpCd, burstTimer;
        BurstState burstState;
        Color baseSpriteColor = Color.white;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null) baseSpriteColor = sprite.color;
            startX = transform.position.x;
            var g = GameObject.FindWithTag("Player");
            if (g != null) { playerTf = g.transform; pc = g.GetComponent<PlayerController>(); }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (meleeCd > 0f) meleeCd -= dt;
            if (jumpCd > 0f) jumpCd -= dt;
            if (health != null && health.IsDead) return;

            if (playerTf == null) { Patrol(); Face(); return; }

            float dx = playerTf.position.x - transform.position.x;
            float dy = playerTf.position.y - transform.position.y;
            float dist = Mathf.Abs(dx);

            if (dist <= detectRange || GunfireAlarm.Hears(transform.position))
            {
                facing = dx >= 0f ? 1 : -1;
                TickBurst(dt, dist);

                // Прыжок: к игроку выше или для сближения (только когда «на земле»).
                if (burstState == BurstState.Chase && jumpCd <= 0f && Mathf.Abs(rb.linearVelocity.y) < 0.05f && dy > 1f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                    jumpCd = jumpCooldown;
                }
                if (dist <= meleeRange && meleeCd <= 0f) { if (pc != null) pc.Damage(meleeDamage); meleeCd = meleeCooldown; }
            }
            else
            {
                ResetBurst();
                Patrol();
            }
            Face();
        }

        void TickBurst(float dt, float dist)
        {
            burstTimer -= dt;

            switch (burstState)
            {
                case BurstState.Windup:
                    facing = burstFacing;
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    if (burstTimer <= 0f)
                    {
                        burstState = BurstState.Burst;
                        burstTimer = burstDuration;
                        if (sprite != null) sprite.color = baseSpriteColor;
                    }
                    break;

                case BurstState.Burst:
                    facing = burstFacing;
                    rb.linearVelocity = new Vector2(burstFacing * moveSpeed * burstSpeedMultiplier, rb.linearVelocity.y);
                    if (burstTimer <= 0f)
                    {
                        burstState = BurstState.Recovery;
                        burstTimer = burstRecovery;
                    }
                    break;

                case BurstState.Recovery:
                    rb.linearVelocity = new Vector2(facing * moveSpeed * recoverySpeedMultiplier, rb.linearVelocity.y);
                    if (burstTimer <= 0f) burstState = BurstState.Chase;
                    break;

                default:
                    rb.linearVelocity = new Vector2(facing * moveSpeed * chaseSpeedMultiplier, rb.linearVelocity.y);
                    if (dist >= burstMinRange && dist <= burstMaxRange)
                    {
                        burstState = BurstState.Windup;
                        burstFacing = facing;
                        burstTimer = burstWindup;
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        if (sprite != null) sprite.color = windupTint;
                    }
                    break;
            }
        }

        void ResetBurst()
        {
            burstState = BurstState.Chase;
            burstTimer = 0f;
            if (sprite != null) sprite.color = baseSpriteColor;
        }

        void Patrol()
        {
            float x = transform.position.x;
            if (x <= startX - patrolHalfWidth) facing = 1;
            else if (x >= startX + patrolHalfWidth) facing = -1;
            rb.linearVelocity = new Vector2(facing * moveSpeed * 0.5f, rb.linearVelocity.y);
        }

        void Face() { if (sprite != null) sprite.flipX = facing < 0; }

        public void ApplyBiomeScale(int biome, int boost)
        {
            moveSpeed *= BiomeScaling.EnemySpeed(biome, boost);
            meleeDamage *= BiomeScaling.EnemyDmg(biome, boost);
            GetComponent<Health>()?.ScaleMaxHp(BiomeScaling.EnemyHp(biome, boost));
        }
    }
}
