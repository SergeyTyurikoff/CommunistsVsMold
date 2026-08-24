using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Минимальная покадровая анимация игрока без Animator Controller.
    /// Меняет только корневой SpriteRenderer, поэтому WeaponVisual остаётся
    /// отдельным оверлеем и продолжает управляться WeaponController.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class PlayerSpriteAnimator : MonoBehaviour
    {
        [SerializeField] SpriteRenderer targetRenderer;
        [SerializeField] Rigidbody2D body;
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite walkSpriteA;
        [SerializeField] Sprite walkSpriteB;
        [SerializeField, Min(0f)] float movingThreshold = 0.1f;
        [SerializeField, Min(0.01f)] float walkFrameSeconds = 0.16f;

        float walkTimer;
        bool useSecondWalkFrame;

        void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            if (body == null) body = GetComponent<Rigidbody2D>();
            ShowIdle();
        }

        void OnEnable()
        {
            walkTimer = 0f;
            useSecondWalkFrame = false;
        }

        void Update()
        {
            if (targetRenderer == null || body == null) return;

            if (Mathf.Abs(body.linearVelocityX) <= movingThreshold)
            {
                ShowIdle();
                return;
            }

            walkTimer += Time.deltaTime;
            if (walkTimer >= walkFrameSeconds)
            {
                walkTimer %= walkFrameSeconds;
                useSecondWalkFrame = !useSecondWalkFrame;
            }

            Sprite frame = useSecondWalkFrame ? walkSpriteB : walkSpriteA;
            if (frame != null) targetRenderer.sprite = frame;
        }

        void ShowIdle()
        {
            walkTimer = 0f;
            useSecondWalkFrame = false;
            if (targetRenderer != null && idleSprite != null)
                targetRenderer.sprite = idleSprite;
        }
    }
}
