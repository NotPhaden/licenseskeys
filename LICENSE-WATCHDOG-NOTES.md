# Novex Projects - verificare periodică a licenței

Modificarea din `src/NovexProjects/MainWindow.xaml.cs`:
- reverifică licența globală online la fiecare 60 de secunde;
- la răspuns `valid: false` (expirată, ștearsă, dezactivată, dispozitiv revocat etc.) oprește procesele lansate direct de launcher și închide launcherul;
- la erori temporare de rețea reîncearcă, dar închide aplicațiile protejate după 5 minute fără o verificare online reușită;
- procesul lansat este urmărit și arborele său de procese este oprit prin `Kill(entireProcessTree: true)`.

Important:
- Codul actual pornește aplicația indicată de câmpul `executable` din catalog. În arhiva primită nu există un fișier sau o referință explicită `Spoofer.exe`; de aceea sunt urmărite procesele pornite de launcher, indiferent de numele executabilului.
- Nu am modificat schema Supabase sau funcțiile SQL: endpoint-ul existent `verify-launcher` apelează deja `novex_verify_launcher_license`, care returnează `valid: false` pentru cheie lipsă, dezactivată, expirată sau dispozitiv revocat.
- Compilarea Windows/WPF nu a putut fi verificată în acest mediu. Compilează pe Windows înainte de distribuire.
