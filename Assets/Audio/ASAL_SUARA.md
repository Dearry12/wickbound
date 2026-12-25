# Asal suara

Semua **efek suara** dirakit dari rekaman berlisensi **CC0** (bebas dipakai dan dibagikan, termasuk untuk
keperluan komersial, tanpa wajib mencantumkan pembuat). Lisensinya dibaca di halaman tiap paket di
OpenGameArt pada 24 Desember 2026. Tidak ada suara sintetis yang ditambahkan pada efeknya. Musik punya sumber sendiri, lihat bagian Musik.

Rekaman dipotong, diubah kecepatannya, disaring, dan dilapis oleh `Tools/Suara/rakit_suara.py`,
yang ditulis dengan bantuan AI (Claude). Rekaman aslinya tidak disimpan di repo.

## Paket sumber

| Kode | Judul | Pembuat | Alamat | Lisensi |
|---|---|---|---|---|
| `fire` | Fireplace Sound loop | PagDev | https://opengameart.org/content/fireplace-sound-loop | CC0 |
| `swishes` | Swishes Sound Pack | artisticdude | https://opengameart.org/content/swishes-sound-pack | CC0 |
| `metal` | Metal Impact Sounds | BMacZero | https://opengameart.org/content/metal-impact-sounds | CC0 |
| `dungeon` | Loopable Dungeon Ambience | JaggedStone | https://opengameart.org/content/loopable-dungeon-ambience | CC0 |
| `rpg` | 50 RPG sound effects | Kenney (www.kenney.nl) | https://opengameart.org/content/50-rpg-sound-effects | CC0 |
| `wings` | Large Wings Flap | AntumDeluge, dari "fast simple chop 5" oleh dave.des | https://opengameart.org/content/large-wings-flap | CC0 |
| `breaking` | 75 CC0 breaking / falling / hit sfx | rubberduck | https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx | CC0 |
| `metalwood` | 100 CC0 metal and wood SFX | rubberduck | https://opengameart.org/content/100-cc0-metal-and-wood-sfx | CC0 |
| `sfx100` | 100 CC0 SFX | rubberduck | https://opengameart.org/content/100-cc0-sfx | CC0 |
| `pedang` | 20 Sword Sound Effects (Attacks and Clashes) | StarNinjas | https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes | CC0 |
| `golok` | Machete vs. Spatula | cyberdevil | https://opengameart.org/content/machete-vs-spatula | CC0 |
| `pukul` | 37 hits/punches | diunggah qubodup, dari Independent.nu ljudbank | https://opengameart.org/content/37-hitspunches | CC0 |
| `kayu` | 35 wooden cracks/hits/destructions | diunggah qubodup, dari Independent.nu ljudbank | https://opengameart.org/content/35-wooden-crackshitsdestructions | CC0 |
| `tameng` | 10 Impact/Shield Blocks | StarNinjas | https://opengameart.org/content/10-impactshield-blocks | CC0 |
| `senjata` | Fantasy Weapons and Apparel SFX Library | vehicle (Jan Schupke) | https://opengameart.org/content/fantasy-weapons-and-apparel-sfx-library | CC0 |
| `ledak` | Muffled Distant Explosion | NenadSimic | https://opengameart.org/content/muffled-distant-explosion | CC0 |

## Isi tiap file

| File | Rekaman yang dipakai (kode / judul file asli) |
|---|---|
| `ambience.ogg` | dungeon / dungeon_ambient_1_0.ogg, dipakai utuh |
| `lompat_1.wav` | rpg / cloth2, rpg / footstep06 |
| `lompat_2.wav` | rpg / cloth4, rpg / footstep07 |
| `lompat_3.wav` | rpg / cloth1, rpg / footstep09 |
| `mendarat_1.wav` | breaking / bfh1_rock_falling_09, rpg / cloth3, rpg / footstep00 |
| `mendarat_2.wav` | breaking / bfh1_rock_falling_02, rpg / cloth3, rpg / footstep01 |
| `mendarat_3.wav` | breaking / bfh1_rock_falling_07, rpg / cloth3, rpg / footstep08 |
| `tebas1_1.wav` | golok / golok_8, pedang / sword.4, swishes / swish-12 |
| `tebas2_1.wav` | golok / golok_9, pedang / sword.4, swishes / swish-12 |
| `tebas3_1.wav` | pedang / sword.4, pedang / sword.5, pukul / hit37, swishes / swish-12, swishes / swish-7 |
| `tebas1_2.wav` | golok / golok_8, pedang / sword.3, swishes / swish-13 |
| `tebas2_2.wav` | golok / golok_9, pedang / sword.3, swishes / swish-13 |
| `tebas3_2.wav` | pedang / sword.3, pedang / sword.5, pukul / hit37, swishes / swish-13, swishes / swish-7 |
| `tebas1_3.wav` | golok / golok_8, pedang / sword.2, swishes / swish-12 |
| `tebas2_3.wav` | golok / golok_9, pedang / sword.2, swishes / swish-12 |
| `tebas3_3.wav` | pedang / sword.2, pedang / sword.5, pukul / hit37, swishes / swish-12, swishes / swish-7 |
| `strike_kena_1.wav` | golok / golok_8, kayu / impactwood14, pedang / sword.6, pukul / hit19, pukul / hit37 |
| `strike_kena_2.wav` | golok / golok_9, kayu / impactwood11, pedang / sword.6, pukul / hit36, pukul / hit37 |
| `strike_kena_3.wav` | golok / golok_7, kayu / impactwood13, pedang / sword.6, pukul / hit23, pukul / hit37 |
| `strike_berat_1.wav` | golok / golok_8, kayu / impactwood09, metalwood / wood_breaking_01, pukul / hit25, pukul / hit35, senjata / sword-knife-clash-29 |
| `strike_berat_2.wav` | golok / golok_8, kayu / impactwood24, metalwood / wood_breaking_01, pukul / hit20, pukul / hit35, senjata / sword-knife-clash-20 |
| `strike_berat_3.wav` | golok / golok_8, kayu / impactwood22, metalwood / wood_breaking_01, pukul / hit24, pukul / hit35, senjata / sword-knife-clash-22 |
| `burst.wav` | breaking / bfh1_rock_falling_09, fire / fire, golok / golok_8, kayu / crack05, kayu / impactwood09, kayu / impactwood24, ledak / ledak, metalwood / wood_cracking_01, metalwood / wood_cracking_02, metalwood / wood_cracking_03, pukul / hit21, pukul / hit35, sfx100 / explosion, swishes / swish-12, swishes / swish-9 |
| `terluka_1.wav` | kayu / crack03, metalwood / metal_hit_01, pukul / hit09, pukul / hit37, rpg / creak3 |
| `terluka_2.wav` | kayu / crack01, metalwood / metal_hit_01, pukul / hit17, pukul / hit37, rpg / creak3 |
| `terluka_3.wav` | kayu / crack09, metalwood / metal_hit_01, pukul / hit15, pukul / hit37, rpg / creak3 |
| `dash_1.wav` | pedang / sword.7, pukul / hit37, sfx100 / splash_01, swishes / swish-10, swishes / swish-12 |
| `dash_2.wav` | pedang / sword.7, pukul / hit37, sfx100 / splash_01, swishes / swish-12, swishes / swish-3 |
| `dash_3.wav` | pedang / sword.7, pukul / hit37, sfx100 / splash_01, swishes / swish-12, swishes / swish-4 |
| `kena_ashling_1.wav` | breaking / bfh1_breaking_02, kayu / crack05, metalwood / wood_cracking_02 |
| `kena_ashling_2.wav` | breaking / bfh1_breaking_02, kayu / crack02, metalwood / wood_cracking_03 |
| `kena_ngengat_1.wav` | sfx100 / paper_01, tameng / impact.10, wings / wings_flap_large |
| `kena_ngengat_2.wav` | sfx100 / paper_04, tameng / impact.10, wings / wings_flap_large |
| `kena_snuffer_1.wav` | golok / golok_6, metal / bong1, rpg / metalPot1, senjata / sword-knife-clash-32 |
| `kena_snuffer_2.wav` | breaking / bfh1_metal_hit_06, golok / golok_6, metal / bong1, senjata / sword-thermos-hit-01 |
| `kena_simpul.wav` | breaking / bfh1_rock_falling_02, rpg / dropLeather, tameng / impact.8 |
| `kalah_ashling.wav` | breaking / bfh1_breaking_01, breaking / bfh1_rock_falling_01, breaking / bfh1_rock_falling_06, kayu / crack04, kayu / impactwood07, metalwood / wood_cracking_01, metalwood / wood_cracking_02, pukul / hit33 |
| `kalah_ngengat.wav` | breaking / bfh1_breaking_02, breaking / bfh1_rock_falling_08, pukul / hit14, pukul / hit37, sfx100 / paper_04, wings / wings_flap_large |
| `kalah_snuffer.wav` | breaking / bfh1_falling_04, breaking / bfh1_rock_breaking_01, breaking / bfh1_rock_falling_01, breaking / bfh1_rock_falling_09, golok / golok_8, kayu / impactwood25, ledak / ledak, metal / bong1, pukul / hit35, rpg / metalPot3, senjata / sword-knife-clash-41 |
| `padam.wav` | rpg / cloth1, rpg / dropLeather, sfx100 / splash_01, swishes / swish-12, swishes / swish-9 |
| `terbentuk.wav` | fire / fire, metalwood / wood_cracking_02, rpg / cloth1, swishes / swish-12, swishes / swish-9 |
| `tungku_istirahat.wav` | fire / fire, metalwood / wood_cracking_01, metalwood / wood_cracking_03, metalwood / wood_misc_05, rpg / cloth3, swishes / swish-12 |
| `simpul_pecah.wav` | breaking / bfh1_falling_04, breaking / bfh1_hit_02, breaking / bfh1_rock_breaking_01, breaking / bfh1_rock_falling_01, breaking / bfh1_rock_falling_06, breaking / bfh1_rock_falling_09, swishes / swish-12 |
| `tungku_menyala.wav` | fire / fire, metal / bong1, metalwood / wood_breaking_01, metalwood / wood_cracking_02, metalwood / wood_cracking_03, rpg / doorClose_3, swishes / swish-12 |
| `derak_bara.wav` | fire / fire, metalwood / wood_cracking_01, metalwood / wood_cracking_02, metalwood / wood_cracking_03, metalwood / wood_cracking_04 |
| `napas_api.wav` | fire / fire |
| `ashling_aba.wav` | metalwood / wood_cracking_01, metalwood / wood_cracking_02, metalwood / wood_cracking_03, metalwood / wood_cracking_04, sfx100 / paper_04 |
| `ashling_serang_1.wav` | breaking / bfh1_breaking_03, pedang / sword.10, pukul / hit37, swishes / swish-13, swishes / swish-9 |
| `ashling_serang_2.wav` | breaking / bfh1_breaking_02, pedang / sword.10, pukul / hit37, swishes / swish-13, swishes / swish-7 |
| `ngengat_aba.wav` | sfx100 / paper_01, wings / wings_flap_large |
| `ngengat_serang_1.wav` | pedang / sword.7, sfx100 / paper_01, swishes / swish-3, wings / wings_flap_large |
| `ngengat_serang_2.wav` | pedang / sword.7, sfx100 / paper_01, swishes / swish-4, wings / wings_flap_large |
| `snuffer_aba.wav` | metalwood / metal_sheet_03, rpg / creak2, sfx100 / metal_09 |
| `snuffer_sapu.wav` | metalwood / metal_sheet_06, pukul / hit37, senjata / sword-thermos-scrape-04, swishes / swish-12, swishes / swish-13, swishes / swish-9 |
| `snuffer_hantam.wav` | breaking / bfh1_rock_falling_01, breaking / bfh1_rock_falling_09, golok / golok_8, metal / bong1, pukul / hit35, rpg / doorClose_3, rpg / metalPot3, sfx100 / slam_02 |
| `langkah_1.wav` | rpg / cloth3, rpg / footstep02 |
| `langkah_2.wav` | rpg / cloth3, rpg / footstep03 |
| `langkah_3.wav` | rpg / cloth3, rpg / footstep04 |
| `langkah_4.wav` | rpg / cloth3, rpg / footstep05 |
| `pintu_naik.wav` | metalwood / metal_sheet_03, rpg / creak2, rpg / doorClose_3, rpg / metalLatch |
| `pijakan_retak.wav` | breaking / bfh1_rock_falling_02, metalwood / wood_cracking_01, metalwood / wood_cracking_04 |
| `pijakan_runtuh.wav` | breaking / bfh1_rock_breaking_01, breaking / bfh1_rock_falling_06 |
| `menu_pindah.wav` | metalwood / wood_hit_03, rpg / cloth3 |
| `menu_pilih.wav` | fire / fire, metalwood / wood_hit_05, swishes / swish-12 |
| `menu_kembali.wav` | metalwood / wood_hit_07, sfx100 / splash_01 |

## Musik (`Assets/Music`)

Tiga belas lagu disusun oleh kode di `Tools/Music/buat_musik.py`, yang ditulis dengan bantuan AI
(Claude): nadanya ditulis di sana, lalu dimainkan dengan sampel instrumen **FluidR3 GM** karya
Frank Wen, berlisensi **MIT**. Tidak ada rekaman lagu orang lain yang dipakai.

| File | Dipakai di |
|---|---|
| `title.ogg` | layar judul, berulang |
| `intro.ogg` | pembuka, sekali; bagiannya berganti di detik 0, 9, 18, 27, 36 |
| `lower_explore.ogg`, `lower_combat.ogg` | ruangan 1 sampai 4 |
| `middle_explore.ogg`, `middle_combat.ogg` | ruangan 5 dan 6 |
| `upper_explore.ogg`, `upper_combat.ogg` | ruangan 7, dan saat melawan The First Taper |
| `chase.ogg` | ruangan 8 |
| `hall.ogg` | ruangan 9 |
| `boss_fase1.ogg`, `boss_fase2.ogg` | The Snuffer, sebelum dan sesudah gelap |
| `ending.ogg` | sejak Dash ke dalam tungku, sekali |

Pasangan `explore` dan `combat`, juga dua fase boss, panjangnya sama persis dan berjalan bersamaan.
`MusicDeck.cs` hanya mengubah volumenya.

## Catatan

- `ambience.ogg` dan paket ayunan (`swishes`) diunggah tanpa keterangan cara pembuatannya, jadi tidak
  bisa dipastikan seluruhnya hasil rekaman langsung.
- Volume, variasi nada, dan jeda tiap suara diatur di Inspector: objek `Kindler`, `Audio`,
  `WickSound`, dan tiap musuh.
