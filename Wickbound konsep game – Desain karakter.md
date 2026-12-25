# Desain karakter

Panduan visual untuk semua tokoh Wickbound. Bagian ini bisa langsung ditempel ke chat desain atau diberikan ke artist. Kalau ada yang bertentangan dengan tab Art, UI, dan suara, panduan di tab ini yang dipakai untuk tokoh.

## Arah final: pengembara berkepala lilin

Arah ini berangkat dari lembar konsep pixel art yang saya suka: kepala lilin, kain gelap, badan kecil, dan suasana keemasan di dunia yang gelap. Lalu saya memberinya twist supaya tidak terbaca sebagai Knight dari Hollow Knight dan supaya sesuai dengan mekanik Wick. Ciri Knight yang paling kuat ada di wajahnya, yaitu topeng putih dengan dua mata hitam lonjong, jadi bagian itulah yang paling banyak diubah. Kalau ada yang bertentangan, bagian ini menggantikan Anatomi, Arah visual, dan ukuran di Spesifikasi teknis di bawah.

### Identitas visual

| Bagian | Desain |
| --- | --- |
| Kepala | Puntung lilin berwarna krem hangat (Wick Core #FFF3C4) yang makin ke bawah makin amber. Bukan putih dingin, karena putih dingin (Ash White) berarti bahaya. Puncaknya miring dan meleleh, dengan sumbu di kawah |
| **Kepala sebagai Wick** | Tinggi kepala mengikuti Wick. Saat Blazing kepalanya tinggi, saat Fading tinggal puntung pendek. Pemain membaca nyawanya dari kepala Kindler |
| Mata | Dua celah pendek MENDATAR yang MENYALA dari dalam, seperti cahaya yang bocor dari retakan lilin. Bukan lubang hitam lonjong vertikal. Saat Fading cahayanya meredup ke Ember |
| Api | Kecil, keemasan, condong berlawanan arah gerak. Membesar saat Blazing, goyah saat Fading |
| Tetesan | Lelehan lilin dari kepala jatuh dan mengeras di atas kain, menjadi aksen keemasan di bahu dan dada |
| Kain | Mantel pendek dan syal dari kain jelaga hitam. Ujungnya hangus dan berpendar Deep Ember tipis. Ujung bawah mantel berhenti di atas lutut, dan ekor syal naik ke belakang, tidak pernah menyapu tanah, supaya bara dari Dash tetap terlihat |
| Kaki | Dari lilin krem, bukan gelap. Pendek, dengan sedikit lelehan di pergelangan |
| Senjata | Taper: bilah dari lilin keras berwarna amber yang dipegang tangan lilin. Busur api keemasan hanya muncul saat Strike dan Ignition Burst |
| Dunia | Gelap dan dingin. Kindler satu-satunya warna hangat yang bergerak |

### Kenapa tidak lagi terbaca sebagai Knight

| Knight | Kindler |
| --- | --- |
| Topeng putih dingin yang halus | Kepala lilin krem hangat yang meleleh dan berubah tinggi |
| Dua mata hitam lonjong vertikal | Dua celah mendatar yang menyala dari dalam |
| Tanduk sebagai pengait siluet | Sumbu dan api sebagai pengait siluet |
| Jubah abu polos sampai bawah | Mantel pendek hangus dengan tetesan lilin keemasan |
| Kaki gelap | Kaki dari lilin krem |
| Senjata paku | Bilah lilin yang dibuat dari tubuhnya sendiri |

### Status: disetujui 21 Desember 2026

Arah ini sudah menghasilkan desain yang saya setujui: kepala lilin amber dengan puncak meleleh, dua celah mata mendatar yang menyala, syal dan mantel jelaga dengan ujung hangus, tetesan lilin di dada, kaki lilin, dan bilah amber. Gambar konsep ini dibuat dengan bantuan generator gambar AI, jadi dipakai sebagai **referensi desain**, bukan sebagai sprite game.

Yang masih perlu dirapikan saat membuat sprite:

- Di lembar Wick states tinggi kepala belum benar-benar berubah. Bedanya baru terlihat dari api dan mata. Saat Fading, kepala harus jelas lebih pendek.
- Ujung mantel di beberapa gambar turun hampir ke kaki. Ujungnya harus berhenti di atas lutut.
- Garis luar hitam di gambar transparan boleh dipakai, karena di latar gelap game ia hampir tidak terlihat. Kalau Kindler tenggelam di latar, ganti garis luar di sisi terang dengan Deep Ember.

## Kindler final: detail produksi

Bagian ini adalah acuan saat membuat sprite Kindler. Semua ukuran dalam pixel game, di 32 Pixels Per Unit.

### Susunan dari beberapa bagian

Kindler tidak digambar sebagai satu gambar utuh per frame. Ia disusun dari beberapa bagian yang masing-masing punya SpriteRenderer sendiri:

| Bagian | Isi | Digerakkan oleh |
| --- | --- | --- |
| Body | Mantel, syal, tangan, dan kaki lilin | Animator, frame per frame |
| Head | Kepala lilin | Kode: dipilih dari 4 varian menurut Wick, lalu ikut naik-turun mengikuti titik HeadAnchor di Body |
| Eyes | Dua celah mata yang menyala | Kode dan Animator: ekspresi dan kedipan. Material Unlit, jadi tetap menyala di gelap |
| ScarfTail | Ekor syal | Kode pegas, condong berlawanan arah gerak |
| Weapon | Senjata yang sedang dipakai | Menempel di titik HandAnchor dan berputar mengikuti frame Strike |
| Flame | Api di sumbu | Partikel di titik WickTip |

**Kenapa disusun begini:** kalau kepala, mata, dan senjata digambar menyatu dengan badan, setiap frame harus dibuat ulang untuk 4 keadaan Wick dan 4 senjata, sehingga 40 frame bisa menjadi ratusan. Dengan bagian terpisah, badan cukup digambar sekali, dan kepala serta senjata tinggal ditukar oleh kode. Ini juga keputusan teknis yang layak ditulis di PDF.

### Ukuran dan proporsi

- Kanvas tiap frame 64 × 64 px. Pivot di tengah bawah, tepat di bawah kaki.
- Saat Blazing: tinggi total 44 px. Kepala 18 px (lebar 16 px), syal dan leher 4 px, mantel 16 px, kaki 6 px. Sumbu 4 px di atas kepala, dan api dari partikel.
- Kepala sekitar 40% dari tinggi tubuh. Proporsi besar ini membuat kepala, dan berarti Wick, selalu terbaca.
- Ujung bawah mantel selalu berhenti 2 px di atas lutut.

### Kepala menurut Wick

| Keadaan | Tinggi kepala | Puncak | Mata | Api |
| --- | --- | --- | --- | --- |
| Blazing (≥ 70) | 18 px | Meleleh penuh, tetesan panjang | Wick Core terang, 3 × 1 px | Besar dan tinggi |
| Steady | 16 px | Tetesan sedang | Wick Core | Sedang |
| Fading (< 25) | 12 px | Puntung, tetesan pendek, sumbu mulai miring | Ember redup, 2 × 1 px | Kecil dan goyah |
| Wick 0 | 10 px | Puntung datar, sumbu bengkok ke bawah | Gelap, hanya garis Deep Ember | Tidak ada, hanya bara di ujung sumbu |

Ketika kepala memendek, titik HeadAnchor tetap di tempat, jadi kepala memendek ke bawah dari atas, seperti lilin yang terbakar. Pergantian varian dibarengi kepulan asap kecil supaya tidak terlihat melompat.

### Ekspresi mata

Wajah Kindler hanya dua celah mata, jadi semua ekspresi datang dari bentuk dan terang celah itu.

| Ekspresi | Bentuk celah | Kapan |
| --- | --- | --- |
| Netral | Dua garis datar 3 × 1 px, jarak 3 px | Diam, lari |
| Fokus | Ujung dalam turun 1 px, seperti mengernyit | Ancang-ancang Strike, melawan boss |
| Terluka | Menyempit jadi titik 1 × 1 px selama 0,2 detik | Terkena serangan |
| Lelah | Celah 2 px dan redup | Fading |
| Istirahat | Garis gelap tanpa cahaya, seperti mata tertutup | Di Rest Brazier |
| Burst | Penuh dan paling terang, 4 × 1 px selama hit stop | Ignition Burst |
| Kedip | Hilang 1 frame | Acak setiap 3–5 detik saat diam |

### Palet pixel

Maksimal 14 warna untuk Kindler.

| Kelompok | Warna |
| --- | --- |
| Lilin kepala | #FFF3C4 (terang), #FBD58A, #F59A23 (bayangan), #B5451B (bayangan terdalam) |
| Mata dan inti | #FFF3C4, dan #F59A23 saat redup |
| Mantel dan syal | #3A2E3F (dasar), #251D29 (bayangan), #4F4255 (sisi terkena cahaya) |
| Ujung hangus | #B5451B, dengan titik #F59A23 yang berkedip pelan |
| Kaki dan tangan lilin | Sama dengan lilin kepala, satu tingkat lebih gelap |
| Garis luar | #120E14, hanya di sisi yang jauh dari cahaya |

### Detail tetap

- Dua tetesan lilin yang sudah mengeras di syal bagian dada, masing-masing 2 × 4 px.
- Tangan depan dari lilin memegang senjata. Tangan belakang tersembunyi di dalam mantel.
- Ujung mantel punya 3 robekan kecil dengan tepi hangus.
- Ekor syal keluar dari bahu belakang, panjang 10–14 px, ujungnya terbelah dua.

### Animasi Body

| Gerakan | Frame | Waktu per frame | Catatan |
| --- | --- | --- | --- |
| Diam | 4 | 150 ms | Badan naik-turun 1 px seperti bernapas. Kepala ikut lewat HeadAnchor |
| Lari | 6 | 90 ms | Condong ke depan, mantel berkibar di belakang kaki |
| Lompat naik | 1 | — | Kaki terlipat, mantel tertarik ke bawah |
| Puncak lompatan | 1 | — | Badan membulat, mantel mengembang |
| Jatuh | 2 | 100 ms | Mantel terangkat ke atas |
| Mendarat | 2 | 60 ms | Memipih 2 px, lalu kembali |
| Dash | 2 | 60 ms | Badan condong tajam, mantel lurus ke belakang. Bayangan jejak dibuat oleh kode |
| Strike 1, 2, 3 | 4 + 4 + 5 | 50–60 ms | Tiap Strike: ancang-ancang, tebasan (dengan smear), tahan, kembali. Strike 3 lebih berat dengan satu frame tahan tambahan |
| Terluka | 2 | 80 ms | Terdorong ke belakang, kepala miring |
| Istirahat | 3 | 200 ms | Duduk merapat, mantel turun menutupi kaki |
| Terbentuk dari lilin | 6 | 80 ms | Genangan naik menjadi tubuh, lalu kepala muncul dan menyala |
| Padam | 5 | 100 ms | Api mati, kepala meleleh turun, tubuh runtuh menjadi genangan |
| **Total** | **47** |  |  |

Urutan pengerjaan: Diam, Lari, Strike 1, Dash, Lompat, Terluka, lalu sisanya. Dengan Diam dan Lari saja, Kindler sudah bisa masuk game.

### Senjata

Semua senjata digambar sebagai satu sprite lurus menghadap kanan, lalu diputar oleh frame Strike. Satu set frame Strike dipakai untuk semua senjata.

| Senjata | Ukuran | Bentuk dan warna |
| --- | --- | --- |
| Taper (dasar) | 14 px | Bilah lilin amber yang sedikit melengkung, ujung bermanik tetesan. #F59A23 dengan tepi #FFF3C4 |
| Long Match | 22 px | Batang lurus tipis #4F4255 dengan kepala bulat 3 px #B5451B |
| Twin Sparks | 2 × 6 px | Dua belati pendek dengan inti #FFF3C4. Tangan belakang ikut keluar dari mantel |
| Wax Ladle | 12 px + mangkuk 7 px | Gagang logam #3A2E3F, mangkuk bulat berisi lilin cair #F59A23 |

Saat Kindler cukup dekat dengan bara untuk memicu Burst, tepi senjata berkedip #FFF3C4.

**Burst di dalam game (25 Desember 2026):** lingkaran putus-putus di sekitar bara menunjukkan jarak nyalanya, musuh yang bisa diledakkan mendapat garis tepi dan ikon Strike, dan ledakannya menulis BURST, BURST x2, lalu BURST x3. Ledakan ketiga dan seterusnya putih panas. Aturan lengkapnya ada di `Catatan belajar combat.md`.

**Rasa tiap senjata:** Taper meninggalkan percikan, Twin Sparks dua goresan bersilang, Long Match garis yang menembus, dan Wax Ladle hantaman lebar dengan cipratan lilin.

### Pengaturan impor di Unity

- Texture Type: Sprite. Sprite Mode: Multiple. Pixels Per Unit: 32.
- Filter Mode: Point. Compression: None.
- Potong dengan Grid By Cell Size 64 × 64. Pivot Bottom Center.
- Kamera: Pixel Perfect Camera dengan referensi 640 × 360.

### Checklist setiap sprite baru

- [ ] Terbaca di ukuran asli, tanpa diperbesar
- [ ] Mantel di atas lutut dan tidak menutupi tanah di depan kaki
- [ ] Hanya memakai warna dari Palet pixel
- [ ] Titik HeadAnchor, HandAnchor, dan WickTip sudah ditandai di tiap frame
- [ ] Kepala dan senjata tidak ikut digambar di sprite Body

### Spesifikasi pixel art

- **Resolusi:** referensi 640 × 360 dengan Pixel Perfect Camera, 32 Pixels Per Unit. Kamera memperlihatkan sekitar 20 × 11 unit, dan hasilnya diperbesar 4× tepat ke 2560 × 1440.
- **Ukuran Kindler:** sekitar 45 px tinggi termasuk sumbu. Ukuran kecil ini sengaja dipilih supaya 36 frame animasi realistis dikerjakan sendiri.
- **Palet terbatas:** 7 warna dari tabel Palet ditambah paling banyak 2 warna antara per warna dasar.
- **Garis luar:** tidak hitam. Pakai garis selektif Deep Stone di sisi yang jauh dari cahaya, dan Deep Ember di sisi yang terkena cahaya inti.
- **Api dan kain** tetap partikel dan kode pegas, bukan frame pixel, supaya animasi tidak bertambah.
- **Bentuk lain di Spesifikasi teknis tetap berlaku:** pivot tengah bawah dan titik WickTip di ujung sumbu.

## Arah visual

**Satu kalimat:** Kindler adalah satu-satunya benda di dunia yang menyala dari dalam, dan semua yang lain hanya terlihat karena cahayanya.

- **Siluet dulu, detail belakangan.** Setiap tokoh harus dikenali sebagai hitam solid di ukuran tampilan sebenarnya, sekitar 40–50 px tinggi di layar.
- **Cahaya adalah warna.** Bentuk dibuat datar. Kedalaman datang dari Light 2D dan dari cahaya inti Kindler, bukan dari shading yang digambar.
- **Hangat lawan dingin.** Kindler bulat, tegak, dan hangat. Musuh runcing, terputus-putus, mendatar, dan dingin.
- **Aturan warna tidak boleh dilanggar.** Jingga berarti milik pemain atau bisa dinyalakan. Putih pucat (Ash White) berarti bahaya. Keduanya tidak pernah dipakai untuk hiasan.
- **Tanpa garis luar hitam.** Tepi tokoh terbaca dari kontras dengan latar dan dari rim light Deep Ember.
- **Tiga nilai per bentuk:** gelap, dasar, dan tepi yang terkena cahaya. Tidak lebih.

## The Last Kindler

*Catatan: bagian The Last Kindler di bawah ini berasal dari putaran desain sebelum desain final. Untuk produksi sprite, pakai bagian Arah final dan Kindler final: detail produksi di atas.*

### Siapa dia

Lilin kecil terakhir yang masih menyala setelah The Wickwell padam. Ia keras kepala dan rela membakar dirinya sendiri untuk maju. Wajahnya hampir kosong, jadi emosinya dibaca dari postur, kain, dan api. Kesan yang dicari: rapuh, hangat, dan tidak mau menyerah.

### Anatomi dan proporsi

| Bagian | Ukuran | Bentuk |
| --- | --- | --- |
| Tinggi total | 1,4 unit | Dari dasar genangan sampai ujung sumbu |
| Badan | Tinggi 0,85, lebar 0,7 | Puntung lilin TEGAK, sedikit lebih tinggi daripada lebar (sekitar 1 : 1,2). Gemuk, tapi tetap bentuk vertikal |
| Puncak | — | Miring: sisi belakang tinggi, sisi depan meleleh rendah. Kawah dangkal di tengah. Tidak pernah dua tonjolan simetris, karena akan terbaca sebagai telinga |
| Sumbu | 0,45 | Melengkung lembut ke belakang, ujungnya hitam terbakar. Bentuk lengkung ini dipakai lagi pada sumbu The Snuffer |
| Tetesan | 2 buah | Satu panjang di depan sampai pinggang, satu pendek di belakang. Ujungnya manik bulat dan menonjol keluar dari kontur |
| Genangan dasar | Lebar badan + 10% | Rok lilin yang menutupi setengah kaki |
| Kaki | 0,12 | Dua tunggul pendek, terlihat jelas hanya saat lari dan melompat |
| Lengan | Satu, di depan | Lelehan lilin yang mengeras dan memegang senjata. Tidak ada lengan di belakang |
| Wajah | 2 lubang | Dua lubang mata kecil tanpa mulut. Cahaya inti terlihat lewat lubang ini |
| Kain | 0,6 saat diam | Kain robek terikat di bahu belakang. Menjuntai ke atas dan ke belakang dengan ujung terbelah dua dan meruncing. Tidak pernah turun di bawah pinggang |

**Kenapa kain harus tinggi:** bara dari Dash jatuh di dekat tanah dan merupakan mekanik inti. Kain yang rendah akan menutupi bara tepat saat pemain perlu melihatnya. Kain yang lurus mendatar juga terbaca sebagai ekor binatang.

### Material dan warna

| Bagian | Warna | Catatan |
| --- | --- | --- |
| Inti tubuh | Wick Core #FFF3C4 | Bersinar dari dalam, terpusat di dada dan bagian atas badan |
| Lilin luar | Ember #F59A23 ke Deep Ember #B5451B | Makin ke tepi makin gelap, supaya badan tetap bervolume |
| Mata | Sama dengan inti | Bergeser ke Ember saat Fading |
| Sumbu | Soot #14161B | Ujung bara di pangkal api |
| Kain | Deep Ember #B5451B, sisi dalam lebih gelap | Kusam dan robek, bukan kain baru |
| Senjata | Mengikuti senjata | Lihat bagian Variasi senjata |

Lilin tembus cahaya adalah ciri utama Kindler. Tubuhnya sendiri menjadi indikator Wick, jadi pemain bisa membaca keadaannya tanpa melihat UI.

### Variasi keadaan Wick

| Keadaan | Inti | Mata | Tinggi badan | Postur | Kain dan api |
| --- | --- | --- | --- | --- | --- |
| **Blazing** (≥ 70) | Terang, besar, sampai ke tepi atas | Wick Core | 100% | Tegak, dada maju | Kain berkibar penuh, api tinggi |
| **Steady** | Sedang, di dada | Wick Core redup | 96% | Netral | Kain bergerak tenang |
| **Fading** (< 25) | Kecil dan redup, hampir gelap | Ember | 90% | Membungkuk ke depan | Kain lemas menggantung, api kecil dan goyah |
| **Wick 0** | Hanya titik di dada | Ember sangat redup | 88% | Paling bungkuk | Api tinggal bara di ujung sumbu |

Pemendekan badan dibuat dengan skala Y dari kode atau dengan bone, bukan frame baru.

### Variasi keadaan lain

- **Terluka:** retakan putih sesaat di lilin dan serpih lilin yang terlempar. Badan berkedip satu frame, lalu kembali.
- **Kehilangan Wax Seal terakhir (padam):** api mati, badan runtuh menjadi genangan dalam 0,5 detik, sumbu tumbang, asap tipis naik.
- **Terbentuk dari lilin:** kebalikan dari padam. Genangan naik menjadi badan, sumbu berdiri, lalu api menyala. Dipakai saat respawn di Rest Brazier.
- **Beristirahat:** duduk merapat di depan Rest Brazier, kain turun menutupi bahu, inti menyala perlahan sampai penuh.
- **Akhir game:** melangkah masuk ke tungku. Siluetnya hilang di dalam cahaya, menyisakan kain yang terbakar habis paling akhir.

### Pose kunci dan animasi

| Gerakan | Frame | Pose kunci |
| --- | --- | --- |
| Diam | 4 | Badan naik-turun pelan seperti bernapas. Kain dan api bergerak sendiri |
| Lari | 6 | Condong 10° ke depan, kaki terlihat, tetesan depan memanjang |
| Lompat dan jatuh | 4 | Naik: badan memanjang. Puncak: membulat. Mendarat: memipih 15% |
| Dash | 2 | Badan memipih horizontal, kain lurus ke belakang sebagai garis gerak |
| Strike 1–3 | 12 | Tebasan mendatar, tebasan naik, lalu tebasan berat ke bawah. Lengan lilin memanjang saat menebas |
| Terluka | 2 | Terdorong ke belakang, retak sesaat |
| Terbentuk dari lilin | 6 | Genangan → badan → sumbu → api |
| **Total** | **36** |  |

**Aturan animasi:**

- Squash dan stretch badan maksimal 15%, supaya tetap terasa seperti lilin dan bukan karet.
- Api dan kain tidak digambar per frame. Keduanya digerakkan oleh partikel dan kode pegas, sehingga selalu condong berlawanan arah gerak.
- Lengan dan senjata boleh keluar jauh dari kontur badan, karena justru itu yang membuat Strike terbaca.

### Variasi senjata

Setiap senjata harus punya bentuk siluet yang berbeda dan langsung dikenali, karena tiap senjata mengubah cara memakai bara.

| Senjata | Bentuk | Warna | Siluet pengait |
| --- | --- | --- | --- |
| **Taper** (dasar) | Bilah dari lilin yang mengeras, tumbuh dari lengan, 0,6 unit, ujung bermanik tetesan | Ember, tepi Deep Ember | Lengkung pendek |
| **Long Match** | Batang korek panjang 1 unit dengan kepala bulat | Batang Deep Stone, kepala Deep Ember | Garis lurus yang panjang |
| **Twin Sparks** | Dua belati percikan kecil di kedua sisi | Wick Core | Dua titik terang |
| **Wax Ladle** | Sendok tuang besar berisi lilin cair | Logam Deep Stone, isi Ember | Lingkaran besar di ujung gagang |

**Petunjuk Burst (opsional):** tepi senjata berpendar Wick Core saat Kindler berada cukup dekat dengan bara untuk memicu Ignition Burst.

### Yang tidak boleh

- Bentuk lonceng, tudung, atau kerucut, karena itu milik The Snuffer.
- Badan yang lebih lebar daripada tinggi, karena terbaca sebagai binatang.
- Dua tonjolan simetris di puncak, karena terbaca sebagai telinga.
- Kain di bawah pinggang atau lurus mendatar saat diam.
- Ash White di mana pun pada Kindler.
- Garis luar hitam.

### Desain yang sudah dicoba dan ditolak

| Versi | Kenapa ditolak |
| --- | --- |
| Puntung kotak, Condong, Lonceng leleh | Tanpa sumbu tidak terbaca sebagai lilin. Lonceng juga bertabrakan dengan bentuk The Snuffer |
| Syal Panjang, Selendang Rendah, Bilah Lilin | Di thumbnail terbaca sebagai hewan kecil: badan mendatar, “telinga”, dan kain seperti ekor. Selendang rendah menutupi bara |

Yang dipertahankan dari putaran itu: lilin tembus cahaya, puncak miring, tetesan di luar kontur, genangan dasar, dan bilah lilin.

### Spesifikasi teknis di Unity

- **Ukuran:** kamera memperlihatkan sekitar 12 unit tinggi di layar 1440p, atau sekitar 120 px per unit. Gambar di **128 Pixels Per Unit**, sehingga Kindler setinggi sekitar 180 px. Kerjakan file sumber di 2× lalu ekspor.
- **Pivot:** tengah bawah, di dasar genangan.
- **Pemisahan bagian** untuk 2D Animation dengan bone: badan, lengan dan senjata, dua kaki, sumbu (2 bone), dan kain (rantai 3 bone). Simpan sebagai file PSD berlapis, lalu impor dengan 2D PSD Importer yang sudah ada di project.
- **Inti cahaya:** sprite terpisah dengan material Unlit dan sebuah Light 2D sebagai child. Intensitasnya dikendalikan Wick dari kode.
- **Badan:** material Sprite-Lit-Default, supaya tepinya bereaksi pada cahaya.
- **Titik api:** objek kosong bernama WickTip di ujung sumbu, tempat partikel api ditempelkan.

## Musuh dan boss

Semua musuh terbuat dari abu dan arang. Bentuknya runcing dan terputus-putus, warnanya dingin, dan tanda serangannya selalu Ash White.

### Ashling

- **Bentuk:** makhluk rendah berkaki empat dari arang, tinggi sekitar 1 unit. Tulang punggungnya patah-patah, dan matanya satu garis putih.
- **Pengait siluet:** punggung bergerigi yang tidak tersambung.
- **Warna:** Soot dan Deep Stone, retakan Cold Stone.
- **Tanda serangan:** memucat perlahan, lalu putih terang 0,15 detik sebelum menerjang.

### Pale Moth

- **Bentuk:** ngengat dengan sayap abu tipis yang rontok saat terbang. Pola sayapnya menyerupai lubang bekas terbakar.
- **Pengait siluet:** sayap lebar dengan lubang-lubang yang terlihat menembus ke latar.
- **Warna:** abu hangat yang pudar, tidak pernah jingga.
- **Tanda serangan:** sama dengan Ashling: pucat lalu putih.

### Soot Effigy

- **Bentuk:** patung jelaga dengan proporsi manusia nyata, membeku dalam pose sehari-hari.
- **Peran:** latar dan cerita. Retakannya menghangat menjadi Deep Ember saat area di sekitarnya menyala.

### The Snuffer

- **Bentuk:** tinggi 4 unit dan kurus, dengan lilin keras yang menetes dari bahu dan tudung pemadam raksasa sebagai senjata.
- **Pengait siluet:** bentuk lonceng tudungnya. Hanya tokoh ini yang boleh memakai bentuk lonceng.
- **Petunjuk cerita:** sumbunya hitam dan patah, dengan lengkung yang SAMA persis dengan sumbu Kindler. Ia dulu juga seorang Kindler.
- **Warna:** lilin tua yang kusam (Deep Stone dan Cold Stone), tanpa cahaya dari dalam.
- **Tanda serangan:** tudung memucat sebelum Hantam dan Sapu.

## Checklist sebelum desain dianggap selesai

- [ ] Tanpa sumbu dan tanpa cahaya, siluetnya terbaca sebagai lilin, bukan hewan
- [ ] Di ukuran 40–50 px, tokohnya tetap dikenali
- [ ] Di cahaya Fading (radius 2 unit), tokoh dan tanda serangan musuh tetap terlihat
- [ ] Saat Dash, arah gerak terbaca dari kain
- [ ] Kain dan tubuh tidak menutupi bara di tanah
- [ ] 2–3 orang yang belum tahu konsepnya menjawab “lilin” saat ditanya “ini apa?”

## Arah mockup

Mockup karakter dibuat sebagai dua papan presentasi. Keduanya dipakai langsung sebagai halaman PDF portofolio, jadi harus enak dibaca tanpa penjelasan lisan.

### Prinsip

- **Gelap seperti di game.** Area tempat Kindler tampil memakai latar Soot #14161B, karena ciri utamanya, lilin yang menyala dari dalam, hanya terlihat di kegelapan.
- **Terang hanya untuk uji siluet.** Uji siluet memakai panel kertas netral #ECE7DF dengan siluet hitam. Warna ini khusus presentasi, tidak dipakai di game.
- **Hanya Kindler yang bercahaya.** Judul, label, garis, dan panel tidak boleh berpendar. Kalau ada yang bersinar selain Kindler, mata pembaca akan terpecah.
- **Satu skala, satu arah.** Semua gambar Kindler di satu papan memakai skala yang sama, menghadap kanan, dengan sumber cahaya yang sama.
- **Ash White tidak dipakai untuk desain grafis.** Garis keterangan memakai Cold Stone #6B7A8C, karena putih pucat di dunia ini berarti bahaya.

### Format

- Landscape 16:9, 1920 × 1080 px, dengan margin 64 px dan grid 12 kolom berjarak 24 px.
- Ekspor SVG untuk disimpan dan PNG untuk PDF. Setiap PNG maksimal 1 MB, karena batas PDF 5 MB.
- **Tipografi:** satu keluarga sans-serif (misalnya Inter).
  - Judul 44 px tebal.
  - Judul bagian 13 px huruf kapital dengan jarak huruf lebar.
  - Label 14 px.
  - Catatan 12 px.
- **Warna teks:** Wick Core #FFF3C4 untuk judul di atas gelap, #C9CED6 untuk teks biasa, dan Cold Stone untuk teks sekunder.

### Papan 1: Character sheet

Tujuannya memperkenalkan siapa Kindler dalam lima detik.

| Area | Letak | Isi |
| --- | --- | --- |
| Kepala | Strip atas, tinggi 96 px | Judul “WICKBOUND · The Last Kindler”, satu kalimat pegangan, dan 7 kotak palet berlabel hex di kanan |
| Hero | Kiri, 5 kolom, hampir setinggi papan | Kindler Blazing dengan Taper, besar, berdiri di pijakan bertepi Cold Stone. Cahayanya melingkar di sekitarnya. Satu bara Ember di tanah dekat kakinya, untuk membuktikan kain tidak menutupinya |
| Anatomi | Di atas hero | Garis keterangan tipis ke: puncak miring, sumbu, inti, mata, tetesan, lengan lilin, kain, dan genangan. Penggaris vertikal 1,4 unit di sisi kiri |
| Keadaan Wick | Kanan atas, 7 kolom | Empat panel sejajar: Blazing, Steady, Fading, dan Wick 0. Radius cahaya sebanding dengan angka sebenarnya (7, 4,5, 2, dan hampir nol). Di bawah tiap panel ada nama keadaan, nilai Wick, dan satu baris perubahan |
| Catatan desain | Kanan bawah | Tiga keputusan utama, satu kalimat masing-masing: tubuh sebagai indikator Wick, kain tinggi supaya bara terlihat, dan puncak miring yang menunjuk ke depan |

### Papan 2: Production sheet

Tujuannya menunjukkan bahwa desain ini sudah diuji dan siap diproduksi di Unity.

| Area | Letak | Isi |
| --- | --- | --- |
| Pose kunci | Strip atas, latar gelap | Tujuh pose kunci berjajar dengan label: Diam, Lari, Lompat, Dash, Strike, Terluka, dan Terbentuk. Masing-masing satu gambar, bukan seluruh frame |
| Senjata | Tengah kiri, latar gelap | Empat senjata di tangan Kindler: Taper, Long Match, Twin Sparks, dan Wax Ladle. Di bawahnya siluet hitam senjatanya saja, dengan nama dan satu baris gaya bermain |
| Uji siluet | Tengah kanan, panel kertas | Empat uji dengan tanda lulus atau gagal: tanpa sumbu, thumbnail di ukuran asli 48 px, cahaya Fading, dan Dash dengan jejak |
| Skala | Strip bawah | Siluet berjajar di satu garis tanah: Kindler 1,4 unit, Ashling 1 unit, dan The Snuffer 4 unit. Garis ukur tiap 1 unit |
| Teknis | Pojok kanan bawah | 128 PPU, pivot tengah bawah, daftar bone, dan letak WickTip |

### Yang tidak boleh di mockup

- Tekstur kertas, efek grunge, atau ornamen dekoratif di luar dunia game.
- Bayangan jatuh (drop shadow) pada panel.
- Lebih dari satu jenis huruf.
- Gambar Kindler dengan skala berbeda di dalam satu baris pembanding.
