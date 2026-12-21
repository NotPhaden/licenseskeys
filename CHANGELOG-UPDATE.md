# Novex Projects — actualizare interfață și activare

## Modificări

- La pornire, fereastra principală rămâne ascunsă până când catalogul este încărcat și licențele necesare sunt verificate.
- La prima pornire, utilizatorul vede fereastra de activare; dacă anulează activarea, launcherul se închide fără să afișeze biblioteca.
- Licențele deja salvate sunt reverificate online înainte de afișarea bibliotecii.
- Fereastra principală are un aspect vizual actualizat: spațiere, navigare, carduri, butoane și banner cu stil unitar.
- Fereastra de activare are un design separat, mai curat și mai modern.
- Dacă endpointul de pachete refuză cererea, aplicația afișează codul HTTP și detaliul JSON returnat de server, în locul mesajului generic.
- Corectată construirea URL-ului semnat Supabase Storage: calea `/object/sign/...` este rezolvată sub `/storage/v1`, nu direct la rădăcina domeniului.
- Endpointul implicit este `https://licenseskeyss.vercel.app`; scriptul de build îl poate configura în continuare cu `-VercelUrl`.

## Verificări efectuate

- `node --check` pentru funcțiile API JavaScript.
- Parsare XML pentru `MainWindow.xaml`.
- Verificare integritate arhivă ZIP.

## De verificat pe Windows / Vercel

- Build-ul WPF trebuie rulat pe un PC cu .NET 8 SDK.
- Trebuie confirmate în Vercel variabilele `SUPABASE_URL`, `SUPABASE_ANON_KEY` și `SUPABASE_SERVICE_ROLE_KEY`.
- În tabelul `novex_apps`, aplicația trebuie să fie publicată, `installer_url` trebuie să indice fișierul corect (`storage://...` sau URL HTTPS), iar `sha256` trebuie să fie SHA-256-ul real al arhivei ZIP.
- După publicare, încearcă din nou instalarea. Dacă serverul refuză cererea, noua versiune a launcherului va afișa motivul tehnic primit de la endpoint.

Nu s-a efectuat o instalare live și nu s-a verificat accesul la conturile Vercel/Supabase.
