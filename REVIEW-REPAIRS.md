# Novex Projects — verificare și remedieri

## Remedieri aplicate în această copie

1. **Endpoint Vercel configurat greșit la build (blocant).** `MainWindow.xaml.cs` folosea `https://DOMENIUL-TAU.vercel.app`, în timp ce `Set-Endpoints.ps1` căuta numai `https://YOUR-VERCEL-PROJECT.vercel.app`. Scriptul raporta succes fără să înlocuiască domeniul. Acum scriptul înlocuiește declarația `BaseUrl` indiferent de valoarea anterioară, validează domeniul HTTPS și confirmă valoarea scrisă.
2. **Build fără verificare efectivă a endpointului.** `build-release.ps1` verifică acum că placeholder-ele nu au rămas înainte de `dotnet publish`.
3. **Pachete fără integritate verificabilă.** Endpointul `/api/package` refuză acum aplicațiile fără SHA-256 valid; launcherul refuză descărcarea dacă serverul nu furnizează un SHA-256 valid. Astfel, nu se mai instalează pachete fără verificarea hash-ului.
4. **URL-uri de pachete private.** Endpointul verifică path-ul Storage și URL-ul semnat înainte de a-l returna; URL-urile finale trebuie să fie HTTPS și fără user/password în URL.
5. **Interfață Admin.** Eticheta SHA-256 clarifică faptul că hash-ul este obligatoriu pentru URL-uri externe.

## Verificări efectuate aici

- Sintaxa JavaScript pentru `api/package/index.js`, `api/catalog/index.js`, `api/license/verify.js`, `index.js` și scriptul JavaScript din panoul Admin: verificată cu `node --check`.
- Structura SQL, permisiunile/RLS, rutele API și fluxul launcherului: revizuite static.
- Nu am găsit credențiale Supabase/Vercel reale în fișierele proiectului incluse în arhivă.

## Ce nu poate fi confirmat din această sesiune

- Accesul live la `https://licenseskeyss.vercel.app/api/catalog` nu a putut fi stabilit din mediul de verificare; requestul nu a putut ajunge la host.
- Nu există SDK-ul .NET / PowerShell în mediul de verificare, deci nu am putut compila WPF-ul sau executa scripturile Windows aici.
- Nu am acces la proiectul tău Vercel/Supabase și nu am publicat modificările în conturile tale.

## Pașii necesari după ce descarci arhiva reparată

Din folderul proiectului, pe Windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\build-release.ps1" -VercelUrl "https://licenseskeyss.vercel.app"
```

Apoi verifică în sursă că `BaseUrl` este `https://licenseskeyss.vercel.app` și testează:

- `https://licenseskeyss.vercel.app/api/catalog`
- `/admin/` — autentificare și operații admin
- licență invalidă, licență validă, limită dispozitive și revocare
- descărcare ZIP cu SHA-256 corect și respingerea unui hash greșit.

Dacă `/api/catalog` răspunde cu `Catalog service is not configured`, setează `SUPABASE_URL` și `SUPABASE_ANON_KEY` în Vercel. Dacă răspunde cu `Catalog database unavailable`, rulează `database/setup.sql` în Supabase și verifică funcția `novex_public_catalog()`. Pentru `/api/package` este necesară și `SUPABASE_SERVICE_ROLE_KEY`, exclusiv în variabilele server-side Vercel.
