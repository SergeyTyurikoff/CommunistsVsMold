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
        [SerializeField] SpriteRenderer deloreanRenderer;

        [Header("Actor marks")]
        [SerializeField] Transform officerStart;
        [SerializeField] Transform officerWakePoint;
        [SerializeField] Transform officerExitPoint;
        [SerializeField] Transform playerRiseStart;
        [SerializeField] Transform playerStandPoint;
        [SerializeField] Transform playerFollowPoint;
        [SerializeField] Transform deloreanHiddenPoint;
        [SerializeField] Transform deloreanAimPoint;

        [Header("Lenin animation sprites")]
        [SerializeField] Sprite standingLeninSprite;
        [SerializeField] Sprite walkingLeninSpriteA;
        [SerializeField] Sprite walkingLeninSpriteB;

        [Header("Timing")]
        [SerializeField, Min(0.1f)] float officerMoveSpeed = 2.2f;
        [SerializeField, Min(0.1f)] float playerMoveSpeed = 2.6f;
        [SerializeField, Min(0.1f)] float riseDuration = 0.9f;
        [SerializeField, Min(0.1f)] float transformationDuration = 0.75f;
        [SerializeField, Min(0.1f)] float deloreanMoveSpeed = 5.5f;
        [SerializeField, Min(0.1f)] float obrezDropDuration = 0.65f;
        [SerializeField, Min(0f)] float beatPause = 0.55f;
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
            Rigidbody2D playerBody = player.GetComponent<Rigidbody2D>();
            Transform weaponVisual = playerTransform.Find("WeaponVisual");

            Vector3 savedPosition = playerTransform.position;
            Quaternion savedRotation = playerTransform.rotation;
            Sprite savedSprite = playerRenderer != null ? playerRenderer.sprite : null;
            Color savedColor = playerRenderer != null ? playerRenderer.color : Color.white;
            bool savedRendererEnabled = playerRenderer != null && playerRenderer.enabled;
            int savedSortingOrder = playerRenderer != null ? playerRenderer.sortingOrder : 0;
            bool savedAnimatorEnabled = playerAnimator != null && playerAnimator.enabled;
            bool savedWeaponActive = weaponVisual != null && weaponVisual.gameObject.activeSelf;
            bool savedBodySimulated = playerBody != null && playerBody.simulated;
            Vector2 savedBodyVelocity = playerBody != null ? playerBody.linearVelocity : Vector2.zero;
            List<Behaviour> suspendedAI = SuspendAI();
            List<GameObject> hiddenGameplay = HideGameplayPresentation();
            Camera previewCamera = Camera.main;
            Vector3 savedCameraPosition = previewCamera != null ? previewCamera.transform.position : Vector3.zero;
            Quaternion savedCameraRotation = previewCamera != null ? previewCamera.transform.rotation : Quaternion.identity;
            float savedCameraSize = previewCamera != null ? previewCamera.orthographicSize : 0f;
            List<Behaviour> suspendedCameraBehaviours = SuspendCameraBehaviours(previewCamera);

            SetupPreview(playerTransform, playerRenderer, playerAnimator, playerBody, weaponVisual);
            FrameMausoleum(previewCamera);

            try
            {
                Transform officer = officerRenderer.transform;
                officerRenderer.flipX = false;

                yield return cm.ShowTitle("Москва. Мавзолей Ленина. 1928 год от Рождества Христова.", 2.8f);
                yield return cm.Wait(beatPause);
                yield return MoveActor(officer, officerRenderer, officerWakePoint.position.x, officerMoveSpeed);
                yield return cm.Wait(beatPause);
                yield return cm.Say(officer, "Офицер", "Вставай!");
                yield return cm.Wait(beatPause);
                yield return cm.Say(sleepingLeninRenderer.transform, "Ленин", "Поднимите мне веки.");
                yield return cm.Wait(beatPause);

                yield return cm.Choose(
                    "Проснувшийся кусок колбасы спрашивает у вас: проснуться или остаться спать?",
                    "Проснуться",
                    "Остаться спать");
                if (cm.LastChoice == 1)
                {
                    yield return cm.Choose(
                        "Вы выиграли. Можете скачать другую игру.",
                        "Выйти в меню",
                        string.Empty);
                    FindAnyObjectByType<GameUI>(FindObjectsInactive.Include)?.ReturnToMenu();
                    yield break;
                }

                yield return RiseLenin(playerTransform, playerRenderer);
                yield return cm.Wait(beatPause);
                yield return cm.Say(playerTransform, "Ленин", "Нахрен меня разбудили, я же норм спал.");
                yield return cm.Wait(beatPause);
                yield return cm.Say(officer, "Офицер", "Лучше один раз увидеть, чем сто раз, сука, услышать. Идём.");
                yield return cm.Wait(beatPause + 0.2f);

                officerRenderer.flipX = false;
                yield return MoveActor(officer, officerRenderer, officerExitPoint.position.x, officerMoveSpeed);
                yield return cm.Wait(beatPause * 0.7f);

                if (playerFollowPoint != null)
                {
                    float interruptionX = Mathf.Lerp(
                        playerTransform.position.x, playerFollowPoint.position.x, 0.55f);
                    yield return MoveLenin(playerTransform, playerRenderer, interruptionX, playerMoveSpeed);
                    yield return cm.Wait(beatPause * 0.7f);
                }

                if (deloreanRenderer != null)
                    yield return PlayDeloreanAttack();
                yield return cm.Wait(beatPause);

                if (playerFollowPoint != null)
                    yield return MoveLenin(playerTransform, playerRenderer, playerFollowPoint.position.x, playerMoveSpeed);

                if (obrezPickupRenderer != null) obrezPickupRenderer.gameObject.SetActive(false);
                if (weaponVisual != null) weaponVisual.gameObject.SetActive(true);
                yield return cm.Wait(beatPause);
                yield return cm.Say(playerTransform, "Ленин", "Что за мазафака тут происходит? Что ты хотел показать?");
                yield return cm.Wait(beatPause);

                if (moldOfficerRenderer != null)
                {
                    yield return TransformOfficer(officerRenderer, moldOfficerRenderer, moldFloorRenderer);
                    yield return cm.Wait(beatPause);
                    yield return cm.Say(moldOfficerRenderer.transform, "Офицер", "Я хотел показать, как ты сдохнешь!");
                    yield return cm.Wait(beatPause);
                    yield return cm.Say(playerTransform, "Ленин", "Сильное заявление. Проверять я его, конечно, не буду.");
                    yield return cm.Wait(beatPause);
                    ShootMoldOfficer(playerTransform, moldOfficerRenderer);
                    corpseRenderer.transform.position = new Vector3(
                        moldOfficerRenderer.transform.position.x, 1.18f, corpseRenderer.transform.position.z);
                    corpseRenderer.gameObject.SetActive(true);
                }

                yield return cm.Wait(0.45f);
                yield return cm.ShowTitle("КОММУНИСТЫ ПРОТИВ... ПЛЕСЕНИ", 2.8f);
                yield return cm.Wait(0.35f);
            }
            finally
            {
                RestorePlayer(playerTransform, playerRenderer, playerAnimator, weaponVisual,
                    savedPosition, savedRotation, savedSprite, savedColor,
                    savedRendererEnabled, savedSortingOrder, savedAnimatorEnabled, savedWeaponActive,
                    playerBody, savedBodySimulated, savedBodyVelocity);
                RestoreAI(suspendedAI);
                RestoreCamera(previewCamera, savedCameraPosition, savedCameraRotation, savedCameraSize,
                    suspendedCameraBehaviours);
                RestoreGameplayPresentation(hiddenGameplay);
                stageRoot.SetActive(false);
                gameObject.SetActive(false);
            }
        }

        List<GameObject> HideGameplayPresentation()
        {
            var hidden = new List<GameObject>();
            string[] rootNames =
            {
                "Moscow Parallax", "LevelGeometry", "Checkpoint", "Shop", "ExitPortal",
                "Chest", "Crate", "OverheadBar", "RushClock"
            };

            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                bool shouldHide = root.name.EndsWith("(Clone)");
                for (int i = 0; !shouldHide && i < rootNames.Length; i++)
                    shouldHide = root.name == rootNames[i];

                if (shouldHide && root.activeSelf)
                {
                    hidden.Add(root);
                    root.SetActive(false);
                }
            }

            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (canvas.name == "DialogueCanvas" || !canvas.gameObject.activeSelf)
                    continue;
                hidden.Add(canvas.gameObject);
                canvas.gameObject.SetActive(false);
            }

            return hidden;
        }

        static void RestoreGameplayPresentation(List<GameObject> hidden)
        {
            foreach (GameObject item in hidden)
                if (item != null) item.SetActive(true);
        }

        static List<Behaviour> SuspendCameraBehaviours(Camera camera)
        {
            var suspended = new List<Behaviour>();
            if (camera == null) return suspended;

            foreach (Behaviour behaviour in camera.GetComponents<Behaviour>())
            {
                string typeName = behaviour.GetType().Name;
                if (!behaviour.enabled || (typeName != "CameraFollow" && typeName != "SelectiveMonochromeCameraAdapter"))
                    continue;
                behaviour.enabled = false;
                suspended.Add(behaviour);
            }
            return suspended;
        }

        void FrameMausoleum(Camera camera)
        {
            if (camera == null) return;

            SpriteRenderer backdrop = null;
            foreach (SpriteRenderer renderer in stageRoot.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.name != "MausoleumBackdrop") continue;
                backdrop = renderer;
                break;
            }
            if (backdrop == null) return;

            Bounds bounds = backdrop.bounds;
            Vector3 cameraPosition = camera.transform.position;
            cameraPosition.x = bounds.center.x;
            cameraPosition.y = bounds.center.y;
            camera.transform.position = cameraPosition;
            camera.transform.rotation = Quaternion.identity;
            if (camera.orthographic)
            {
                float aspect = Mathf.Max(0.1f, camera.aspect);
                camera.orthographicSize = Mathf.Min(bounds.extents.y, bounds.extents.x / aspect) * 0.97f;
            }
        }

        static void RestoreCamera(Camera camera, Vector3 position, Quaternion rotation, float size,
            List<Behaviour> suspendedBehaviours)
        {
            if (camera != null)
            {
                camera.transform.position = position;
                camera.transform.rotation = rotation;
                if (camera.orthographic) camera.orthographicSize = size;
            }
            foreach (Behaviour behaviour in suspendedBehaviours)
                if (behaviour != null) behaviour.enabled = true;
        }

        void SetupPreview(Transform playerTransform, SpriteRenderer playerRenderer,
            PlayerSpriteAnimator playerAnimator, Rigidbody2D playerBody, Transform weaponVisual)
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
            if (deloreanRenderer != null) deloreanRenderer.gameObject.SetActive(false);
            if (obrezPickupRenderer != null)
                obrezPickupRenderer.gameObject.SetActive(deloreanRenderer == null);
            corpseRenderer.gameObject.SetActive(false);

            if (playerBody != null)
            {
                playerBody.linearVelocity = Vector2.zero;
                playerBody.simulated = false;
            }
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

        IEnumerator MoveActor(Transform actor, SpriteRenderer renderer, float targetX, float speed)
        {
            if (actor == null) yield break;
            float baseY = actor.position.y;
            float phase = 0f;
            if (renderer != null) renderer.flipX = targetX < actor.position.x;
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

        IEnumerator PlayDeloreanAttack()
        {
            if (deloreanRenderer == null || deloreanHiddenPoint == null || deloreanAimPoint == null)
                yield break;

            Transform car = deloreanRenderer.transform;
            Vector3 savedScale = car.localScale;
            car.position = deloreanHiddenPoint.position;
            car.localScale = savedScale;
            deloreanRenderer.color = Color.white;
            deloreanRenderer.gameObject.SetActive(true);

            yield return MoveTransform(car, deloreanAimPoint.position, deloreanMoveSpeed);
            yield return CutsceneManager.Instance.Wait(0.25f);

            Vector3 muzzlePosition = car.position + new Vector3(1.25f, -0.65f, 0f);
            GameFX.Instance?.MuzzleFlash(muzzlePosition, 1);
            AudioManager.Instance?.PlayShot(WeaponKind.Shotgun, AmmoKind.Shells);
            GameFX.Instance?.Shake(0.18f, 0.22f);
            yield return CutsceneManager.Instance.Wait(0.12f);

            GameFX.Instance?.SpawnGibs(car.position, new Color(0.68f, 0.18f, 0.08f), 10);
            GameFX.Instance?.SpawnGibs(car.position, new Color(0.32f, 0.35f, 0.34f), 14);
            GameFX.Instance?.Shake(0.5f, 0.55f);
            GameFX.Instance?.HitStop(0.08f);

            float flashTime = 0f;
            const float flashDuration = 0.24f;
            while (flashTime < flashDuration)
            {
                flashTime += Time.deltaTime;
                float k = Mathf.Clamp01(flashTime / flashDuration);
                deloreanRenderer.color = Color.Lerp(new Color(1f, 0.3f, 0.12f, 1f),
                    new Color(0.16f, 0.08f, 0.06f, 0f), k);
                car.localScale = savedScale * Mathf.Lerp(1f, 1.14f, k);
                yield return null;
            }

            deloreanRenderer.gameObject.SetActive(false);
            car.localScale = savedScale;
            deloreanRenderer.color = Color.white;

            if (obrezPickupRenderer == null) yield break;

            Transform obrez = obrezPickupRenderer.transform;
            Vector3 landingPosition = obrez.position;
            Vector3 dropStart = deloreanAimPoint.position + new Vector3(0.85f, -0.75f, 0f);
            obrez.position = dropStart;
            obrez.gameObject.SetActive(true);

            float dropTime = 0f;
            while (dropTime < obrezDropDuration)
            {
                dropTime += Time.deltaTime;
                float k = Mathf.Clamp01(dropTime / obrezDropDuration);
                Vector3 position = Vector3.Lerp(dropStart, landingPosition, k);
                position.y += Mathf.Sin(k * Mathf.PI) * 0.75f;
                obrez.position = position;
                yield return null;
            }
            obrez.position = landingPosition;
        }

        static IEnumerator MoveTransform(Transform actor, Vector3 target, float speed)
        {
            if (actor == null) yield break;
            while (Vector3.Distance(actor.position, target) > 0.03f)
            {
                actor.position = Vector3.MoveTowards(actor.position, target, speed * Time.deltaTime);
                yield return null;
            }
            actor.position = target;
        }

        IEnumerator TransformOfficer(SpriteRenderer human, SpriteRenderer infected, SpriteRenderer floor)
        {
            float groundY = human.bounds.min.y;
            infected.transform.position = human.transform.position;
            infected.flipX = human.flipX;
            infected.color = new Color(1f, 1f, 1f, 0f);
            infected.gameObject.SetActive(true);
            Vector3 infectedPosition = infected.transform.position;
            infectedPosition.y += groundY - infected.bounds.min.y;
            infected.transform.position = infectedPosition;

            if (floor != null)
            {
                floor.transform.position = new Vector3(human.transform.position.x, groundY - 0.02f, 0f);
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
            AudioManager.Instance?.PlayShot(WeaponKind.Shotgun, AmmoKind.Shells);
            AudioManager.Instance?.PlayEnemyDeath();
        }

        static void RestorePlayer(Transform playerTransform, SpriteRenderer playerRenderer,
            PlayerSpriteAnimator playerAnimator, Transform weaponVisual,
            Vector3 position, Quaternion rotation, Sprite sprite, Color color,
            bool rendererEnabled, int sortingOrder, bool animatorEnabled, bool weaponActive,
            Rigidbody2D playerBody, bool bodySimulated, Vector2 bodyVelocity)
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
            if (playerBody != null)
            {
                playerBody.linearVelocity = bodyVelocity;
                playerBody.simulated = bodySimulated;
            }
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
