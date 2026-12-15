# OROUBOROS

RPG turn-based 2D bergaya pixel art dengan eksplorasi tampak atas, terinspirasi J-RPG lama. Dibuat untuk Tugas Besar Pemrograman Game (TSK1624512), Kelompok 3.

## Core gameplay loop

Pemain menjelajahi peta dan dikejar slime. Bila tertangkap, battle bergiliran dimulai, dan pemain memilih Attack, Guard, atau Retreat. Menang battle memberi XP untuk naik level. HP dipulihkan di api unggun, yang sekaligus menyimpan game. Setelah itu pemain kembali menjelajah dan turun ke gua untuk memecahkan puzzle switch, sampai King Slime dikalahkan dan pintu besi di Old Cave terbuka.

1. **Jelajah:** berjalan atau sprint, mengikuti objective di kanan atas.
2. **Bertemu:** slime melihat ksatria, muncul tanda "!", lalu slime mengejar. Bila tertangkap, battle dimulai.
3. **Bertarung:** Attack, Guard (3 kali per battle), atau Retreat.
4. **Pulih:** istirahat di api unggun untuk memulihkan HP dan menyimpan game.
5. **Ulang:** kembali menjelajah dengan level lebih tinggi. Bila HP habis, layar Game Over menampilkan ringkasan main, dan Play Again memuat save terakhir.

## Engine

- Godot 4.7.2 (.NET)
- C# di .NET 8. Semua script ditulis dalam C#, tanpa GDScript.

## Kontrol

| Aksi | Keyboard / mouse |
| --- | --- |
| Bergerak | W A S D atau tombol panah (juga D-pad atau stik kiri gamepad) |
| Sprint | Tahan Shift sambil bergerak |
| Interaksi (bicara, buka peti, pintu, tangga, istirahat dan simpan) | E |
| Jeda | Esc |
| Attack, Guard, Retreat | Klik tombol dengan mouse |
| Menu | Klik mouse |

## Build

Build Windows (ZIP): https://llol25642.itch.io/orouboros

Unduh ZIP, ekstrak, lalu jalankan `OROUBOROS.exe`. Biarkan file `.pck` dan folder data tetap di samping `.exe`.

Menjalankan dari source:

1. Pasang Godot 4.7.2 versi .NET dan .NET 8 SDK.
2. Buka `project.godot` di Godot.
3. Tekan Play.

## Pembagian peran

| Anggota | Peran |
| --- | --- |
| Arga Mulyana Saputra | Fighting mechanics |
| Farras Sheehan Arnantyo | Quest tracking |
| Muhamad Reswara Suryawan | Desain map, eksplorasi, dan puzzle |

## Kanban

Papan proyek: https://github.com/users/Reza2005/projects/2

Kartu bergerak lewat kolom Brainstorm → Tasks → Test (diperiksa anggota lain) → Ready For Deployment (selesai).

## Dokumen

- Game Design Document (final): [Docs/GDD.pdf](Docs/GDD.pdf)
- Catatan perubahan GDD: [Docs/CHANGELOG-GDD.md](Docs/CHANGELOG-GDD.md)
- Laporan playtesting: [Docs/Laporan-Playtesting.pdf](Docs/Laporan-Playtesting.pdf), bukti sebelum/sesudah perbaikan di [Docs/bukti-playtest/](Docs/bukti-playtest/)
- Kredit aset: [CREDITS.md](CREDITS.md)
- Daftar fitur dari papan lama: [Docs/ROADMAP.md](Docs/ROADMAP.md), ide yang belum diambil: [Docs/IDEAS.md](Docs/IDEAS.md)
