# Catatan Perubahan GDD OROUBOROS

Catatan ini mencatat perubahan game dibandingkan GDD, kapan terjadinya, dan alasannya, termasuk fitur yang dipotong atau belum ada. Nomor bagian mengikuti delapan bagian GDD.

Versi final GDD (15 Desember 2026) ada di [GDD.pdf](GDD.pdf). Versi ini menerima semua saran Draf 4 dan menyesuaikan isinya dengan game saat ini. Draf sebelumnya ada di Google Drive: Draf 3 (4 Desember 2026) dan Draf 4 (6 Desember 2026, berupa saran).

Alasan diambil dari Bab 9 (Catatan Perubahan Rancangan) dan bagian 8.4 di GDD final.

## Perubahan

| Kapan | Bagian | Perubahan | Alasan |
| --- | --- | --- | --- |
| Sebelum 26 Nov 2026 | 6. Wireframe | Layar judul baru | Supaya lebih enak dipandang dan lebih layak |
| Sebelum 26 Nov 2026 | 4. Mekanik | Guard dibatasi 3 kali per pertarungan | Supaya Guard tidak dipakai terus-menerus; pemain harus menimbang kapan bertahan dan kapan menyerang |
| Sebelum 26 Nov 2026 | 5. Progresi | Slime ungu ditambahkan | Menambah variasi musuh |
| Sebelum 26 Nov 2026 | 6. Wireframe | Sprite dan latar layar battle | Layar battle sebelumnya masih memakai gambar sementara; sprite dan latar membuat pertarungan lebih jelas dan menarik |
| Sebelum 26 Nov 2026 | 7. Umpan balik | Musik main menu | Memberi suasana sejak layar judul (lagunya diganti pada 15 Des 2026 karena lisensi) |
| 26 Nov 2026 | Semua | Draf GDD pertama disusun dari isi proyek | Mencatat rancangan yang sudah berjalan |
| 27 Nov 2026 | 8. Peran | Pembagian tugas sementara; puzzle, quest tracking, dan shop masuk rencana | Mengikuti pembagian tugas tim |
| 2 Des 2026 | 4. Mekanik | XP dan level, 3 slot save di api unggun, layar File Select, rumah, lubang jebakan ke gua, puzzle switch, peti, teks dialog per halaman | Mengikuti pembagian tugas tim |
| 3 Des 2026 | 4, 5, 6 | Batas tepi peta; Deep Cave dengan puzzle kedua, Secret Library, boss King Slime, kunci, pintu gua tersegel, end credits. Koin kemenangan dan layar Victory tidak dipakai lagi | Mengikuti pembagian tugas tim |
| 4 Des 2026 | 5. Menang | Game dimulai di Old Cave dan akhir game dipindah ke pintu besi di sana | Awal dan akhir game berada di tempat yang sama, sesuai judul Ouroboros (siklus) |
| 4 Des 2026 | Semua | GDD diperbarui ke Draf 3 | Mencatat rancangan yang sudah berjalan |
| 5 Des 2026 | 6. Wireframe | Daftar objective di kanan atas dan panah emas ke tujuan berikutnya (11 langkah) | Playtest: pemain baru tidak tahu tujuannya. Formulir A Abdullah Fatih Azzam: "Area 2: ada bagian yang tidak jelas tujuannya" |
| 5 Des 2026 | 6. Wireframe | Jendela dibuka maksimal, layar diperbesar, kamera peta 3,2 | Formulir A Abdullah Fatih Azzam: "dimensi layar kecil" |
| 5 Des 2026 | 4. Mekanik | Area deteksi slime diperbesar (16 × 15 piksel) | Pengamatan penyaji saat playtest: slime kadang tidak memulai battle bila didekati dari atas atau bawah |
| 5 Des 2026 | 6. Wireframe | Panah putih di atas kepala ksatria saat tertutup pohon | Pengamatan penyaji saat playtest: ksatria hilang di balik pohon |
| 5 Des 2026 | 6. Wireframe | HUD baru: potret, level, bar HP dan XP | Perbaikan dari hasil playtest |
| 5 Des 2026 | 4. Mekanik | Api unggun kedua di Deep Cave | Perbaikan dari hasil playtest: pemain bisa memulihkan HP dan menyimpan di dekat boss tanpa kembali ke hutan |
| 6 Des 2026 | 5. Progresi | Langkah "Grow stronger" sampai Lv 4 (sebelumnya Lv 3); peti kakek hanya terbuka di Lv 4 | Tim tidak bisa mengalahkan King Slime di Lv 3 |
| 6 Des 2026 | 5. Progresi | King Slime 55 HP, damage 5–7 (sebelumnya 45 HP, 4–6); slime ungu memberi 15 XP | Menyesuaikan angka di GDD dengan data musuh di game |
| 6 Des 2026 | 4. Mekanik | Dua peti di Forest (15 XP), satu slime ungu di Cave | King Slime terlalu sulit di level 3; perbaikan dari hasil playtest |
| 6 Des 2026 | 7. Umpan balik | Bunyi objective baru dan selesai, fanfare naik level, musik saat bicara dengan kakek | King Slime terlalu sulit di level 3; perbaikan dari hasil playtest |
| 6 Des 2026 | 6. Wireframe | Game Over dibuat ulang: latar hitam, judul merah, petunjuk naik level, lagu Game Over | GDD 6.7: layar Game Over memakai tema abu-abu yang berbeda dari main menu |
| 6 Des 2026 | 6. Wireframe | Layar tips saat pindah area; tombol Credits di judul baru muncul setelah game tamat | King Slime terlalu sulit di level 3; perbaikan dari hasil playtest |
| 6 Des 2026 | Semua | GDD Draf 4 diketik sebagai saran di Drive | Mencatat perubahan 5–6 Des |
| 14 Des 2026 | 4. Mekanik | Slime tidak lagi diam: PATROL, CHASE, RETURN dengan A\* (sight 64 px, lepas 112 px, batas 128 px dari rumah, kecepatan 40, tanda "!" 0,4 s, tenang 3 s setelah Retreat). King Slime tidak berubah | Fitur wajib UAS nomor 6: musuh tiga state dengan pencarian jalur |
| 14 Des 2026 | 5, 6 | Ringkasan main (waktu main, musuh dikalahkan, level, total XP) di Game Over dan THE END; jumlah musuh ikut tersimpan di save | Fitur wajib UAS nomor 3 dan 4: skor atau waktu di luar objek pemain dan hasil akhir di Game Over |
| 14 Des 2026 | 7. Umpan balik | Animasi ksatria (idle, walk, sprint) lewat AnimationTree dengan dua ambang | Fitur wajib UAS nomor 7: perpindahan klip lewat parameter state machine |
| 14 Des 2026 | 2, 4, 5 | Sprite kakek buatan tim dengan animasi jalan; bunyi ketik per tokoh; kakek membuka petinya di level 4; quest kunci; pilihan Give atau Keep dengan dua ending; menu Jeda, Settings, dan simpan diseragamkan; peti ketiga di hutan; bunyi objective dihapus | Memberikan hadiah kepada pemain yang mengerti gameplay loop game tersebut |
| 15 Des 2026 | 4, 7, 8 | Collision objek disesuaikan dengan gambarnya; pohon dan objek menutupi ksatria saat ksatria di belakangnya; musik judul diganti ke Orchestral Funky Hip-Hop Beat (Glitch, CC BY-NC 3.0); gambar sementara dihapus; build Windows di itch.io | Temuan saat uji coba tim; asal dan lisensi musik judul lama tidak diketahui |
| 15 Des 2026 | Semua | GDD versi final ([GDD.pdf](GDD.pdf)) | Menerima saran Draf 4 dan mencatat isi game saat ini |

## Fitur di GDD yang belum ada di game

Keputusan untuk fitur yang tidak dibuat, beserta alasannya.

| Fitur | Bagian GDD | Status di game | Keputusan |
| --- | --- | --- | --- |
| Quest tracking | 8.2 | Ada dalam bentuk panel objective, quest kakek, dan quest kunci | Dipakai dalam bentuk ini (GDD final 8.2) |
| Shop | 8.2 | Tidak dibuat | Tidak dibuat (GDD final 8.2 dan 8.4 Should) |
| Potion dan skill MP | 8.4 (Could) | Tidak dibuat | Tidak dibuat: HP sudah pulih di api unggun dan waktu dipakai untuk fitur wajib UAS (GDD final 8.4) |
| Statistik Def | 8.4 | Tidak dibuat | Tidak dibuat: pertahanan sudah diwakili Guard (blok 90–100%, 3 kali per pertarungan); naik level menambah HP dan damage |
| Animasi serang dan terkena ksatria | 8.2 | Tidak dibuat | Tidak dibuat (GDD final bagian 7) |
| Musuh "guard" | 5 | Data ada, tidak dipakai; diganti King Slime sebagai boss | Diganti |
| Layar Victory dan koin kemenangan | 4, 7 | Masih ada di proyek, tidak tercapai | Diganti pintu besi dan end credits (3 Des 2026) |
| Ekspor web | 1, 8.4 (Won't) | Tidak dibuat | Godot 4 belum bisa mengekspor proyek C# ke web |
