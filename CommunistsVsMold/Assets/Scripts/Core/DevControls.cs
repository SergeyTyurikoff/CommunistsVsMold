using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kommunisty
{
    /// <summary>
    /// Dev/служебные клавиши (PORT_SPEC): T — следующий биом, Y — предыдущий биом,
    /// R — рестарт текущего биома (с начала). Через <see cref="BiomeManager"/>.
    /// </summary>
    public class DevControls : MonoBehaviour
    {
        bool forestPlaytestPrepared;
        bool introPreviewPrepared;
        bool gameplayHasStarted;

        void Start()
        {
#if UNITY_EDITOR
            string marker = PreviewRequestPath();
            if (File.Exists(marker)) StartCoroutine(AutoLaunchIntroPreview(marker));
#endif
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || BiomeManager.Instance == null) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Time.timeScale > 0f) gameplayHasStarted = true;
            if (kb.f1Key.wasPressedThisFrame) PrepareForestPlaytest();
            if (kb.f2Key.wasPressedThisFrame) PrepareIntroPreview();
#endif
            if (kb.tKey.wasPressedThisFrame) BiomeManager.Instance.NextBiome();
            if (kb.yKey.wasPressedThisFrame) BiomeManager.Instance.PrevBiome();
            if (kb.rKey.wasPressedThisFrame) BiomeManager.Instance.RestartBiome();
        }

        /// <summary>
        /// Dev-only shortcut for iterating on the first gameplay biome. Use F1 on the title
        /// screen, before Enter: the intro has not started yet, so its auto-start can be
        /// disabled without interrupting a running story coroutine.
        /// </summary>
        void PrepareForestPlaytest()
        {
            if (forestPlaytestPrepared) return;

            if (CutsceneManager.IsPlaying)
            {
                Debug.LogWarning("Forest playtest: restart Play Mode and press F1 before Enter; a running cutscene is not interrupted.");
                return;
            }

            var intro = FindAnyObjectByType<IntroCutscene>(FindObjectsInactive.Include);
            if (intro != null) intro.gameObject.SetActive(false);

            BiomeManager.Instance.GoToBiome(1);
            forestPlaytestPrepared = true;
            Debug.Log("Forest playtest prepared. Press Enter to start directly in biome 1 (Forest).");
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// F2 на стартовом экране включает только ручной preview интро. Сам сценарий
        /// начнётся обычным Enter, когда GameUI вернёт timeScale=1.
        /// </summary>
        void PrepareIntroPreview()
        {
            if (introPreviewPrepared) return;
            if (gameplayHasStarted || Time.timeScale > 0f)
            {
                Debug.LogWarning("Mausoleum preview: restart Play Mode and press F2 on the title screen before Enter.");
                return;
            }
            if (CutsceneManager.IsPlaying) return;

            var intro = FindAnyObjectByType<IntroCutscene>(FindObjectsInactive.Include);
            if (intro == null)
            {
                Debug.LogWarning("Mausoleum preview: IntroCutscene was not found.");
                return;
            }

            intro.gameObject.SetActive(true);
            intro.enabled = true;
            introPreviewPrepared = true;
            FindAnyObjectByType<GameUI>(FindObjectsInactive.Include)?.StartCinematicPreview();
            intro.Begin();
            Debug.Log("Mausoleum preview started.");
        }

        IEnumerator AutoLaunchIntroPreview(string marker)
        {
            yield return null;
            yield return null;
            var intro = FindAnyObjectByType<IntroCutscene>(FindObjectsInactive.Include);
            if (intro == null)
            {
                Debug.LogError("Mausoleum preview auto-launch failed: IntroCutscene was not found.");
                yield break;
            }
            gameplayHasStarted = false;
            intro.gameObject.SetActive(true);
            intro.enabled = true;
            introPreviewPrepared = true;
            FindAnyObjectByType<GameUI>(FindObjectsInactive.Include)?.StartCinematicPreview();
            intro.Begin();
            if (File.Exists(marker)) File.Delete(marker);
            Debug.Log("Mausoleum preview launched automatically from the editor command.");
        }

        static string PreviewRequestPath()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "MausoleumPreview.request"));
        }
#endif
    }
}
