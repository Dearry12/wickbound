using UnityEngine;

// Kejadian singkat di latar saat Kindler lewat. Permainan tidak berhenti, dan hanya terjadi sekali.
public class StoryMoment : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Vector2 size = new Vector2(10f, 8f);
    [SerializeField] private float length = 6f;
    [SerializeField] private TimedPart[] parts;
    [SerializeField] private Sound sound;

    private float time = -1f;

    public bool HasPlayed => time >= length;

    private void Start()
    {
        ShowParts(-1f);
    }

    private void Update()
    {
        if (HasPlayed) return;

        if (time < 0f)
        {
            Vector2 offset = player.position - transform.position;
            if (Mathf.Abs(offset.x) > size.x * 0.5f || Mathf.Abs(offset.y) > size.y * 0.5f) return;

            time = 0f;
            AudioManager.Play(sound);
        }

        time += Time.deltaTime;
        ShowParts(time);
    }

    private void ShowParts(float now)
    {
        foreach (TimedPart part in parts) part.Show(now);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, size);
    }
}
