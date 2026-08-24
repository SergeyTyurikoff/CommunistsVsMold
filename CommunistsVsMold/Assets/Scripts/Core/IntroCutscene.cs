using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kommunisty
{
    /// <summary>
    /// Ручной preview вступления в Мавзолее. Объект и сценический stage намеренно
    /// выключены в Sandbox по умолчанию: основной Play Mode остаётся Forest-стендом.
    /// Для просмотра нужно временно включить IntroCutscene и вызвать Begin().
    /// </summary>
    public class IntroCutscene : MonoBehaviour
    {
        [Header("Безопасный ручной preview")]
        [SerializeField] bool playOnStart = true;
        [SerializeField] GameObject stageRoot;

        [Header("Stage actors")]
        [SerializeField] SpriteRenderer coffinRenderer;
        [SerializeField] SpriteRenderer sleepingLeninRenderer;
        [SerializeField] SpriteRenderer officerRenderer;
        [SerializeField] SpriteRenderer moldOfficerRenderer;
        [SerializeField] SpriteRenderer moldFloorRenderer;
        [SerializeField] SpriteRenderer obrezPickupRenderer;
        [SerializeField] SpriteRenderer corpseRenderer;

        [Header("Actor marks")]
        [SerializeField] Transform officerStart;
        [SerializeField] Transform officerWakePoint;
        [SerializeField] Transform officerExitPoint;
        [SerializeField] Transform playerRiseStart;
        [SerializeField] Transform playerStandPoint;
        [SerializeField] Transform playerFollowPoint;

        [Header("Lenin animation sprites")]
        [SerializeField] Sprite standingLeninSprite;
        [SerializeField] Sprite walkingLeninSpriteA;
        [SerializeField] Sprite walkingLeninSpriteB;

        [Header("Timing")]
        [SerializeField, Min(0.1f)] float officerMoveSpeed = 2.2f;
        [SerializeField, Min(0.1f)] float playerMoveSpeed = 2.6f;
        [SerializeField, Min(0.1f)] float riseDuration = 0.9f;
        [SerializeField, Min(0.1f)] float transformationDuration = 0.75f;
        [SerializeField] Vector3 moldFloorFullScale = new Vector3(3f, 1.2f, 1f);

        bool played;

        void Start()
        {
            if (playOnStart) StartCoroutine(WaitThenBegin());
        }

        IEnumerator WaitThenBegin()
        {
            while (Time.timeScale <= 0f) yield return null;
            yield return null;
            Begin();
        }

        public void Begin()
        {
            if (played) return;
            if (CutsceneManager.Instance == null || !HasRequiredStage())
            {
                Debug.LogError("Intro preview is not configured: CutsceneManager or required stage references are missing.", this);
                return;
            }

            played = true;
            CutsceneManager.Instance.Play(Routine());
        }

        bool HasRequiredStage()
        {
            return stageRoot != null
                && coffinRenderer != null
                && sleepingLeninRenderer != null
                && officerRenderer != null
                && moldOfficerRenderer != null
                && moldFloorRenderer != null
                && corpseRenderer != null
                && officerStart != null
                && officerWakePoint != null
                && officerExitPoint != null
                && playerRiseStart != null
                && playerStandPoint != null;
        }

        IEnumerator Routine()
        {
            var cm = CutsceneManager.Instance;
            var player = GameObject.FindWithTag("Player");
            if (cm == null || player == null)
            {
                Debug.LogError("Intro preview requires CutsceneManager and Player.", this);
                yield break;
            }

            Transform playerTransform = player.transform;
            SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
            var playerAnimator = player.GetComponent<PlayerSpriteAnimator>();
            Transform weaponVisual = playerTransform.Find("WeaponVisual");

            Vector3 savedPosition = playerTransform.position;
            Quaternion savedRotation = playerTransform.rotation;
            Sprite savedSprite = playerRenderer != null ? playerRenderer.sprite : null;
            Color savedColor = playerRenderer != null ? playerRenderer.color : Color.white;
            bool savedRendererEnabled = playerRenderer != null && playerRenderer.enabled;
            int savedSortingOrder = playerRenderer != null ? playerRenderer.sortingOrder : 0;
            bool savedAnimatorEnabled = playerAnimator != null && playerAnimator.enabled;
            bool savedWeaponActive = weaponVisual != null && weaponVisual.gameObject.activeSelf;
            List<Behaviour> suspendedAI = SuspendAI();

            SetupPreview(playerTransform, playerRenderer, playerAnimator, weaponVisual);

            try
            {
                Transform officer = officerRenderer.transform;
                officerRenderer.flipX = true;

                yield return MoveActor(officer, officerWakePoint.position.x, officerMoveSpeed);
                yield return cm.Say(sleepingLeninRenderer.transform, "Ленин", "Поднимите мне веки.");

                yield return RiseLenin(playerTransform, playerRenderer);
                yield return cm.Say(officer, "Офицер", "Наконец-то!");
                yield return cm.Say(playerTransform, "Ленин", "Который сейчас час?");
                yield return cm.Say(officer, "Офицер", "Нас охватила страшная болезнь. Только вы нам поможете.");
                yield return cm.Say(playerTransform, "Ленин", "Ты не ответил на вопрос.");

                officerRenderer.flipX = false;
                yield return MoveActor(officer, officerExitPoint.position.x, officerMoveSpeed);
                yield return cm.Say(playerTransform, "Ленин", "Куда ты уходишь?");

                corpseRenderer.gameObject.SetActive(true);
                if (playerFollowPoint != null)
                    yield return MoveLenin(playerTransform, playerRenderer, playerFollowPoint.position.x, playerMoveSpeed);

                if (obrezPickupRenderer != null) obrezPickupRenderer.gameObject.SetActive(false);
                yield return cm.Wait(0.2f);
                yield return cm.Say(playerTransform, "Ленин", "Так всё-таки который сейчас час?");

                if (moldOfficerRenderer != null)
                {
                    yield return TransformOfficer(officerRenderer, moldOfficerRenderer, moldFloorRenderer);
                    yield return cm.Say(moldOfficerRenderer.transform, "Плесень", "Твоё время умирать, ахах!");
                    ShootMoldOfficer(playerTransform, moldOfficerRenderer);
                }

                yield return cm.Wait(0.6f);
                yield return cm.Say(playerTransform, "Ленин", "Досвидос.");
                yield return cm.Wait(0.8f);
            }
            finally
            {
                RestorePlayer(playerTransform, playerRenderer, playerAnimator, weaponVisual,
                    savedPosition, savedRotation, savedSprite, savedColor,
                    savedRendererEnabled, savedSortingOrder, savedAnimatorEnabled, savedWeaponActive);
                RestoreAI(suspendedAI);
                stageRoot.SetActive(false);
                gameObject.SetActive(false);
            }
        }

        void SetupPreview(Transform playerTransform, SpriteRenderer playerRenderer,
            PlayerSpriteAnimator playerAnimator, Transform weaponVisual)
        {
            stageRoot.SetActive(true);
            coffinRenderer.gameObject.SetActive(true);
            sleepingLeninRenderer.gameObject.SetActive(true);
            sleepingLeninRenderer.color = Color.white;
            officerRenderer.gameObject.SetActive(true);
            officerRenderer.color = Color.white;
            officerRenderer.transform.position = officerStart.position;
            if (moldOfficerRenderer != null) moldOfficerRenderer.gameObject.SetActive(false);
            if (moldFloorRenderer != null) moldFloorRenderer.gameObject.SetActive(false);
            if (obrezPickupRenderer != null) obrezPickupRenderer.gameObject.SetActive(true);
            corpseRenderer.gameObject.SetActive(false);

            if (playerAnimator != null) playerAnimator.enabled = false;
            if (weaponVisual != null) weaponVisual.gameObject.SetActive(false);
            playerTransform.position = playerRiseStart.position;
            playerTransform.rotation = Quaternion.identity;
            if (playerRenderer != null)
            {
                playerRenderer.sprite = standingLeninSprite != null ? standingLeninSprite : playerRenderer.sprite;
                playerRenderer.color = new Color(1f, 1f, 1f, 0f);
                playerRenderer.sortingOrder = 105;
                playerRenderer.enabled = false;
            }
        }

        IEnumerator RiseLenin(Transform playerTransform, SpriteRenderer playerRenderer)
        {
            if (playerRenderer == null) yield break;

            playerRenderer.enabled = true;
            playerRenderer.sprite = standingLeninSprite != null ? standingLeninSprite : playerRenderer.sprite;
            float t = 0f;
            Vector3 from = playerRiseStart.position;
            Vector3 to = playerStandPoint.position;
            while (t < riseDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / riseDuration));
                sleepingLeninRenderer.color = new Color(1f, 1f, 1f, 1f - k);
                playerRenderer.color = new Color(1f, 1f, 1f, k);
                playerTransform.position = Vector3.Lerp(from, to, k);
                yield return null;
            }

            sleepingLeninRenderer.gameObject.SetActive(false);
            playerTransform.position = to;
            playerRenderer.color = Color.white;
        }

        IEnumerator MoveActor(Transform actor, float targetX, float speed)
        {
            if (actor == null) yield break;
            float baseY = actor.position.y;
            float phase = 0f;
            while (actor != null && Mathf.Abs(actor.position.x - targetX) > 0.03f)
            {
                phase += Time.deltaTime * 10f;
                Vector3 p = actor.position;
                p.x = Mathf.MoveTowards(p.x, targetX, speed * Time.deltaTime);
                p.y = baseY + Mathf.Sin(phase) * 0.025f;
                actor.position = p;
                yield return null;
            }
            if (actor != null) actor.position = new Vector3(targetX, baseY, actor.position.z);
        }

        IEnumerator MoveLenin(Transform actor, SpriteRenderer renderer, float targetX, float speed)
        {
            if (actor == null) yield break;
            float frameTimer = 0f;
            bool secondFrame = false;
            while (Mathf.Abs(actor.position.x - targetX) > 0.03f)
            {
                Vector3 p = actor.position;
                float direction = Mathf.Sign(targetX - p.x);
                p.x = Mathf.MoveTowards(p.x, targetX, speed * Time.deltaTime);
                actor.position = p;
                if (renderer != null)
                {
                    renderer.flipX = direction < 0f;
                    frameTimer += Time.deltaTime;
                    if (frameTimer >= 0.16f)
                    {
                        frameTimer = 0f;
                        secondFrame = !secondFrame;
                    }
                    Sprite frame = secondFrame ? walkingLeninSpriteB : walkingLeninSpriteA;
                    if (frame != null) renderer.sprite = frame;
                }
                yield return null;
            }
            if (renderer != null && standingLeninSprite != null) renderer.sprite = standingLeninSprite;
        }

        IEnumerator TransformOfficer(SpriteRenderer human, SpriteRenderer infected, SpriteRenderer floor)
        {
            infected.transform.position = human.transform.position;
            infected.flipX = human.flipX;
            infected.color = new Color(1f, 1f, 1f, 0f);
            infected.gameObject.SetActive(true);

            if (floor != null)
            {
                floor.transform.position = new Vector3(human.transform.position.x, 0.18f, 0f);
                floor.transform.localScale = new Vector3(moldFloorFullScale.x * 0.08f, moldFloorFullScale.y * 0.3f, 1f);
                floor.color = new Color(1f, 1f, 1f, 0f);
                floor.gameObject.SetActive(true);
            }

            float t = 0f;
            while (t < transformationDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / transformationDuration));
                human.color = new Color(1f, 1f, 1f, 1f - k);
                infected.color = new Color(1f, 1f, 1f, k);
                if (floor != null)
                {
                    floor.color = new Color(1f, 1f, 1f, k * 0.9f);
                    floor.transform.localScale = Vector3.Lerp(
                        new Vector3(moldFloorFullScale.x * 0.08f, moldFloorFullScale.y * 0.3f, 1f),
                        moldFloorFullScale, k);
                }
                yield return null;
            }

            human.color = Color.white;
            human.gameObject.SetActive(false);
            infected.color = Color.white;
            if (floor != null)
            {
                floor.color = new Color(1f, 1f, 1f, 0.9f);
                floor.transform.localScale = moldFloorFullScale;
            }
        }

        void ShootMoldOfficer(Transform playerTransform, SpriteRenderer moldRenderer)
        {
            Vector3 position = moldRenderer.transform.position;
            GameFX.Instance?.MuzzleFlash((Vector2)playerTransform.position + new Vector2(1f, 0.9f), 1);
            GameFX.Instance?.SpawnGibs(position, new Color(0.4f, 0.75f, 0.25f), 18);
            GameFX.Instance?.SpawnGibs(position, new Color(0.55f, 0.05f, 0.05f), 12);
            GameFX.Instance?.BloodSplat(7);
            GameFX.Instance?.Shake(0.35f, 0.45f);
            GameFX.Instance?.HitStop(0.1f);
            moldRenderer.gameObject.SetActive(false);
            AudioManager.Instance?.PlayEnemyDeath();
        }

        static void RestorePlayer(Transform playerTransform, SpriteRenderer playerRenderer,
            PlayerSpriteAnimator playerAnimator, Transform weaponVisual,
            Vector3 position, Quaternion rotation, Sprite sprite, Color color,
            bool rendererEnabled, int sortingOrder, bool animatorEnabled, bool weaponActive)
        {
            playerTransform.position = position;
            playerTransform.rotation = rotation;
            if (playerRenderer != null)
            {
                playerRenderer.sprite = sprite;
                playerRenderer.color = color;
                playerRenderer.flipX = false;
                playerRenderer.sortingOrder = sortingOrder;
                playerRenderer.enabled = rendererEnabled;
            }
            if (playerAnimator != null) playerAnimator.enabled = animatorEnabled;
            if (weaponVisual != null) weaponVisual.gameObject.SetActive(weaponActive);
        }

        static List<Behaviour> SuspendAI()
        {
            var suspended = new List<Behaviour>();
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour != null && behaviour.enabled && behaviour.GetType().Name.EndsWith("AI"))
                {
                    suspended.Add(behaviour);
                    behaviour.enabled = false;
                }
            }
            return suspended;
        }

        static void RestoreAI(List<Behaviour> suspended)
        {
            if (suspended == null) return;
            foreach (var behaviour in suspended)
                if (behaviour != null) behaviour.enabled = true;
        }
    }
}
