// Yang ditampilkan bar boss di HUD.
public interface IBoss
{
    TextId Title { get; }
    bool IsFighting { get; }
    float Remaining { get; } // 1 utuh, 0 kalah

    // Satu kalimat di dekat bar tentang apa yang harus dilakukan sekarang, dan jumlah ruas barnya. Boleh kosong.
    TextId Advice => TextId.None;
    int Segments => 0;
}
