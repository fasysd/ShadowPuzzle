using System.Collections.Generic;
using UnityEngine;

namespace ShadowPuzzle
{
    /// <summary>
    /// Optional per-object override for SelectiveBloomFeature.
    /// Objects on the configured glowLayerMask without this component automatically
    /// fall back to the default settings on SelectiveBloomFeature.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("ShadowPuzzle/Selective Bloom Override")]
    public class SelectiveBloomOverride : MonoBehaviour
    {
        private static readonly HashSet<SelectiveBloomOverride> s_ActiveOverrides = new HashSet<SelectiveBloomOverride>();

        public static bool HasActiveOverrides => s_ActiveOverrides.Count > 0;
        public static IReadOnlyCollection<SelectiveBloomOverride> ActiveOverrides => s_ActiveOverrides;

        [Tooltip("Apply override to all child Renderers as well.")]
        public bool includeChildren = true;

        [Tooltip("Completely disable bloom on this object even if it is on a Glow layer.")]
        public bool disableBloom = false;

        [Header("Overrides (Leave unchecked to use SelectiveBloomFeature defaults)")]
        public bool overrideTintColor = false;
        [ColorUsage(false, true)]
        public Color tintColor = Color.white;

        public bool overrideBloomIntensity = false;
        [Range(0f, 5f)]
        public float bloomIntensity = 1.4f;

        public bool overrideSurfaceBoost = false;
        [Range(0f, 3f)]
        public float surfaceBoost = 0.35f;

        private readonly List<Renderer> _renderers = new List<Renderer>();

        public IReadOnlyList<Renderer> Renderers => _renderers;

        private void OnEnable()
        {
            RefreshRenderers();
            s_ActiveOverrides.Add(this);
        }

        private void OnDisable()
        {
            s_ActiveOverrides.Remove(this);
        }

        private void OnDestroy()
        {
            s_ActiveOverrides.Remove(this);
        }

        private void OnTransformChildrenChanged()
        {
            RefreshRenderers();
        }

        private void OnValidate()
        {
            RefreshRenderers();
        }

        /// <summary>
        /// Updates the cached list of Renderers. Call this after dynamically adding/removing child Renderers.
        /// </summary>
        public void RefreshRenderers()
        {
            _renderers.Clear();
            if (includeChildren)
            {
                GetComponentsInChildren(true, _renderers);
            }
            else
            {
                GetComponents(_renderers);
            }
        }

        /// <summary>
        /// Computes linear RGB bloom and surface boost factors, falling back to feature defaults for unchecked overrides.
        /// </summary>
        public void ResolveFactors(SelectiveBloomFeature.Settings defaults, out Vector4 bloomFactor, out Vector4 surfaceFactor)
        {
            if (disableBloom)
            {
                bloomFactor = Vector4.zero;
                surfaceFactor = Vector4.zero;
                return;
            }

            Color tint = overrideTintColor ? tintColor : defaults.tintColor;
            float bloomInt = overrideBloomIntensity ? bloomIntensity : defaults.bloomIntensity;
            float surfBoost = overrideSurfaceBoost ? surfaceBoost : defaults.surfaceBoost;

            Color linearTint = (QualitySettings.activeColorSpace == ColorSpace.Linear) ? tint.linear : tint;

            bloomFactor = new Vector4(linearTint.r * bloomInt, linearTint.g * bloomInt, linearTint.b * bloomInt, 1f);
            surfaceFactor = new Vector4(linearTint.r * surfBoost, linearTint.g * surfBoost, linearTint.b * surfBoost, 1f);
        }

        public void SetTintColor(Color color)
        {
            tintColor = color;
        }
    }
}
