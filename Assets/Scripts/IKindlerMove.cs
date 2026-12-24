// Gerakan khusus yang mengambil alih Kindler: Melt, Wickline, dan Fuse Ride.
// KindlerMovement memanggil Step setiap langkah fisika sampai gerakannya melepas kendali.
public interface IKindlerMove
{
    void Step(float time);

    // Diminta berhenti, misalnya karena terkena serangan. False kalau belum bisa, seperti saat meleleh di celah sempit.
    bool TryStop();

    // Dipaksa berhenti karena Kindler dipindahkan.
    void Stop();
}
