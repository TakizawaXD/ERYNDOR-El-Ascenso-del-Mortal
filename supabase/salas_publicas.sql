-- ERYNDOR: salas públicas del cooperativo (2026-12-07)
-- Pegar entero en Supabase > SQL Editor > New query > Run, DESPUÉS de amigos_y_mundos.sql. Se puede ejecutar más de una vez.
--
-- Un mundo abierto puede ser público (aparece en «Salas abiertas» y cualquiera entra) o solo con código (como antes).
-- Hasta 8 aventureros por mundo. list_public_worlds() devuelve los públicos con señal en los últimos 90 segundos;
-- solo esos muestran su código, porque su dueño eligió que cualquiera pudiera entrar.

alter table public.worlds add column if not exists is_public boolean not null default false;

alter table public.worlds drop constraint if exists worlds_players_check;
alter table public.worlds drop constraint if exists worlds_max_players_check;
alter table public.worlds add constraint worlds_players_check check (players between 0 and 8);
alter table public.worlds add constraint worlds_max_players_check check (max_players between 1 and 8);
alter table public.worlds alter column max_players set default 8;

-- cada latido (upsert) renueva la hora, para saber qué mundos siguen vivos
create or replace function public.worlds_touch()
returns trigger language plpgsql set search_path = '' as $$
begin
  new.updated_at := now();
  return new;
end $$;
drop trigger if exists worlds_touch on public.worlds;
create trigger worlds_touch before insert or update on public.worlds
  for each row execute function public.worlds_touch();

create or replace function public.find_world(p_code text)
returns table (host_name text, hero text, class_id text, level int, place text, players int, max_players int, online boolean)
language sql security definer set search_path = '' stable as $$
  select p.username, coalesce(w.hero, ''), coalesce(w.class_id, ''), coalesce(w.level, 0), coalesce(w.place, ''),
         coalesce(w.players, 0), coalesce(w.max_players, 8),
         coalesce(w.open and w.updated_at > now() - interval '90 seconds', false)
  from public.profiles p
  left join public.worlds w on w.host_id = p.id
  where p.friend_code = upper(replace(trim(p_code), ' ', ''))
    and p.id <> (select auth.uid());
$$;
revoke all on function public.find_world(text) from public;
grant execute on function public.find_world(text) to authenticated;

-- Las salas públicas vivas (sin la tuya), primero las que tienen sitio y más gente.
create or replace function public.list_public_worlds()
returns table (code text, host_name text, hero text, class_id text, level int, place text, players int, max_players int)
language sql security definer set search_path = '' stable as $$
  select p.friend_code, p.username, w.hero, w.class_id, w.level, w.place, w.players, w.max_players
  from public.worlds w
  join public.profiles p on p.id = w.host_id
  where w.open and w.is_public
    and w.updated_at > now() - interval '90 seconds'
    and w.host_id <> (select auth.uid())
  order by (w.players < w.max_players) desc, w.players desc, w.updated_at desc
  limit 30;
$$;
revoke all on function public.list_public_worlds() from public;
grant execute on function public.list_public_worlds() to authenticated;
