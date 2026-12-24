# Catatan belajar: arena, latar, efek, UI, suara, animasi, dan simpanan

Catatan untuk 24 Desember 2026. Model, gambar, dan kode di bagian ini dikerjakan Claude atas arahan
saya. Catatan ini untuk memahami cara kerjanya, supaya saya bisa menjelaskan dan mengubahnya sendiri.

## Yang dipelajari

### Membuat arena

- **Dari 3D ke pixel art.** Batu, lengkung, dan patung dimodelkan di Blender, lalu dilihat lurus dari
  samping oleh kamera ortografik (kamera tanpa perspektif). Hasilnya dirender 32 piksel per unit,
  sama dengan Kindler, jadi ukuran pikselnya cocok.
- **Palet yang dikunci.** Setiap piksel diganti dengan warna terdekat dari palet. Ini yang membuat
  banyak gambar terasa berasal dari satu dunia.
- **Oranye punya arti.** Warna api hanya untuk Kindler dan benda yang bisa menyala. Batu tetap
  dingin, jadi mata langsung menuju hal yang penting.
- **Gambar yang bersambung.** Batu yang terpotong di tepi kanan muncul lagi di tepi kiri. Satu gambar
  sepanjang 12 unit bisa menutup lantai sepanjang apa pun.
- **Gambar terpisah dari collider.** Bentuk yang terlihat boleh berubah, collider-nya tetap. Karena
  itu rasa bermain tidak ikut berubah saat arenanya diganti.

### Latar dan kedalaman

- **Paralaks.** Dinding jauh bergerak 0,2 kali, tiang dan patung 0,5 kali, area bermain 1 kali, dan
  rantai depan 1,2 kali. Perbedaan kecepatan ini yang terbaca sebagai jarak.
- **Latar harus mengalah.** Latar dibuat lebih gelap daripada area bermain supaya Kindler dan
  pijakan tetap paling mudah dibaca.

### Cahaya dan efek

- **Dua jenis material.** Lit terkena cahaya, jadi gelap saat Wick turun. Unlit selalu terlihat.
  Batu memakai Lit. Api dan dua baris piksel di tepi pijakan memakai Unlit.
- **Api.** Enam frame yang berulang. Script `WorldFire` menampilkannya hanya selama cahayanya menyala.
- **Suar.** Cahayanya mulai pucat, lalu menghangat selama 3 detik. Perubahan pelan membuat menyalakan
  sesuatu terasa berarti.
- **Pecahan.** Soot Knot melepas 14 keping sekali saja lewat Particle System saat pecah.

### UI dan suara

- **Bentuk ikut bercerita.** Nyawa berupa segel lilin dan Wick berupa batang lilin. Segel retak
  selama 0,5 detik sebelum kosong, supaya jelas mana yang baru hilang.
- **Petunjuk mengikuti alat.** Ikonnya berganti menurut alat yang terakhir dipakai: keyboard atau
  controller.
- **Suara berlapis.** Satu pukulan terdiri dari beberapa rekaman pendek, dan ambience mengecil
  sesaat supaya benturannya terdengar.

### Animasi dan simpanan

- **Anchor.** Satu data menyimpan letak kepala, tangan, dan syal untuk 49 frame badan. `KindlerRig`
  menempelkan bagian-bagian itu di LateUpdate, setelah Animator mengganti gambarnya.
- **Pose tanpa jaring transisi.** Satu fungsi, `ChoosePose()`, memilih pose dari yang paling penting.
  Pemain tidak pernah menunggu animasi selesai.
- **Simpanan yang aman.** Progres ditulis ke file baru dulu, baru menggantikan yang lama. Yang lama
  menjadi cadangan kalau file utamanya rusak.

## Masalah yang ditemui

### Tulisan petunjuk pecah
- **Yang terjadi:** tulisan "NYALAKAN" kehilangan sebagian hurufnya.
- **Penyebab:** gambarnya selebar 49 piksel dan titik tengahnya jatuh di setengah piksel.
- **Solusi:** titik acuan dipindah ke pojok kiri bawah dan posisinya dibulatkan ke piksel utuh.
- **Pelajaran:** di pixel art, posisi sama pentingnya dengan gambarnya.

### Pecahan Soot Knot memakai gambar yang salah
- **Yang terjadi:** setelah semua gambar digabung ke sprite atlas, kepingnya tampil sebagai gambar lain.
- **Solusi:** keempat keping disatukan dalam satu lembar sendiri, di luar atlas.
- **Pelajaran:** setelah optimasi, lihat lagi hasilnya. Semua uji otomatis lolos saat gambarnya salah.

### Batu melayang di dalam lengkung
- **Yang terjadi:** ada potongan batu mengambang di lubang lengkung latar.
- **Penyebab:** script hanya memeriksa titik tengah batu, padahal ujungnya bisa masuk ke lubang.
- **Solusi:** batu dipotong tepat di tepi lengkung.

### Suara terasa buatan
- **Yang terjadi:** suara yang dibuat dari kode terasa terlalu AI, lalu versi rekaman pertamanya masih
  kurang bertenaga.
- **Solusi:** memakai rekaman asli berlisensi CC0, lalu melapisi pukulannya. Sumbernya dicatat di
  `Assets/Audio/ASAL_SUARA.md`.

### HUD bergetar saat kamera bergerak
- **Penyebab:** Pixel Perfect Camera menggambar dari posisi yang dibulatkan ke piksel, sedangkan
  Canvas mengikuti posisi aslinya.
- **Solusi:** `HudPixelScale` menggeser balik selisihnya setiap frame.

### The Snuffer terbangun lagi setelah Kindler kalah
- **Yang terjadi:** boss langsung bertarung lagi padahal Kindler sudah kembali jauh ke checkpoint.
- **Penyebab:** saat Teleport, posisi yang dibaca script lain belum ikut berpindah di frame itu.
- **Solusi:** Teleport memindahkan posisinya seketika.

## Script baru

| File | Dipasang di | Tugasnya |
|---|---|---|
| `Parallax` | Tiga lapisan di `Arena` | Menggeser latar dengan kecepatan berbeda |
| `WorldFire` | `Fire` dan `LastEmber` | Memainkan frame api selama cahayanya menyala |
| `InteractPrompt` | `Prompt` di tiap Rest Brazier | Ikon tombol dan tulisannya |
| `HudEnding` | `Ending` di HUD | Kalimat penutup setelah tungku menyala |

Pembuat gambarnya ada di `Tools/Arena`: `buat_arena.py` untuk model Blender, `buat_ui.py` untuk api dan UI.

## Coba sendiri

1. Ubah `Speed` di `Latar Tengah 0.5x` menjadi 0,9, lalu lari. Apa yang hilang dari rasa jaraknya?
2. Ganti material salah satu `Tepi` lantai menjadi Lit, lalu masuk Fading. Masih terlihat?
3. Ubah `Warm Up Time` di SootKnot menjadi 0, lalu pecahkan. Mana yang lebih terasa, dan kenapa?

Kembalikan angkanya setelah mencoba. Jawabannya bisa jadi bahan "Keputusan desain saya".
