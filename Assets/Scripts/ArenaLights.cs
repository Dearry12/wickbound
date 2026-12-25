using UnityEngine;
using UnityEngine.Rendering.Universal;

// Cahaya arena The Snuffer: empat pelita, dan cahaya dunia yang redup.
// Di fase kedua semuanya dipadamkan, lalu pemain menyalakan pelitanya satu per satu.
public class ArenaLights : MonoBehaviour
{
    [SerializeField] private Lamp[] lamps;
    [SerializeField] private Light2D worldLight;

    private float worldIntensity;

    public bool AllLit => UnlitCount == 0;

    public int UnlitCount
    {
        get
        {
            int unlit = 0;
            foreach (Lamp lamp in lamps) if (!lamp.IsLit) unlit++;
            return unlit;
        }
    }

    private void Awake()
    {
        worldIntensity = worldLight.intensity;
    }

    public void PutOutAll()
    {
        worldLight.intensity = 0f;
        foreach (Lamp lamp in lamps) lamp.PutOut();
    }

    public void PutOutNearest(Vector2 position)
    {
        Lamp nearest = lamps[0];
        foreach (Lamp lamp in lamps)
        {
            if (Distance(lamp, position) < Distance(nearest, position)) nearest = lamp;
        }

        nearest.PutOut();
    }

    public void Restore()
    {
        worldLight.intensity = worldIntensity;
        foreach (Lamp lamp in lamps) lamp.Restore();
    }

    private static float Distance(Lamp lamp, Vector2 position)
    {
        return Mathf.Abs(lamp.transform.position.x - position.x);
    }
}
