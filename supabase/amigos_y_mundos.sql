-- ERYNDOR: código de amigo e «Invitar a tu mundo» (2026-12-05)
-- Pegar entero en Supabase > SQL Editor > New query > Run, DESPUÉS de cuentas_y_partidas.sql. Se puede ejecutar más de una vez.
--
-- Cada cuenta tiene un código de amigo (p. ej. K7QX-29). Quien abre su mundo publica una fila en «worlds» y la
-- mantiene viva mientras juega; sus amigos escriben el código en el juego y find_world() les dice si pueden entrar.
-- Nadie puede listar códigos ni mundos ajenos: solo se encuentra un mundo sabiendo su código exacto.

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

-- el código no se puede leer de otros perfiles (solo nombre); cada uno pide el suyo con my_friend_code()
revoke select on public.profiles from authenticated;
grant select (id, username, created_at) on public.profiles to authenticated;
revoke update on public.profiles from authenticated;
grant update (username) on public.profiles to authenticated;

create or replace function public.my_friend_code()
returns text language sql security definer set search_path = '' stable as $$
  select p.friend_code from public.profiles p where p.id = (select auth.uid());
$$;
revoke all on function public.my_friend_code() from public;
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

-- Buscar el mundo de un amigo por su código. online = abierto y con señal en los últimos 90 segundos.
create or replace function public.find_world(p_code text)
returns table (host_name text, hero text, class_id text, level int, place text, players int, max_players int, online boolean)
language sql security definer set search_path = '' stable as $$
  select p.username, coalesce(w.hero, ''), coalesce(w.class_id, ''), coalesce(w.level, 0), coalesce(w.place, ''),
         coalesce(w.players, 0), coalesce(w.max_players, 5),
         coalesce(w.open and w.updated_at > now() - interval '90 seconds', false)
  from public.profiles p
  left join public.worlds w on w.host_id = p.id
  where p.friend_code = upper(replace(trim(p_code), ' ', ''))
    and p.id <> (select auth.uid());
$$;
revoke all on function public.find_world(text) from public;
grant execute on function public.find_world(text) to authenticated;
