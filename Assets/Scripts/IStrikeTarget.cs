// Kontrak untuk semua yang bisa dipukul Kindler: musuh, dummy, nanti Soot Knot.
// KindlerStrike tidak perlu tahu siapa yang dipukulnya.
public interface IStrikeTarget
{
    void TakeHit(int damage, float direction, float knockbackDistance, bool isBurst);
}
