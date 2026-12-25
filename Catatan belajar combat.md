# Catatan belajar: Burst, boss, traversal, dan rasa pukulan

Catatan untuk 25 Desember 2026, dari masukan setelah saya dan teman saya mencoba game-nya. Kodenya
dikerjakan Claude atas arahan saya. Catatan ini untuk memahami cara kerjanya, supaya saya bisa
menjelaskan dan mengubahnya sendiri.

## Aturan Burst sekarang

1. **Bara** ditinggalkan oleh Dash (2 detik) atau dilempar dengan Ember Throw (5 detik).
2. **Strike ke musuh di dalam lingkaran bara** meledakkannya: Ignition Burst, 4 kerusakan.
3. **Strike ke baranya sendiri** membuat bara melesat lurus sampai 9 unit, lalu meledak di sasaran
   pertama: Ember Shot. Kalau tidak kena apa-apa, ia menjadi bara biasa lagi.
4. **Burst beruntun.** Burst berikutnya dalam 5 detik lebih kuat: 4, lalu 5, lalu paling banyak 6. Mulai
   dari yang ketiga ledakannya putih panas dan lebih lebar (3,5 unit).

Tandanya di layar: lingkaran putus-putus menunjukkan jarak nyala, garis tepi dan ikon Strike muncul di
musuh yang bisa diledakkan, dan tulisan BURST, BURST x2, BURST x3 muncul di tempat ledakannya. Pukulan
yang memantul menampilkan NEEDS A BURST.

## The Snuffer fase 2

- Barnya penuh lagi dan terbagi lima ruas. Yang terlihat di bar adalah nyawanya yang sebenarnya.
- Hanya Burst yang melukainya. Satu Burst di badannya atau satu pelita yang menyala mengurangi satu ruas.
- Di ruas terakhir ia berlutut. Satu Burst atau Heavy Strike mengalahkannya.
- Kalau terlewat, ia pulih satu ruas saja, jadi satu Burst lagi membuatnya berlutut lagi.

## Yang dipelajari

- **Bar harus jujur.** Bar lama menghitung pelita, bukan nyawa. Burst ke badan boss terlihat kena, tetapi
  barnya diam, jadi pemain menyimpulkan boss tidak bisa dikalahkan. Aturannya bekerja, tetapi tidak terbaca.
- **Satu aturan, satu tempat.** `Ignition.CanBurst()` dipakai oleh ikon, lingkaran, dan bidikan Ember
  Shot. Kalau aturannya berubah, tandanya ikut berubah.
- **Momentum.** Sisa laju disimpan di `momentum`, lalu dikurangi sedikit demi sedikit dengan
  `Mathf.MoveTowards`. Di lantai pengurangannya 12 per detik kalau arahnya ditekan, 45 kalau dilepas.
- **Input buffer.** Tombol yang ditekan sedikit terlalu cepat diingat sebentar. Lompat yang ditekan
  selama Dash sekarang menunggu Dash selesai, tidak hilang.
- **Bobot tanpa mengubah kerusakan.** Waktu berhenti, dorongan kamera, kecepatan ayunan, bentuk
  benturan, dan tinggi suara dibedakan per senjata di `WeaponData`. Kerusakannya tetap sama.

| Senjata | Ayunan | Waktu berhenti | Benturan |
|---|---|---|---|
| Taper | seimbang, 0,25 detik | 30, 30, 55 ms | percikan |
| Twin Sparks | cepat bergantian tangan, 0,17 detik | 15, 15, 35 ms | dua goresan bersilang |
| Long Match | tusukan lurus, 0,30 detik | 45, 45, 75 ms | garis yang menembus |
| Wax Ladle | ayunan lebar dan berat, 0,42 detik | 75, 75, 110 ms | hantaman lebar dan cipratan lilin |

## Masalah yang ditemui

### Ember Throw jatuh dan hilang
- **Yang terjadi:** bara yang dilempar menembus lantai, lalu lenyap.
- **Penyebab:** tinggi bara dibandingkan dengan titik tertinggi collider lantai. Di level baru lantainya satu
  collider besar yang bertingkat, jadi bara selalu dianggap masih di bawahnya.
- **Solusi:** melihat arah permukaan yang disentuh (`hit.normal`) dan titik sentuhnya (`hit.point`).

### Tutorial traversal hilang
- **Yang terjadi:** petunjuk Melt, Wickline, dan Fuse Ride tidak muncul.
- **Penyebab:** satu tombol yang tidak sengaja ditekan sudah dihitung sebagai "bisa", lalu tersimpan.
  Petunjuk yang sempat terbaca lalu ditinggalkan juga dianggap selesai.
- **Solusi:** gerakan itu baru dihitung setelah petunjuknya tampil dan gerakannya dilakukan. Simpanan lama
  diperbaiki sekali saat dibuka.

## Script baru

| File | Dipasang di | Tugasnya |
|---|---|---|
| `EmberShot` | Bara yang dipukul | Menerbangkan bara dan meledakkannya di sasaran |
| `BurstStreak` | Kindler, dipasang oleh `Ignition` | Menghitung Burst beruntun dan bonusnya |
| `BurstWords` | `BurstMarks` | Tulisan BURST dan NEEDS A BURST |

## Coba sendiri

1. Di `CombatTuning`, ubah `Streak Time` menjadi 2. Apakah rangkaiannya masih terasa bisa dikejar?
2. Di `TraversalTuning`, ubah `Ground Drag` menjadi 45. Apa yang hilang setelah berayun lalu mendarat?
3. Di aset `WaxLadle`, ubah semua `Hit Stop` menjadi 0. Masih terasa berat?

Kembalikan angkanya setelah mencoba.
