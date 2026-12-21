-- Novex Projects: diagnostic checks (read-only)
-- Run in Supabase SQL Editor. This script does not change or delete data.

-- 1) Confirm applications exist and are published.
select id, name, slug, published, installer_url, executable, version
from public.novex_apps
order by created_at desc;

-- 2) Confirm the public catalog RPC returns published applications.
select public.novex_public_catalog() as catalog;

-- 3) Confirm the admin account is registered (replace the email filter if needed).
select a.user_id, u.email
from public.novex_admins a
join auth.users u on u.id = a.user_id
order by u.email;

-- 4) Confirm the required API functions exist.
select n.nspname as schema_name, p.proname as function_name
from pg_proc p
join pg_namespace n on n.oid = p.pronamespace
where n.nspname = 'public'
  and p.proname in ('novex_public_catalog', 'novex_verify_app_license', 'novex_is_admin')
order by p.proname;
