using UnityEngine;

namespace Kommunisty.Visual
{
    /// <summary>
    /// Built-in render pipeline adapter for <see cref="VisualPaletteController"/>.
    /// Attach only to a camera that renders the game world. ScreenSpaceOverlay
    /// canvases are composed after OnRenderImage and therefore remain coloured.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SelectiveMonochromeCameraAdapter : MonoBehaviour, IVisualPaletteTarget
    {
        const string ShaderName = "Kommunisty/Selective Monochrome";

        [Tooltip("Optional explicit reference. If empty, the built-in shader is found by name.")]
        [SerializeField] Shader selectiveMonochromeShader;
        [SerializeField, Range(0f, 0.12f)] float filmGrainStrength = 0.035f;

        Material material;
        VisualPaletteState latestState = VisualPaletteState.Disabled;
        bool reportedMissingShader;

        void OnEnable()
        {
            latestState = VisualPaletteController.CurrentState;
            VisualPaletteController.StateChanged += ApplyVisualPalette;
            RegisterWithController();
        }

        void OnDisable()
        {
            VisualPaletteController.StateChanged -= ApplyVisualPalette;
            if (VisualPaletteController.Instance != null)
            {
                VisualPaletteController.Instance.UnregisterTarget(this);
            }
        }

        void OnDestroy()
        {
            if (material == null) return;
            Destroy(material);
            material = null;
        }

        void OnValidate()
        {
            filmGrainStrength = Mathf.Clamp(filmGrainStrength, 0f, 0.12f);
            if (Application.isPlaying) ApplyMaterialProperties();
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            // No palette controller means no visual change and no accidental effect.
            if (!latestState.IsWorldMonochrome && !latestState.IsCutsceneFilmGrainEnabled)
            {
                Graphics.Blit(source, destination);
                return;
            }

            if (!EnsureMaterial())
            {
                Graphics.Blit(source, destination);
                return;
            }

            ApplyMaterialProperties();
            Graphics.Blit(source, destination, material);
        }

        public void ApplyVisualPalette(VisualPaletteState state)
        {
            latestState = state;
            ApplyMaterialProperties();
        }

        void RegisterWithController()
        {
            if (VisualPaletteController.Instance != null)
            {
                VisualPaletteController.Instance.RegisterTarget(this);
            }
        }

        bool EnsureMaterial()
        {
            if (material != null) return true;

            Shader shader = selectiveMonochromeShader != null
                ? selectiveMonochromeShader
                : Shader.Find(ShaderName);
            if (shader == null || !shader.isSupported)
            {
                if (!reportedMissingShader)
                {
                    Debug.LogWarning($"{nameof(SelectiveMonochromeCameraAdapter)} requires a supported '{ShaderName}' shader.", this);
                    reportedMissingShader = true;
                }
                return false;
            }

            material = new Material(shader)
            {
                name = "Selective Monochrome (Runtime)",
                hideFlags = HideFlags.HideAndDontSave
            };
            return true;
        }

        void ApplyMaterialProperties()
        {
            if (!EnsureMaterial()) return;

            material.SetFloat("_MonochromeEnabled", latestState.IsWorldMonochrome ? 1f : 0f);
            material.SetColor("_PrimaryAccentColor", latestState.PrimaryAccentColor);
            material.SetFloat("_PrimaryAccentTolerance", latestState.PrimaryAccentTolerance);
            material.SetFloat("_BossAccentEnabled", latestState.IsBossAccentEnabled ? 1f : 0f);
            material.SetColor("_BossAccentColor", latestState.BossAccentColor);
            material.SetFloat("_BossAccentTolerance", latestState.BossAccentTolerance);
            material.SetFloat("_FilmGrainEnabled", latestState.IsCutsceneFilmGrainEnabled ? 1f : 0f);
            material.SetFloat("_FilmGrainStrength", filmGrainStrength);
        }
    }
}
