// Kontrak untuk semua yang bisa dipukul Kindler: musuh, dummy, nanti Soot Knot.
// KindlerStrike tidak perlu tahu siapa yang dipukulnya.
// Mengembalikan false kalau pukulannya memantul, supaya gambar dan suaranya berbeda.
public interface IStrikeTarget
{
    bool TakeHit(int damage, float direction, float knockbackDistance, bool isBurst);
}
