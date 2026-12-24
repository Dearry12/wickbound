using UnityEngine;

// Dipasang di CameraRig. Mencari ruangan tempat Kindler berada, lalu memberi tahu kamera dan batas jatuhnya.
// Berjalan sebelum CameraFollow, tetapi setelah GameProgress memindahkan Kindler.
[DefaultExecutionOrder(-10)]
public class RoomTracker : MonoBehaviour
{
    [SerializeField] private KindlerHealth player;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private Room[] rooms;

    private Room current;

    // Dibaca oleh pengujian.
    public Room Current => current;

    private void Start()
    {
        Track();
        player.Respawned += JumpToPlayer;
    }

    private void OnDestroy()
    {
        player.Respawned -= JumpToPlayer;
    }

    private void Update()
    {
        Track();
    }

    private void Track()
    {
        Vector2 position = player.transform.position;
        if (current != null && current.Contains(position)) return;

        // Di luar semua ruangan (misalnya sedang jatuh ke jurang): tetap di ruangan terakhir.
        foreach (Room room in rooms)
        {
            if (!room.Contains(position)) continue;

            Enter(room);
            return;
        }
    }

    private void Enter(Room room)
    {
        current = room;
        player.FallLimit = current.FallLimit;
        cameraFollow.SetRoom(current.Center, current.Size);
    }

    // Checkpoint bisa jauh sekali. Kamera langsung berpindah, tidak melintasi seluruh menara.
    private void JumpToPlayer()
    {
        Track();
        cameraFollow.Snap();
    }
}
