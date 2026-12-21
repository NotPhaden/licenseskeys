-- Novex Projects: per-application licensing, device activation and public catalog.
create table if not exists public.novex_admins (user_id uuid primary key references auth.users(id) on delete cascade);
alter table public.novex_admins enable row level security;
revoke all on public.novex_admins from anon, authenticated;
create or replace function public.novex_is_admin() returns boolean language sql stable security definer set search_path = '' as $$ select exists(select 1 from public.novex_admins where user_id = auth.uid()); $$;
revoke all on function public.novex_is_admin() from public;
grant execute on function public.novex_is_admin() to authenticated;

create table if not exists public.novex_apps (
 id uuid primary key default gen_random_uuid(), slug text not null unique check (slug ~ '^[a-z0-9][a-z0-9-]{1,63}$'),
 name text not null check (length(name) between 1 and 120), description text not null default '', version text not null default '1.0.0',
 installer_url text not null, executable text not null, sha256 text not null default '', icon_url text not null default '',
 category text not null default 'Aplicații', published boolean not null default true,
 created_at timestamptz not null default now(), updated_at timestamptz not null default now()
);
-- Upgrade older installations created before package metadata was added.
alter table public.novex_apps add column if not exists description text not null default '';
alter table public.novex_apps add column if not exists version text not null default '1.0.0';
alter table public.novex_apps add column if not exists installer_url text not null default '';
alter table public.novex_apps add column if not exists executable text not null default '';
alter table public.novex_apps add column if not exists sha256 text not null default '';
alter table public.novex_apps add column if not exists icon_url text not null default '';
alter table public.novex_apps add column if not exists category text not null default 'Aplicații';
alter table public.novex_apps add column if not exists published boolean not null default true;
alter table public.novex_apps add column if not exists updated_at timestamptz not null default now();
alter table public.novex_apps enable row level security;
drop policy if exists novex_apps_admin on public.novex_apps;
create policy novex_apps_admin on public.novex_apps for all to authenticated using (public.novex_is_admin()) with check (public.novex_is_admin());
grant select,insert,update,delete on public.novex_apps to authenticated;
revoke all on public.novex_apps from anon;
grant select on public.novex_apps to service_role;

create table if not exists public.novex_licenses (
 id uuid primary key default gen_random_uuid(),
 license_key text not null unique default (upper(replace(gen_random_uuid()::text,'-','')) || '-' || upper(replace(gen_random_uuid()::text,'-',''))),
 customer text not null check (length(customer) between 1 and 200), application_id uuid references public.novex_apps(id) on delete cascade,
 active boolean not null default true, expires_at timestamptz not null, max_devices integer not null default 1 check (max_devices between 1 and 20),
 created_at timestamptz not null default now()
);
alter table public.novex_licenses add column if not exists application_id uuid references public.novex_apps(id) on delete cascade;
alter table public.novex_licenses add column if not exists max_devices integer not null default 1 check (max_devices between 1 and 20);
alter table public.novex_licenses enable row level security;
drop policy if exists novex_admin_only on public.novex_licenses;
create policy novex_admin_only on public.novex_licenses for all to authenticated using (public.novex_is_admin()) with check (public.novex_is_admin());
grant select,insert,update,delete on public.novex_licenses to authenticated;
revoke all on public.novex_licenses from anon;

create table if not exists public.novex_devices (
 id uuid primary key default gen_random_uuid(), license_id uuid not null references public.novex_licenses(id) on delete cascade,
 device_id text not null check (length(device_id) between 16 and 128), device_name text not null default '',
 first_seen timestamptz not null default now(), last_seen timestamptz not null default now(), revoked boolean not null default false,
 unique(license_id,device_id)
);
alter table public.novex_devices enable row level security;
drop policy if exists novex_devices_admin on public.novex_devices;
create policy novex_devices_admin on public.novex_devices for all to authenticated using (public.novex_is_admin()) with check (public.novex_is_admin());
grant select,update,delete on public.novex_devices to authenticated;
revoke all on public.novex_devices from anon;

create or replace function public.novex_public_catalog() returns jsonb language sql stable security definer set search_path = '' as $$
 select coalesce(jsonb_agg(jsonb_build_object('id',id,'slug',slug,'name',name,'description',description,'version',version,'executable',executable,'sha256',sha256,'icon_url',icon_url,'category',category) order by category,name),'[]'::jsonb) from public.novex_apps where published=true;
$$;
revoke all on function public.novex_public_catalog() from public;
grant execute on function public.novex_public_catalog() to anon,authenticated;

create or replace function public.novex_verify_app_license(p_key text,p_app_id uuid,p_device_id text,p_device_name text default '') returns jsonb language plpgsql security definer set search_path = '' as $$
declare lic public.novex_licenses%rowtype; dev public.novex_devices%rowtype; active_count integer;
begin
 if coalesce(length(trim(p_key)),0)=0 or coalesce(length(p_device_id),0)<16 then return jsonb_build_object('valid',false,'reason','invalid_request'); end if;
 select * into lic from public.novex_licenses where license_key=trim(p_key) and application_id=p_app_id for update;
 if not found then return jsonb_build_object('valid',false,'reason','not_found'); end if;
 if not lic.active then return jsonb_build_object('valid',false,'reason','disabled'); end if;
 if lic.expires_at<=now() then return jsonb_build_object('valid',false,'reason','expired'); end if;
 select * into dev from public.novex_devices where license_id=lic.id and device_id=p_device_id;
 if found and dev.revoked then return jsonb_build_object('valid',false,'reason','device_revoked'); end if;
 if not found then
  select count(*) into active_count from public.novex_devices where license_id=lic.id and not revoked;
  if active_count>=lic.max_devices then return jsonb_build_object('valid',false,'reason','device_limit'); end if;
  insert into public.novex_devices(license_id,device_id,device_name) values(lic.id,p_device_id,left(coalesce(p_device_name,''),160));
 else update public.novex_devices set last_seen=now(),device_name=left(coalesce(nullif(p_device_name,''),device_name),160) where id=dev.id; end if;
 return jsonb_build_object('valid',true,'expires_at',lic.expires_at,'application_id',lic.application_id);
end; $$;
revoke all on function public.novex_verify_app_license(text,uuid,text,text) from public;
grant execute on function public.novex_verify_app_license(text,uuid,text,text) to anon,authenticated;


-- Licență unică obligatorie pentru launcherul Novex Projects.
-- Licențele cu application_id NULL sunt licențe globale de launcher.
-- Păstrează licențele vechi per aplicație; nu le modifică.

create or replace function public.novex_verify_launcher_license(
  p_key text,
  p_device_id text,
  p_device_name text default ''
) returns jsonb
language plpgsql
security definer
set search_path = ''
as $$
declare
  lic public.novex_licenses%rowtype;
  dev public.novex_devices%rowtype;
  active_count integer;
begin
  if coalesce(length(trim(p_key)), 0) = 0 or coalesce(length(p_device_id), 0) < 16 then
    return jsonb_build_object('valid', false, 'reason', 'invalid_request');
  end if;

  select * into lic
  from public.novex_licenses
  where license_key = trim(p_key) and application_id is null
  for update;

  if not found then return jsonb_build_object('valid', false, 'reason', 'not_found'); end if;
  if not lic.active then return jsonb_build_object('valid', false, 'reason', 'disabled'); end if;
  if lic.expires_at <= now() then return jsonb_build_object('valid', false, 'reason', 'expired'); end if;

  select * into dev from public.novex_devices
  where license_id = lic.id and device_id = p_device_id;

  if found and dev.revoked then
    return jsonb_build_object('valid', false, 'reason', 'device_revoked');
  end if;

  if not found then
    select count(*) into active_count from public.novex_devices
    where license_id = lic.id and not revoked;
    if active_count >= lic.max_devices then
      return jsonb_build_object('valid', false, 'reason', 'device_limit');
    end if;
    insert into public.novex_devices(license_id, device_id, device_name)
    values (lic.id, p_device_id, left(coalesce(p_device_name, ''), 160));
  else
    update public.novex_devices
    set last_seen = now(), device_name = left(coalesce(nullif(p_device_name, ''), device_name), 160)
    where id = dev.id;
  end if;

  return jsonb_build_object('valid', true, 'expires_at', lic.expires_at, 'license_type', 'launcher');
end;
$$;

revoke all on function public.novex_verify_launcher_license(text, text, text) from public;
grant execute on function public.novex_verify_launcher_license(text, text, text) to anon, authenticated;


-- Private installer storage. Admin uploads are allowed; public reads are not.
insert into storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
values ('novex-installers','novex-installers',false,2147483648,array['application/zip','application/x-zip-compressed','application/octet-stream'])
on conflict (id) do update set public=false, file_size_limit=2147483648;
drop policy if exists novex_installer_admin_select on storage.objects;
create policy novex_installer_admin_select on storage.objects for select to authenticated
 using (bucket_id='novex-installers' and public.novex_is_admin());
drop policy if exists novex_installer_admin_insert on storage.objects;
create policy novex_installer_admin_insert on storage.objects for insert to authenticated
 with check (bucket_id='novex-installers' and public.novex_is_admin());
drop policy if exists novex_installer_admin_update on storage.objects;
create policy novex_installer_admin_update on storage.objects for update to authenticated
 using (bucket_id='novex-installers' and public.novex_is_admin()) with check (bucket_id='novex-installers' and public.novex_is_admin());
drop policy if exists novex_installer_admin_delete on storage.objects;
create policy novex_installer_admin_delete on storage.objects for delete to authenticated
 using (bucket_id='novex-installers' and public.novex_is_admin());

-- Public launcher changelog / updates managed from the admin panel.
create table if not exists public.novex_updates (
 id uuid primary key default gen_random_uuid(),
 title text not null check (length(title) between 1 and 160),
 version text not null default '1.0.0',
 kind text not null default 'Update',
 body text not null,
 published boolean not null default false,
 published_at timestamptz not null default now(),
 created_at timestamptz not null default now()
);
alter table public.novex_updates enable row level security;
drop policy if exists novex_updates_admin on public.novex_updates;
create policy novex_updates_admin on public.novex_updates for all to authenticated
 using (public.novex_is_admin()) with check (public.novex_is_admin());
grant select,insert,update,delete on public.novex_updates to authenticated;
revoke all on public.novex_updates from anon;

create or replace function public.novex_public_catalog() returns jsonb language sql stable security definer set search_path = '' as $$
 select jsonb_build_object(
  'applications', coalesce((select jsonb_agg(jsonb_build_object('id',id,'slug',slug,'name',name,'description',description,'version',version,'executable',executable,'sha256',sha256,'icon_url',icon_url,'category',category) order by category,name) from public.novex_apps where published=true),'[]'::jsonb),
  'updates', coalesce((select jsonb_agg(jsonb_build_object('id',id,'title',title,'version',version,'kind',kind,'body',body,'published_at',published_at) order by published_at desc) from public.novex_updates where published=true),'[]'::jsonb)
 );
$$;
revoke all on function public.novex_public_catalog() from public;
grant execute on function public.novex_public_catalog() to anon,authenticated;
