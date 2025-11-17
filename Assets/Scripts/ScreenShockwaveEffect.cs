using UnityEngine;

/// <summary>
/// Simple fullscreen shockwave for the debug shader "Custom/ScreenShockwaveDebug".
/// Shader properties:
///   float _Radius   (0..2)
///   float _Strength (0..1)
///   float4 _Tint    (unused here)
///
/// Attach to the quad under Main Camera.
/// Call Trigger() to play once.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ScreenShockwaveEffect : MonoBehaviour
{
    [Header("Animation")]
    [Tooltip("Maximum radius to expand to (shader expects 0..2).")]
    public float maxRadius = 1.2f;

    [Tooltip("Maximum strength/opacity at the start of the wave.")]
    public float maxStrength = 1f;

    [Tooltip("Duration of the shockwave animation in seconds.")]
    public float duration = 0.5f;

    private const string RadiusProp = "_Radius";
    private const string StrengthProp = "_Strength";

    private Renderer _renderer;
    private Material _material;

    private float _timer;
    private bool _playing;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer != null)
            _material = _renderer.material;

        // Force the effect off at start
        if (_material != null)
        {
            if (_material.HasProperty(RadiusProp))
                _material.SetFloat(RadiusProp, 0f);

            if (_material.HasProperty(StrengthProp))
                _material.SetFloat(StrengthProp, 0f);
        }
    }

    private void OnDisable()
    {
        // Make sure it's off when disabled
        if (_material != null)
        {
            if (_material.HasProperty(RadiusProp))
                _material.SetFloat(RadiusProp, 0f);

            if (_material.HasProperty(StrengthProp))
                _material.SetFloat(StrengthProp, 0f);
        }

        _playing = false;
        _timer = 0f;
    }

    private void Update()
    {
        if (!_playing || _material == null)
            return;

        _timer += Time.deltaTime;
        float t = _timer / duration;

        if (t >= 1f)
        {
            _playing = false;

            // Turn it fully off
            if (_material.HasProperty(RadiusProp))
                _material.SetFloat(RadiusProp, maxRadius);

            if (_material.HasProperty(StrengthProp))
                _material.SetFloat(StrengthProp, 0f);

            return;
        }

        // Expand radius and fade strength
        float radius = Mathf.Lerp(0f, maxRadius, t);
        float strength = Mathf.Lerp(maxStrength, 0f, t);

        if (_material.HasProperty(RadiusProp))
            _material.SetFloat(RadiusProp, radius);

        if (_material.HasProperty(StrengthProp))
            _material.SetFloat(StrengthProp, strength);
    }

    /// <summary>
    /// Play the shockwave once. With this debug shader, it is always centered.
    /// </summary>
    public void Trigger()
    {
        if (_material == null)
            return;

        _timer = 0f;
        _playing = true;

        if (_material.HasProperty(RadiusProp))
            _material.SetFloat(RadiusProp, 0f);

        if (_material.HasProperty(StrengthProp))
            _material.SetFloat(StrengthProp, maxStrength);
    }
}
