using UnityEngine;

namespace Kommunisty.Visual
{
    /// <summary>
    /// Immutable description of the game's colour treatment.
    /// A rendering adapter decides how to apply this state to a camera, sprites,
    /// or a UI layer; this type deliberately has no rendering side effects.
    /// </summary>
    public readonly struct VisualPaletteState
    {
        /// <summary>Whether the world should be rendered in monochrome.</summary>
        public bool IsWorldMonochrome { get; }

        /// <summary>The colour that remains visible in the monochrome world.</summary>
        public Color PrimaryAccentColor { get; }

        /// <summary>Maximum colour distance used by an adapter to preserve the primary accent.</summary>
        public float PrimaryAccentTolerance { get; }

        /// <summary>Whether a temporary second accent, normally used by a boss, is active.</summary>
        public bool IsBossAccentEnabled { get; }

        public Color BossAccentColor { get; }
        public float BossAccentTolerance { get; }

        /// <summary>
        /// Blood overlay is rendered after a monochrome pass and must therefore retain its colour.
        /// </summary>
        public bool IsBloodOverlayProtected { get; }

        /// <summary>Enables film grain only for a cutscene adapter/layer.</summary>
        public bool IsCutsceneFilmGrainEnabled { get; }

        public VisualPaletteState(
            bool isWorldMonochrome,
            Color primaryAccentColor,
            float primaryAccentTolerance,
            bool isBossAccentEnabled,
            Color bossAccentColor,
            float bossAccentTolerance,
            bool isBloodOverlayProtected,
            bool isCutsceneFilmGrainEnabled)
        {
            IsWorldMonochrome = isWorldMonochrome;
            PrimaryAccentColor = primaryAccentColor;
            PrimaryAccentTolerance = Mathf.Max(0f, primaryAccentTolerance);
            IsBossAccentEnabled = isBossAccentEnabled;
            BossAccentColor = bossAccentColor;
            BossAccentTolerance = Mathf.Max(0f, bossAccentTolerance);
            IsBloodOverlayProtected = isBloodOverlayProtected;
            IsCutsceneFilmGrainEnabled = isCutsceneFilmGrainEnabled;
        }

        /// <summary>Safe fallback for adapters before a controller has been created.</summary>
        public static VisualPaletteState Disabled => new VisualPaletteState(
            false,
            Color.red,
            0.15f,
            false,
            Color.magenta,
            0.15f,
            true,
            false);
    }

    /// <summary>
    /// Implemented by a material, camera, or UI adapter. The adapter owns actual
    /// rendering; it should keep blood UI outside its monochrome pass.
    /// </summary>
    public interface IVisualPaletteTarget
    {
        void ApplyVisualPalette(VisualPaletteState state);
    }
}
