# Novex Projects

## Dacă nu știi unde este API-ul

Nu trebuie să găsești separat un API. După ce proiectul este publicat în Vercel, Vercel îi atribuie un domeniu, de forma `https://numele-proiectului.vercel.app`. Acela este domeniul API-ului.

1. Intră în Vercel și deschide proiectul Novex Projects.
2. Apasă **Deployments**, apoi deschide ultimul deployment reușit.
3. Apasă **Visit** sau copiază domeniul afișat sus. Nu copia `/api/catalog`; ai nevoie doar de domeniu.
4. Adaugă domeniul ca variabilă `VERCEL_URL` în GitHub → Settings → Secrets and variables → Actions → Variables, apoi publică un tag nou pentru a genera launcherul cu domeniul corect.

După publicare, catalogul va fi la `https://DOMENIU-VERCEL/api/catalog`. Nu trimite nimănui valorile cheilor Supabase. Dacă nu ai încă un proiect Vercel, urmează secțiunea Vercel de mai jos.


Launcher WPF pentru Windows x64 + panou web de administrare + Supabase. Aplicațiile sunt instalate și rulate pe PC-ul fiecărui utilizator. O singură licență globală este obligatorie la pornirea launcherului; activarea este înregistrată per dispozitiv.

## Ce include

- Catalog dinamic de aplicații publicate de administrator.
- Panou web: autentificare Supabase, adăugare/editare/ascundere/ștergere aplicații.
- Încărcare de arhive ZIP în bucket Supabase Storage privat sau folosirea unui URL HTTPS.
- Generare de licențe globale pentru launcher, cu durată și limită de dispozitive.
- Activare/verificare online obligatorie la fiecare pornire a launcherului și înainte de descărcarea pachetelor.
- Dezactivare licență, prelungire, ștergere și revocare dispozitive din panou.
- Instalare/actualizare locală cu verificare SHA-256 și verificarea căii executabilului.
- Launcher publicat ca EXE Windows x64 single-file prin GitHub Actions.

## 1. Supabase

1. Creează sau selectează proiectul Supabase.
2. În SQL Editor rulează integral `database/setup.sql`.
3. În Authentication → Users creează utilizatorul administrator.
4. Copiază UUID-ul utilizatorului și rulează separat:

```sql
insert into public.novex_admins(user_id)
values ('UUID-UL-UTILIZATORULUI-ADMIN');
```

5. Păstrează bucket-ul `novex-installers` privat. Scriptul SQL creează bucket-ul și politicile SELECT/INSERT/UPDATE/DELETE doar pentru admin. Politica SELECT este necesară și la upload cu `x-upsert: true`.
6. Verifică faptul că adminul este înscris în tabel:

```sql
select a.user_id, u.email
from public.novex_admins a
join auth.users u on u.id = a.user_id;
```

Dacă utilizatorul nu apare, rulează `insert into public.novex_admins(user_id) values ('UUID-UL-UTILIZATORULUI-ADMIN');`. Un 403 cu `new row violates row-level security policy` indică de regulă că JWT-ul autentificat nu trece politica admin sau lipsește politica Storage corespunzătoare.
7. Dacă ai deja baza de date configurată, rulează și `database/migration-global-launcher-license.sql` în SQL Editor. Din Project Settings → API copiază Project URL, publishable/anon key și service_role key. **Service role key este secret și se adaugă numai în Vercel, niciodată în launcher, pagina admin sau GitHub client-side.**

> Dacă ai deja proiectul Supabase configurat, rulează `database/migration-global-launcher-license.sql` pentru a adăuga funcția de verificare a licenței globale. Licențele vechi asociate aplicațiilor nu devin automat licențe globale; generează o cheie nouă din panoul Admin.

## 2. Vercel

Importă repository-ul GitHub privat în Vercel și setează următoarele Environment Variables pentru Production (și Preview dacă testezi acolo):

- `SUPABASE_URL` — Project URL
- `SUPABASE_ANON_KEY` — publishable/anon key
- `SUPABASE_SERVICE_ROLE_KEY` — service role key, numai server-side, necesară pentru linkuri temporare de download din Storage privat

Deploy. Rute:

- `https://DOMENIU.vercel.app/admin/` — panou admin
- `https://DOMENIU.vercel.app/api/catalog` — catalog pentru launcher
- `https://DOMENIU.vercel.app/api/license/verify-launcher` — verificare licență globală la pornirea launcherului
- `https://DOMENIU.vercel.app/api/package` — autorizare și link temporar de download după verificarea licenței

Pagina admin se conectează direct la Supabase Auth cu publishable/anon key și folosește RLS. Nu introduce service role key în pagina admin.

## 3. Adăugarea aplicațiilor

În `/admin/`:

1. Autentifică-te cu utilizatorul adăugat în `novex_admins`.
2. Completează nume, slug unic, versiune, descriere și executabilul relativ din arhivă.
3. Încarcă un ZIP în Storage privat sau introdu un URL HTTPS către un ZIP găzduit extern.
4. Pentru URL extern, completează SHA-256-ul arhivei. Pentru upload în Storage, interfața calculează SHA-256 automat.
5. Publică aplicația.
6. În tabul Licențe generează o cheie globală pentru client, număr de zile și număr maxim de PC-uri.
7. Trimite clientului cheia. O introduce o singură dată, la pornirea launcherului, și va putea accesa toate aplicațiile publicate.

**Formatul pachetului:** ZIP care conține aplicația și executabilul indicat în câmpul `Executabil din arhivă`. Exemplu: `Release/MyTool.exe` dacă executabilul este în acel folder. Nu folosi căi absolute sau `..`.

Distribuie numai instalatoare pe care ai dreptul să le redistribui. Pentru aplicații terțe, dacă licența producătorului nu permite redistribuirea, folosește un URL oficial de download și respectă termenii producătorului. Launcherul actual acceptă pachete ZIP, nu rulează instalatoare EXE/MSI arbitrare.

### Verificare dacă aplicația introdusă apare în catalog

Rulează în Supabase → SQL Editor:

```sql
select id, name, slug, published, installer_url, executable
from public.novex_apps
order by created_at desc;

select public.novex_public_catalog();
```

Launcherul afișează numai rândurile cu `published = true`. Dacă aplicația există, dar este ascunsă, public-o din panoul Admin sau rulează pentru slug-ul corect:

```sql
update public.novex_apps
set published = true, updated_at = now()
where slug = 'slugul-aplicatiei';
```

Dacă `novex_public_catalog()` raportează că funcția nu există, rulează integral `database/setup.sql`. Dacă aplicația apare în SQL dar nu în launcher, verifică mai întâi URL-ul Vercel configurat în launcher: build-ul trebuie făcut cu `scripts/build-release.ps1 -VercelUrl "https://DOMENIU-VERCEL.vercel.app"`. Sursa cu placeholder nu poate încărca catalogul live.

## 4. Configurează și publică launcherul

În GitHub → Settings → Secrets and variables → Actions → Variables adaugă:

- `VERCEL_URL` = `https://DOMENIU.vercel.app` (fără `/` la final)

Pentru build local pe Windows, din folderul repository-ului:

```powershell
./scripts/build-release.ps1 -VercelUrl "https://DOMENIU.vercel.app"
```

Rezultatul este `publish/NovexProjects.exe`.

Pentru GitHub Actions, creează un tag:

```bash
git tag v1.0.0
git push origin v1.0.0
```

Workflow-ul Windows compilează EXE-ul și îl atașează la GitHub Release. Repository-ul trebuie să rămână **Private** dacă nu dorești să expui sursa.

## 5. Securitate și limite reale

- Nu pune niciodată `service_role`, parole sau secrete în EXE ori în browser.
- Bucket-ul de instalatoare este privat; catalogul public nu returnează URL-uri de pachete. Endpoint-ul `/api/package` verifică licența și dispozitivul înainte să emită un URL semnat cu expirare de o oră.
- Launcherul solicită o singură cheie globală la prima pornire și verifică licența online la fiecare pornire. API-ul de pachete verifică aceeași cheie înainte de descărcare. Dacă serviciul nu este disponibil, pornirea/descărcarea este refuzată (nu există bypass offline).
- Cheia globală este păstrată local în `%LOCALAPPDATA%\NovexProjects\licenses\launcher.key`; protejează contul Windows al utilizatorului.
- `max_devices` limitează activările înregistrate. HWID-ul launcherului este un SHA-256 derivat din Windows MachineGuid. Acesta rămâne stabil la reporniri și la reinstalarea aplicației, dar se poate schimba la reinstalarea Windows; nu este o identitate hardware imposibil de falsificat.
- Revocarea dispozitivului se aplică la următoarea verificare online.
- Pentru aplicații terțe obișnuite, launcherul nu poate împiedica în mod absolut utilizatorul să deschidă direct EXE-ul instalat sau să îl copieze. Numai aplicațiile care implementează propria verificare de licență pot impune controlul în interiorul aplicației. Nu modificăm/injectăm cod în executabile terțe.
- Un EXE .NET single-file nu este imposibil de inspectat sau modificat. Pentru distribuție comercială, semnează digital launcherul și pachetele și monitorizează abuzul/ratele API.

## 6. Verificare înainte de lansare

După configurare, generează o licență globală de test și testează cu o aplicație de probă ZIP:

1. Catalogul apare în launcher.
2. Cheie greșită / expirată / dezactivată este refuzată.
3. Cheia validă instalează local și pornește executabilul corect.
4. Același key pe un al doilea PC este refuzat când limita este 1.
5. Revocarea licenței sau dispozitivului blochează următoarea pornire.
6. O versiune nouă înlocuiește versiunea veche după verificarea hash-ului.

Build-ul WPF trebuie compilat și testat pe Windows cu endpoint-ul Vercel real; mediul de lucru curent nu are configurarea ta Supabase/Vercel și nu poate confirma funcționarea end-to-end în contul tău.
