using UnityEngine;
using UnityEngine.Rendering;

// Global Volume (Bloom, Color Adjustments, Vignette) включается и выключается вместе с Juice.On.
[RequireComponent(typeof(Volume))]
public class JuiceVolume : MonoBehaviour
{
    Volume volume;

    void Awake()
    {
        volume = GetComponent<Volume>();
    }

    void OnEnable()
    {
        Juice.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        Juice.Changed -= Apply;
    }

    void Apply()
    {
        if (volume != null)
            volume.enabled = Juice.On;
    }
}
