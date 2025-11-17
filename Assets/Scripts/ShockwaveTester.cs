using UnityEngine;

public class ShockwaveTester : MonoBehaviour
{
    public ScreenShockwaveEffect effect;

    private void Awake()
    {
        if (effect == null)
            effect = GetComponent<ScreenShockwaveEffect>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("[ShockwaveTester] Space pressed → Play()");
            if (effect != null) { }
                //effect.Trigger();
            else
                Debug.LogWarning("[ShockwaveTester] effect reference is NULL.");
        }
    }
}
