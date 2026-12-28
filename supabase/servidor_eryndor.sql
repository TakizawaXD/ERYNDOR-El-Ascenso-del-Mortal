-- ERYNDOR: todo el servidor del juego en un solo archivo (2026-12-26)
-- Para el proyecto «ERYNDOR» de Supabase (iftkeqcejulgmbdyiyli). Pegar ENTERO en SQL Editor > New query > Run.
-- Sustituye a cuentas_y_partidas, amigos_y_mundos, salas_publicas y juego_en_vivo: aquí no hace falta ninguno de ellos.
-- Solo añade: no borra tablas ni datos de lo que ya hay en el proyecto. Se puede ejecutar más de una vez.

-- ------------------------------------------------------------------ perfiles
-- La tabla ya existe con la columna user_id; el juego y la web la llaman id: es la misma, siempre igual.
alter table public.profiles add column if not exists id uuid generated always as (user_id) stored;
create unique index if not exists profiles_id_key on public.profiles (id);

-- ------------------------------------------------------------------ código de amigo
alter table public.profiles add column if not exists friend_code text;
create unique index if not exists profiles_friend_code_key on public.profiles (friend_code);

-- 6 letras/números sin los que se confunden (0 O 1 I L), con un guion en medio: K7QX-29
create or replace function public.new_friend_code()
returns text language plpgsql volatile set search_path = '' as $$
declare
  v_abc  constant text := 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
  v_code text;
begin
  loop
    v_code := '';
    for i in 1..6 loop
      v_code := v_code || substr(v_abc, 1 + floor(random() * length(v_abc))::int, 1);
    end loop;
    v_code := left(v_code, 4) || '-' || right(v_code, 2);
    exit when not exists (select 1 from public.profiles p where p.friend_code = v_code);
  end loop;
  return v_code;
end $$;

create or replace function public.set_friend_code()
returns trigger language plpgsql set search_path = '' as $$
begin
  if new.friend_code is null then new.friend_code := public.new_friend_code(); end if;
  return new;
end $$;

drop trigger if exists profiles_friend_code on public.profiles;
create trigger profiles_friend_code before insert on public.profiles
  for each row execute function public.set_friend_code();

update public.profiles set friend_code = public.new_friend_code() where friend_code is null;
alter table public.profiles alter column friend_code set not null;

create or replace function public.my_friend_code()
returns text language sql security definer set search_path = '' stable as $$
  select p.friend_code from public.profiles p where p.id = (select auth.uid());
$$;
revoke all on function public.my_friend_code() from public, anon;
grant execute on function public.my_friend_code() to authenticated;

-- ------------------------------------------------------------------ mundos abiertos
create table if not exists public.worlds (
  host_id      uuid primary key default auth.uid() references auth.users (id) on delete cascade,
  hero         text not null default '',
  class_id     text not null default '',
  level        int  not null default 1,
  place        text not null default '',
  players      int  not null default 1 check (players between 0 and 5),
  max_players  int  not null default 5 check (max_players between 1 and 5),
  open         boolean not null default false,
  updated_at   timestamptz not null default now()
);
alter table public.worlds enable row level security;

drop policy if exists "ver mi mundo" on public.worlds;
create policy "ver mi mundo" on public.worlds for select to authenticated using ((select auth.uid()) = host_id);
drop policy if exists "abrir mi mundo" on public.worlds;
create policy "abrir mi mundo" on public.worlds for insert to authenticated with check ((select auth.uid()) = host_id);
drop policy if exists "actualizar mi mundo" on public.worlds;
create policy "actualizar mi mundo" on public.worlds for update to authenticated
  using ((select auth.uid()) = host_id) with check ((select auth.uid()) = host_id);
drop policy if exists "cerrar mi mundo" on public.worlds;
create policy "cerrar mi mundo" on public.worlds for delete to authenticated using ((select auth.uid()) = host_id);
grant select, insert, update, delete on public.worlds to authenticated;

-- ------------------------------------------------------------------ partidas en la nube
-- Las 3 ranuras del juego (0, 1, 2). data = la partida tal cual (JSON); el resto es para mostrarla sin abrirla.
create table if not exists public.cloud_saves (
  user_id     uuid not null default auth.uid() references auth.users (id) on delete cascade,
  slot        smallint not null check (slot between 0 and 2),
  data        text not null check (length(data) < 1000000),
  hero        text not null default '',
  class_id    text not null default '',
  level       int  not null default 1,
  day         int  not null default 1,
  updated_at  timestamptz not null default now(),
  primary key (user_id, slot)
);
alter table public.cloud_saves enable row level security;

drop policy if exists "ver mis partidas" on public.cloud_saves;
create policy "ver mis partidas" on public.cloud_saves for select to authenticated
  using ((select auth.uid()) = user_id);
drop policy if exists "subir mis partidas" on public.cloud_saves;
create policy "subir mis partidas" on public.cloud_saves for insert to authenticated
  with check ((select auth.uid()) = user_id);
drop policy if exists "actualizar mis partidas" on public.cloud_saves;
create policy "actualizar mis partidas" on public.cloud_saves for update to authenticated
  using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);
drop policy if exists "borrar mis partidas" on public.cloud_saves;
create policy "borrar mis partidas" on public.cloud_saves for delete to authenticated
  using ((select auth.uid()) = user_id);

grant select, insert, update, delete on public.cloud_saves to authenticated;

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
  select p.username::text, coalesce(w.hero, ''), coalesce(w.class_id, ''), coalesce(w.level, 0), coalesce(w.place, ''),
         coalesce(w.players, 0), coalesce(w.max_players, 8),
         coalesce(w.open and w.updated_at > now() - interval '90 seconds', false)
  from public.profiles p
  left join public.worlds w on w.host_id = p.id
  where p.friend_code = upper(replace(trim(p_code), ' ', ''))
    and p.id <> (select auth.uid());
$$;
revoke all on function public.find_world(text) from public, anon;
grant execute on function public.find_world(text) to authenticated;

-- Las salas públicas vivas (sin la tuya), primero las que tienen sitio y más gente.
create or replace function public.list_public_worlds()
returns table (code text, host_name text, hero text, class_id text, level int, place text, players int, max_players int)
language sql security definer set search_path = '' stable as $$
  select p.friend_code, p.username::text, w.hero, w.class_id, w.level, w.place, w.players, w.max_players
  from public.worlds w
  join public.profiles p on p.id = w.host_id
  where w.open and w.is_public
    and w.updated_at > now() - interval '90 seconds'
    and w.host_id <> (select auth.uid())
  order by (w.players < w.max_players) desc, w.players desc, w.updated_at desc
  limit 30;
$$;
revoke all on function public.list_public_worlds() from public, anon;
grant execute on function public.list_public_worlds() to authenticated;

-- ------------------------------------------------------------------ juego en vivo (PC y teléfono)
-- Una sala privada por mundo, «mundo:K7QX-29»: entran su dueño y, mientras esté abierto, quien sepa el código.
create or replace function public.can_enter_world_room(p_topic text)
returns boolean language sql security definer set search_path = '' stable as $$
  select exists (
    select 1
    from public.profiles p
    left join public.worlds w on w.host_id = p.id
    where p_topic = 'mundo:' || p.friend_code
      and (p.id = (select auth.uid())
           or coalesce(w.open and w.updated_at > now() - interval '90 seconds', false))
  );
$$;
revoke all on function public.can_enter_world_room(text) from public, anon;
grant execute on function public.can_enter_world_room(text) to authenticated;

drop policy if exists "escuchar la sala de un mundo" on realtime.messages;
create policy "escuchar la sala de un mundo" on realtime.messages for select to authenticated
  using (extension = 'broadcast' and (select public.can_enter_world_room((select realtime.topic()))));

drop policy if exists "hablar en la sala de un mundo" on realtime.messages;
create policy "hablar en la sala de un mundo" on realtime.messages for insert to authenticated
  with check (extension = 'broadcast' and (select public.can_enter_world_room((select realtime.topic()))));

-- Sin sesión iniciada no se toca nada de esto.
revoke all on public.worlds, public.cloud_saves from anon;
notify pgrst, 'reload schema';
