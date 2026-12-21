# Novex Projects – corecții și pașii de publicare

## Ce a fost corectat în sursă

- Launcherul cere cheia la pornire pentru fiecare aplicație care nu are deja o licență validă salvată. Cheia este verificată online pentru aplicația selectată; anularea lasă aplicația neactivată.
- Cheile salvate valide sunt reverificate la pornire.
- Panoul Admin generează automat slug-uri din numele aplicațiilor și normalizează diacriticele românești, spațiile și semnele de punctuație.
- Panoul Admin afișează mesajele detaliate returnate de Supabase la erori de salvare.
- Handlerul catalogului mai informativ este instalat în ruta reală Vercel `api/catalog/index.js`.
- A fost adăugat `database/diagnostic.sql` pentru verificări numai în citire.

## Foarte important: domeniul Vercel

În sursa din arhiva inițială, `BaseUrl` era `https://YOUR-VERCEL-PROJECT.vercel.app`. Acesta este un placeholder, nu un domeniu funcțional. Dacă rămâne așa, launcherul nu poate încărca catalogul și, în consecință, nu are aplicații pentru care să ceară licențe la pornire.

După ce ai domeniul proiectului din Vercel, pe Windows deschide PowerShell în folderul repository-ului și rulează:

```powershell
.\scripts\build-release.ps1 -VercelUrl "https://DOMENIUL-TAU.vercel.app"
```

Nu folosi `dotnet build` simplu pentru versiunea de distribuție: scriptul configurează mai întâi domeniul API și apoi publică EXE-ul single-file.

## Verificarea aplicațiilor din Supabase

Rulează `database/diagnostic.sql` în Supabase → SQL Editor. Launcherul primește numai aplicațiile cu `published = true`, prin RPC-ul `novex_public_catalog()`.

Pentru fiecare aplicație sunt necesare `name`, `slug` unic, `version`, `installer_url` și `executable`. Pentru pachet privat, în Admin încarcă ZIP-ul și lasă interfața să completeze `installer_url` și SHA-256. Apoi creează o licență în tabul Licențe, asociată aplicației respective.

## Ce nu poate fi confirmat din arhivă

Nu sunt incluse credențialele contului tău Vercel/Supabase și nici domeniul real Vercel. De aceea nu se poate testa conexiunea live sau publica automat în conturile tale. Build-ul WPF trebuie rulat pe Windows cu .NET 8 SDK.
