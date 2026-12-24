using UnityEngine;

// Dipasang bersama AudioListener. Suara yang menumpuk terlalu keras dibulatkan puncaknya,
// supaya tidak pecah saat volume penuh. Suara biasa lewat tanpa berubah.
[RequireComponent(typeof(AudioListener))]
public class AudioLimiter : MonoBehaviour
{
    private const float Knee = 0.7f; // di bawah ini tidak disentuh

    // Dipanggil dari thread audio, jadi tidak boleh memakai API Unity lain.
    private void OnAudioFilterRead(float[] samples, int channels)
    {
        for (int i = 0; i < samples.Length; i++)
        {
            float loudness = samples[i] < 0f ? -samples[i] : samples[i];
            if (loudness <= Knee) continue;

            // Mendekati 1 perlahan, tidak pernah melewatinya.
            float over = (loudness - Knee) / (1f - Knee);
            float limited = Knee + (1f - Knee) * (over / (1f + over));
            samples[i] = samples[i] < 0f ? -limited : limited;
        }
    }
}
