// Yang ditampilkan bar boss di HUD.
public interface IBoss
{
    TextId Title { get; }
    bool IsFighting { get; }
    float Remaining { get; } // 1 utuh, 0 kalah
}
