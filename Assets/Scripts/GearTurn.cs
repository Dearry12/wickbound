using UnityEngine;

// Roda di latar yang berputar satu gigi, lalu diam lagi. Jeda 0: berputar terus.
public class GearTurn : MonoBehaviour
{
    [SerializeField] private float stepAngle = 30f;
    [SerializeField] private float turnTime = 1.2f;
    [SerializeField] private float restTime = 3f;

    private float angle;

    private void Update()
    {
        float cycle = turnTime + restTime;
        float turns = Mathf.Floor(Time.time / cycle);
        float part = Mathf.Clamp01(Mathf.Repeat(Time.time, cycle) / turnTime);
        if (restTime > 0f) part = part * part * (3f - 2f * part);
        angle = (turns + part) * stepAngle;

        // Berputar per dua derajat, supaya pikselnya tidak berdenyut.
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(angle / 2f) * 2f);
    }
}
