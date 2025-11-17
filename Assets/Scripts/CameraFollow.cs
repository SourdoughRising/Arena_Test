using UnityEngine;

/// <summary>
/// Simple multi-target camera follow for 2D/2.5D combat.
/// Computes midpoint between two targets and smoothly moves / zooms camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Targets")]
    public Transform targetA;
    public Transform targetB;

    [Header("Offsets & Limits")]
    public float verticalOffset = 1f;
    public float minOrthoSize = 4f;
    public float maxOrthoSize = 12f;
    public float extraSizePadding = 2f;

    [Header("Smoothing")]
    public float positionLerpSpeed = 5f;
    public float sizeLerpSpeed = 5f;

    private Camera _cam;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (targetA == null && targetB == null)
            return;

        // Determine focus position
        Vector3 focusPos;
        if (targetA != null && targetB != null)
        {
            focusPos = (targetA.position + targetB.position) * 0.5f;
        }
        else
        {
            var single = targetA != null ? targetA : targetB;
            focusPos = single.position;
        }

        focusPos.y += verticalOffset;
        focusPos.z = transform.position.z;

        // Smooth position
        transform.position = Vector3.Lerp(transform.position, focusPos, positionLerpSpeed * Time.deltaTime);

        // Zoom logic
        float desiredSize = minOrthoSize;

        if (targetA != null && targetB != null)
        {
            float horizontalDist = Mathf.Abs(targetA.position.x - targetB.position.x);
            float verticalDist = Mathf.Abs(targetA.position.y - targetB.position.y);
            float neededSize = Mathf.Max(horizontalDist, verticalDist) * 0.5f + extraSizePadding;
            desiredSize = Mathf.Clamp(neededSize, minOrthoSize, maxOrthoSize);
        }

        _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, desiredSize, sizeLerpSpeed * Time.deltaTime);
    }

    public void SetTargets(Transform a, Transform b)
    {
        targetA = a;
        targetB = b;
    }

    public void ClearTargets()
    {
        targetA = null;
        targetB = null;
    }

    public void SetOrthoSizeLimits(float min, float max)
    {
        minOrthoSize = min;
        maxOrthoSize = max;
    }

    public void SetVerticalOffset(float offset)
    {
        verticalOffset = offset;
    }
}
