# Novex Projects — private source / single-EXE distribution

## Distribution goal
Customers receive only `NovexProjects.exe` from GitHub Releases. The source repository must remain **Private**. Vercel serves only the public admin page, manifest and verification API; do not make the repository public.

The WPF application is published as a self-contained, compressed, single-file Windows x64 executable. It does not need sidecar JSON, DLL or runtime files.

## 1. Supabase setup
1. Create/use your Supabase project.
2. In SQL Editor, run `database/setup.sql`.
3. Create an administrator in Authentication → Users.
4. Copy that user's UUID and run:
   `insert into public.novex_admins(user_id) values ('YOUR-AUTH-USER-UUID');`
5. Keep RLS enabled. The license table is accessible only to authenticated users approved in `novex_admins`; public clients can only call `novex_check_license`.

## 2. Vercel setup
1. Import this **private** GitHub repository into Vercel.
2. Add environment variables in Vercel Project Settings → Environment Variables:
   - `SUPABASE_URL` = your Supabase project URL
   - `SUPABASE_ANON_KEY` = your Supabase publishable/anon key (never the service-role key)
3. Deploy.
4. Admin page: `https://YOUR-PROJECT.vercel.app/admin/`
5. Public manifest: `https://YOUR-PROJECT.vercel.app/manifest.json`
6. API: `https://YOUR-PROJECT.vercel.app/api/license/verify`

The admin page authenticates with Supabase Auth and uses the SQL RLS policies. It does not need a service-role key. Use the same Supabase URL and publishable/anon key in the admin login form.

## 3. Configure and publish the EXE
1. In GitHub → Settings → Secrets and variables → Actions → Variables, create `VERCEL_URL` with the full deployment URL, e.g. `https://novex-projects.vercel.app`.
2. Push a version tag, e.g. `git tag v1.0.0` then `git push origin v1.0.0`.
3. GitHub Actions builds the WPF app on Windows and creates a Release containing **only `NovexProjects.exe`**.
4. Give customers the direct GitHub Release asset link, not repository access.

For a local build on Windows:
```powershell
./scripts/Set-Endpoints.ps1 -VercelUrl "https://YOUR-PROJECT.vercel.app"
dotnet publish src/NovexProjects/NovexProjects.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```
The output to distribute is `publish/NovexProjects.exe` only.

## 4. Update manifest
Edit `public/manifest.json` to point to your hosted application ZIP, executable name and SHA-256. The launcher downloads that application package after license activation. Host the package separately; do not add it to the customer's launcher download.

## Security notes
- Keep the GitHub repository Private if customers must not see the source code. A public GitHub repository exposes source regardless of which Release asset you link.
- Never put Supabase service-role keys, RSA private keys, passwords or admin credentials in GitHub or the EXE.
- The Supabase publishable/anon key is designed for client use; access control must come from RLS and the restricted RPC grants.
- The verification API is a proxy, not a way to hide a public key. It checks active status and expiry in Supabase on every activation/start.
- A single-file EXE is not tamper-proof; users can still inspect or reverse engineer a desktop binary. Online license checks can also be patched by a determined attacker.
- This project needs your actual Vercel URL and Supabase project settings before the executable can be built and tested end-to-end.
