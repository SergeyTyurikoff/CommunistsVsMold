using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kommunisty.Visual
{
    /// <summary>
    /// Publishes the desired black-and-white palette to rendering adapters.
    ///
    /// This component intentionally does not create materials, modify sprites, or
    /// attach itself to a camera. A rendering adapter can subscribe to its state
    /// and apply it to a material or an explicitly excluded UI overlay.
    /// </summary>
    public sealed class VisualPaletteController : MonoBehaviour
    {
        public static VisualPaletteController Instance { get; private set; }

        /// <summary>Latest state, or a no-op state if no controller exists.</summary>
        public static VisualPaletteState CurrentState { get; private set; } = VisualPaletteState.Disabled;

        /// <summary>Raised after any palette setting changes.</summary>
        public static event Action<VisualPaletteState> StateChanged;

        [Header("Monochrome world")]
        [SerializeField] bool monochromeWorld = true;
        [SerializeField] Color primaryAccentColor = Color.red;
        [SerializeField, Min(0f)] float primaryAccentTolerance = 0.15f;

        [Header("Temporary boss accent")]
        [SerializeField] bool bossAccentEnabled;
        [SerializeField] Color bossAccentColor = Color.magenta;
        [SerializeField, Min(0f)] float bossAccentTolerance = 0.15f;

        [Header("Independent layers")]
        [Tooltip("A blood overlay adapter must render after the monochrome world pass.")]
        [SerializeField] bool protectBloodOverlay = true;
        [Tooltip("Only a cutscene adapter should consume this flag.")]
        [SerializeField] bool cutsceneFilmGrainEnabled;

        readonly HashSet<IVisualPaletteTarget> targets = new HashSet<IVisualPaletteTarget>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            PublishState();
        }

        void OnDestroy()
        {
            if (Instance != this) return;

            Instance = null;
            targets.Clear();
            CurrentState = VisualPaletteState.Disabled;
            StateChanged?.Invoke(CurrentState);
        }

        void OnValidate()
        {
            primaryAccentTolerance = Mathf.Max(0f, primaryAccentTolerance);
            bossAccentTolerance = Mathf.Max(0f, bossAccentTolerance);
            if (Application.isPlaying && Instance == this) PublishState();
        }

        public void SetWorldMonochrome(bool enabled)
        {
            if (monochromeWorld == enabled) return;
            monochromeWorld = enabled;
            PublishState();
        }

        public void SetPrimaryAccent(Color color, float tolerance)
        {
            primaryAccentColor = color;
            primaryAccentTolerance = Mathf.Max(0f, tolerance);
            PublishState();
        }

        public void SetBossAccent(bool enabled, Color color, float tolerance)
        {
            bossAccentEnabled = enabled;
            bossAccentColor = color;
            bossAccentTolerance = Mathf.Max(0f, tolerance);
            PublishState();
        }

        public void SetBloodOverlayProtection(bool enabled)
        {
            if (protectBloodOverlay == enabled) return;
            protectBloodOverlay = enabled;
            PublishState();
        }

        public void SetCutsceneFilmGrain(bool enabled)
        {
            if (cutsceneFilmGrainEnabled == enabled) return;
            cutsceneFilmGrainEnabled = enabled;
            PublishState();
        }

        /// <summary>Registers an adapter and immediately synchronizes it with the current state.</summary>
        public void RegisterTarget(IVisualPaletteTarget target)
        {
            if (target == null || !targets.Add(target)) return;
            target.ApplyVisualPalette(CurrentState);
        }

        public void UnregisterTarget(IVisualPaletteTarget target)
        {
            if (target != null) targets.Remove(target);
        }

        void PublishState()
        {
            CurrentState = new VisualPaletteState(
                monochromeWorld,
                primaryAccentColor,
                primaryAccentTolerance,
                bossAccentEnabled,
                bossAccentColor,
                bossAccentTolerance,
                protectBloodOverlay,
                cutsceneFilmGrainEnabled);

            foreach (IVisualPaletteTarget target in targets)
            {
                target.ApplyVisualPalette(CurrentState);
            }

            StateChanged?.Invoke(CurrentState);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStaticState()
        {
            Instance = null;
            CurrentState = VisualPaletteState.Disabled;
            StateChanged = null;
        }
    }
}
