-- Run in Supabase SQL Editor. Replace the UUID below with your Auth user's ID.
create table if not exists public.novex_admins (user_id uuid primary key references auth.users(id) on delete cascade);
alter table public.novex_admins enable row level security;
revoke all on public.novex_admins from anon, authenticated;
create or replace function public.novex_is_admin() returns boolean language sql stable security definer set search_path = '' as $$
 select exists(select 1 from public.novex_admins where user_id = auth.uid());
$$;
revoke all on function public.novex_is_admin() from public;
grant execute on function public.novex_is_admin() to authenticated;
create table if not exists public.novex_licenses (
 id uuid primary key default gen_random_uuid(),
 license_key text not null unique default (gen_random_uuid()::text || '-' || gen_random_uuid()::text),
 customer text not null check (length(customer) between 1 and 200),
 active boolean not null default true,
 expires_at timestamptz not null,
 created_at timestamptz not null default now()
);
alter table public.novex_licenses enable row level security;
revoke all on public.novex_licenses from anon, authenticated;
grant select, insert, update, delete on public.novex_licenses to authenticated;
drop policy if exists novex_admin_only on public.novex_licenses;
create policy novex_admin_only on public.novex_licenses for all to authenticated using (public.novex_is_admin()) with check (public.novex_is_admin());
create or replace function public.novex_check_license(p_key text) returns boolean language sql stable security definer set search_path = '' as $$
 select exists(select 1 from public.novex_licenses where license_key = p_key and active and expires_at > now());
$$;
revoke all on function public.novex_check_license(text) from public;
grant execute on function public.novex_check_license(text) to anon, authenticated;
-- After creating your admin user in Authentication > Users, run separately:
-- insert into public.novex_admins(user_id) values ('YOUR-AUTH-USER-UUID');
