# Sumi (墨)

Web belajar menulis huruf Jepang dari nol untuk orang Indonesia. Setiap goresan dinilai: urutan, arah, dan bentuknya.

## Menjalankan di komputer sendiri

Butuh .NET SDK 10 dan Docker.

1. Buat database PostgreSQL. Ganti `PASSWORD` dengan password pilihanmu.

   ```bash
   docker run --name sumi-postgres -e POSTGRES_USER=sumi -e POSTGRES_PASSWORD=PASSWORD -e POSTGRES_DB=sumi \
     -p 127.0.0.1:5433:5432 -v sumi-postgres:/var/lib/postgresql -d postgres:18
   ```

2. Simpan alamat database di user-secrets, bukan di `appsettings.json`.

   ```bash
   dotnet user-secrets set "ConnectionStrings:Default" \
     "Host=localhost;Port=5433;Database=sumi;Username=sumi;Password=PASSWORD" --project src/Sumi.Web
   ```

3. Buat tabelnya. Ulangi langkah ini setiap kali ada migration baru.

   ```bash
   dotnet tool restore
   dotnet ef database update --project src/Sumi.Infrastructure --startup-project src/Sumi.Web
   ```

4. Jalankan, lalu buka http://localhost:5296.

   ```bash
   dotnet run --project src/Sumi.Web --launch-profile http
   ```

Setelah komputer dinyalakan ulang, hidupkan lagi databasenya dengan `docker start sumi-postgres`.

## Test

```bash
dotnet test
node --test tests/Sumi.Web.Js/*.test.mjs   # butuh Node.js 22 atau lebih baru
```

Test tidak membutuhkan database.

## Konfigurasi

| Kunci | Isi | Tempat |
| --- | --- | --- |
| `ConnectionStrings:Default` | Alamat database PostgreSQL | user-secrets, atau environment variable `ConnectionStrings__Default` di server |
| `SampleCollection:Enabled` | Menyalakan halaman pengumpulan data uji di `/uji-coba` | `appsettings.Development.json`; di server biarkan mati |
| `StrokeGrading` | Ambang batas penilaian goresan | `appsettings.json` |

Lisensi data pihak ketiga ada di [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
