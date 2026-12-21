-- Licență unică obligatorie pentru launcherul Novex Projects.
-- Licențele cu application_id NULL sunt licențe globale de launcher.
-- Păstrează licențele vechi per aplicație; nu le modifică.
-- Licențele globale sunt limitate la un singur HWID.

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
    if active_count >= 1 then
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


-- Normalizează licențele globale existente la o singură activare.
update public.novex_licenses
set max_devices = 1
where application_id is null and max_devices <> 1;

-- Elimină activările vechi bazate pe ID-ul aleator al launcherului.
-- La următoarea pornire, fiecare licență globală se va lega de HWID-ul nou.
delete from public.novex_devices d
using public.novex_licenses l
where d.license_id = l.id and l.application_id is null;

-- Impune limita și pentru licențele globale create ulterior din Admin/API.
create or replace function public.novex_force_single_launcher_device()
returns trigger
language plpgsql
set search_path = ''
as $$
begin
  if new.application_id is null then
    new.max_devices := 1;
  end if;
  return new;
end;
$$;

drop trigger if exists novex_single_launcher_device on public.novex_licenses;
create trigger novex_single_launcher_device
before insert or update on public.novex_licenses
for each row execute function public.novex_force_single_launcher_device();
