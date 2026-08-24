using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Обычный босс биома (грибной/древесный/песчаный/болотный/заводской) на базе
    /// <see cref="BossController"/>. Вся общая логика (подход, фаза 2, турбо, телеграф,
    /// блок портала) — в базе; здесь переопределена атака: после телеграфа выпускает
    /// веер снарядов <see cref="EnemyProjectile"/> в игрока. Отличия боссов — спрайт,
    /// HP, цвет и параметры залпа в инспекторе/префабе. Ленин — отдельный подкласс (таран).
    /// </summary>
    public class MoldBoss : BossController
    {
        [Header("Босс-стрелок: залп")]
        [SerializeField] int pellets = 3;
        [SerializeField] float spread = 0.18f;       // разброс веера, радианы
        [SerializeField] float shotSpeed = 12f;
        [SerializeField] float shotRange = 16f;
        [SerializeField] Color shotColor = new Color(0.6f, 1f, 0.4f, 1f);

        [Header("Лесной гриб: честные окна боя")]
        [SerializeField] float forestMoveSpeed = 2f;          // спокойное позиционирование по арене
        [SerializeField] float forestPreferredRange = 5f;
        [SerializeField] float forestFireDelay = 2.6f;
        [SerializeField] float forestTelegraph = 0.75f;       // время увидеть вспышку и сменить позицию
        [SerializeField] float forestRecovery = 0.9f;         // безопасное окно после веера
        [SerializeField] float forestProjectileSpeed = 10f;
        [SerializeField] float forestContactCooldown = 1.35f;
        [SerializeField] float forestTurboSpeedMultiplier = 1.3f;
        [SerializeField] float forestPhase2SpeedMultiplier = 1.25f;
        [SerializeField] float forestPhase2FireMultiplier = 0.82f;

        bool forestMode;
        float forestRecoveryTimer;
        Vector2 queuedForestAim;
        int queuedForestFacing;

        protected override bool CanDealContactDamage =>
            !forestMode || (!IsAttacking && forestRecoveryTimer <= 0f);

        protected override void FixedUpdate()
        {
            if (forestRecoveryTimer > 0f)
                forestRecoveryTimer -= Time.fixedDeltaTime;
            base.FixedUpdate();
        }

        protected override void TickMovement(float dt)
        {
            if (forestMode && IsAttacking)
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            base.TickMovement(dt);

            // Во время подготовки и восстановления гриб не может прижать игрока телом.
            if (forestMode && forestRecoveryTimer > 0f && rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        protected override void OnAttackStarted()
        {
            if (!forestMode || playerTf == null) return;

            queuedForestFacing = Facing;
            Vector2 origin = (Vector2)transform.position + new Vector2(Facing * 0.8f, 0.4f);
            queuedForestAim = ((Vector2)playerTf.position - origin).normalized;
        }

        protected override void OnAttackFinished()
        {
            if (forestMode) forestRecoveryTimer = forestRecovery;
        }

        protected override void DoAttack()
        {
            if (playerTf == null) return;

            int shotFacing = forestMode ? queuedForestFacing : Facing;
            Vector2 origin = (Vector2)transform.position + new Vector2(shotFacing * 0.8f, 0.4f);
            // В лесу направление фиксируется в начале телеграфа: уклонение меняет исход,
            // а не заставляет веер нечестно доворачиваться в последний кадр.
            Vector2 baseDir = forestMode
                ? queuedForestAim
                : ((Vector2)playerTf.position - origin).normalized;
            int n = Mathf.Max(1, pellets);
            for (int i = 0; i < n; i++)
            {
                float ang = (n > 1) ? (i - (n - 1) * 0.5f) * spread : 0f;
                Vector2 dir = Rotate(baseDir, ang);
                EnemyProjectile.Spawn(origin, dir, shotSpeed, attackDamage, shotRange, shotColor);
            }
            GameFX.Instance?.Shake(0.06f, 0.08f);
        }

        public override void ApplyBiomeScale(int biome, int levelBoost)
        {
            base.ApplyBiomeScale(biome, levelBoost);
            forestMode = biome == 1;
            if (!forestMode) return;

            // Эти ограничения применяются только к MushroomBoss лесного биома.
            moveSpeed = Mathf.Min(moveSpeed, forestMoveSpeed);
            preferredRange = Mathf.Max(preferredRange, forestPreferredRange);
            rangeDeadzone = Mathf.Max(rangeDeadzone, 0.75f);
            fireDelay = Mathf.Max(fireDelay, forestFireDelay);
            telegraphTime = Mathf.Max(telegraphTime, forestTelegraph);
            shotSpeed = Mathf.Min(shotSpeed, forestProjectileSpeed);
            contactCooldown = Mathf.Max(contactCooldown, forestContactCooldown);
            turboDuration = Mathf.Min(turboDuration, 1.5f);
            turboSpeedMult = Mathf.Min(turboSpeedMult, forestTurboSpeedMultiplier);
            phase2SpeedMult = Mathf.Min(phase2SpeedMult, forestPhase2SpeedMultiplier);
            phase2FireMult = Mathf.Max(phase2FireMult, forestPhase2FireMultiplier);
        }

        static Vector2 Rotate(Vector2 v, float r)
        {
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }
    }
}
