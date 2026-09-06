# Panduan OverlayLock: Run, Publish, dan Startup Otomatis

Aplikasi overlay fullscreen native Windows yang otomatis muncul/hilang berdasarkan jadwal.

---

## 1. Prasyarat

- Visual Studio Community 2022+ atau .NET SDK 8.0 / 9.0+
- Windows 10 atau 11
- Folder project: `window-overlay` (berisi `OverlayLock.csproj`, `Form1.cs`, `Program.cs`, `jadwal.txt`)

**Verifikasi SDK:**
```powershell
dotnet --version
```
Output harus menunjukkan versi 8.0 atau lebih tinggi.

---

## 2. Build Lokal dan Jalankan (Debug)

### Buka folder project di terminal:
```powershell
cd "D:\WEBSITE\window-overlay"
```

### Restore dependencies:
```powershell
dotnet restore
```

### Build debug version:
```powershell
dotnet build
```

Expected output: `Build succeeded in X.XXXs`

### Jalankan aplikasi:
```powershell
dotnet run
```

**Apa yang terjadi:**
- Jendela fullscreen muncul dengan teks hitam "KOMPUTER TIDAK DAPAT DIGUNAKAN" di tengah
- Menampilkan jadwal akses berikutnya dan countdown waktu sisa dalam format:
  ```
  KOMPUTER TIDAK DAPAT DIGUNAKAN
  
  Jadwal komputer terbuka pada tanggal XX MMMM YYYY
  
  Sisa waktu:
  X hari XX jam XX menit XX detik
  ```
- Overlay otomatis hide/show setiap detik berdasarkan jadwal.txt
- Alt+F4, Alt+Tab, dan Windows key tidak berfungsi (diblok)

### Cek jadwal:
Edit file `jadwal.txt` untuk mengubah jam akses. Format:
```
YYYYMMDD HHMM HHMM
HARI HHMM HHMM
```

Contoh:
```
20260512 1400 1600    # Tanggal 12 May 2026, jam 14:00-16:00
Senin 0700 1600       # Setiap Senin, jam 07:00-16:00
```

**Behavior:**
- Di dalam jam akses: overlay HIDE (komputer bisa dipakai)
- Di luar jam akses: overlay SHOW dengan menampilkan jadwal akses berikutnya dan countdown waktu sisa
- Countdown update setiap detik secara real-time sampai overlay muncul

---

## 3. Build Release dan Publish Single EXE

### Build release version:
```powershell
dotnet build -c Release
```

### Publish sebagai single self-contained EXE:
```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

**Proses ini memakan waktu ~2-5 menit (download .NET runtime).**

### Lokasi output:
```
bin\Release\net8.0-windows\win-x64\publish\OverlayLock.exe
```

File EXE berukuran ~150-200 MB (sudah termasuk .NET runtime, tidak perlu install .NET di mesin lain).

### Verifikasi file publish:
```powershell
dir bin\Release\net8.0-windows\win-x64\publish
```

Pastikan ada:
- `OverlayLock.exe`
- `jadwal.txt` (otomatis tersalin dari project root)

---

## 4. Jalankan EXE Langsung dari Folder Publish

```powershell
cd bin\Release\net8.0-windows\win-x64\publish
.\OverlayLock.exe
```

Aplikasi akan membaca `jadwal.txt` dari folder yang sama dengan EXE.

**Tips:**
- Bisa dipindahkan ke folder manapun, asalkan `jadwal.txt` disertakan.
- Tidak perlu install .NET di mesin target (sudah self-contained).

---

## 5. Setup Auto-Start saat Windows Menyala

### Opsi A: Menggunakan Startup Folder (Simpel)

1. Tekan `Win + R`, ketik:
   ```
   shell:startup
   ```

2. Folder Startup terbuka. Tuju ke:
   ```
   C:\Users\{USERNAME}\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup
   ```

3. Copy file `OverlayLock.exe` dan `jadwal.txt` ke folder ini.

4. (Opsional) Buat shortcut EXE di startup folder:
   - Klik kanan `OverlayLock.exe` → Create shortcut
   - Copy shortcut ke startup folder
   - Klik kanan shortcut → Properties → Advanced → Centang "Run as administrator" (untuk privilege lebih tinggi)

5. Restart Windows dan verifikasi overlay muncul.

### Opsi B: Menggunakan Registry (Advanced)

Buat file `.reg` dan jalankan:

```reg
Windows Registry Editor Version 5.00

[HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run]
"OverlayLock"="C:\\Path\\To\\OverlayLock.exe"
```

Ganti `C:\\Path\\To\\OverlayLock.exe` dengan path absolut ke EXE Anda.

Simpan sebagai `install_startup.reg` lalu double-click untuk import ke registry.

### Opsi C: Batch Script Install

Buat file `install_startup.bat`:

```batch
@echo off
REM Install to startup folder
set STARTUP_FOLDER=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup
copy OverlayLock.exe "%STARTUP_FOLDER%\"
copy jadwal.txt "%STARTUP_FOLDER%\"
echo OverlayLock installed to startup folder.
echo Restart Windows to activate.
pause
```

Jalankan script ini dari folder publish.

### Uninstall dari Startup

Buka startup folder dan hapus `OverlayLock.exe` dan `jadwal.txt`.

---

## 6. Management dan Troubleshooting

### Matikan overlay (debug saja):

Tekan `Ctrl+Alt+Del` → Task Manager → Cari `OverlayLock` → End Process.

(Catatan: Fitur blok hotkey tidak bisa mencegah Ctrl+Alt+Del karena itu sistem key di level OS.)

### Update jadwal saat aplikasi running:

Edit file `jadwal.txt` langsung; aplikasi membaca ulang setiap 5 detik (tidak perlu restart).

### Cek log error (optional):

Saat dev, jalankan dengan:
```powershell
dotnet run
```

Pesan error akan tampil di console.

### Jadwal tidak bekerja?

1. Verifikasi format jadwal.txt (harus HHMM tanpa pemisah, misal: `1400` bukan `14:00`)
2. Verifikasi nama hari benar: `Senin`, `Selasa`, `Rabu`, `Kamis`, `Jumat`, `Sabtu`, `Minggu`
3. Pastikan jam sistem Windows akurat
4. Cek apakah baris dimulai dengan `#` (komentar di-skip)

---

## 7. Deployment Checklist

- [ ] Build release sukses (`dotnet build -c Release`)
- [ ] Publish sukses (`dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true`)
- [ ] File `OverlayLock.exe` dan `jadwal.txt` ada di folder publish
- [ ] EXE bisa dijalankan langsung dari publish folder (tidak perlu .NET SDK)
- [ ] Overlay muncul saat di luar jam akses
- [ ] Overlay hide saat dalam jam akses
- [ ] Copy ke startup folder sesuai opsi (A/B/C)
- [ ] Restart Windows dan verifikasi overlay auto-start
- [ ] Ctrl+Alt+Del masih berfungsi (bypass terakhir)

---

## 8. Catatan Keamanan

### Apa yang bisa di-blok aplikasi:
- Alt+F4 (close window)
- Alt+Tab (switch window)
- Windows key + any key

### Apa yang TIDAK bisa di-blok dari user-mode app:
- Ctrl+Alt+Del (system-level)
- Task Manager kill process
- Safe Mode boot
- Admin user override
- Fisik power button

Untuk keamanan ekstrem, lihat prompt.txt bagian "Agar Lebih Sulit Ditutup" (service, shell replacement, assigned access, kiosk mode).

---

## 9. Quick Reference Commands

| Tujuan | Command |
|--------|---------|
| Build debug | `dotnet build` |
| Run debug | `dotnet run` |
| Build release | `dotnet build -c Release` |
| Publish single EXE | `dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true` |
| Hapus build cache | `dotnet clean` |
| Check .NET version | `dotnet --version` |

---

## 10. Kontak & Support

Untuk modifikasi lebih lanjut (pesan custom, multi-monitor, logging, dll), edit file `Form1.cs` dan rebuild.

Jika ada pertanyaan teknis tentang project, tanya ke developer.

---

**Last Updated:** May 2026
