-- ERYNDOR: cuentas de jugador y partidas en la nube (2026-12-04)
-- Pegar entero en Supabase > SQL Editor > New query > Run. Se puede ejecutar más de una vez.

-- ------------------------------------------------------------------ perfiles
-- Un perfil por cuenta: el nombre de aventurero que ven los demás en las salas.
create table if not exists public.profiles (
  id          uuid primary key references auth.users (id) on delete cascade,
  username    text not null unique check (username ~ '^[A-Za-z0-9_ÁÉÍÓÚáéíóúÑñ]{3,16}$'),
  created_at  timestamptz not null default now()
);
alter table public.profiles enable row level security;

drop policy if exists "perfiles visibles" on public.profiles;
create policy "perfiles visibles" on public.profiles for select to authenticated using (true);
drop policy if exists "cada uno cambia su perfil" on public.profiles;
create policy "cada uno cambia su perfil" on public.profiles for update to authenticated
  using ((select auth.uid()) = id) with check ((select auth.uid()) = id);

-- Al registrarse se crea el perfil con el nombre elegido en la web (metadata "username").
create or replace function public.handle_new_user()
returns trigger language plpgsql security definer set search_path = '' as $$
declare
  -- solo letras, números y _ ; entre 3 y 16 (si no vale, "Aventurero")
  v_wanted text := left(regexp_replace(coalesce(new.raw_user_meta_data ->> 'username', ''), '[^A-Za-z0-9_ÁÉÍÓÚáéíóúÑñ]', '', 'g'), 16);
  v_name   text;
  v_n      int  := 1;
begin
  if length(v_wanted) < 3 then v_wanted := 'Aventurero'; end if;
  v_name := v_wanted;
  while exists (select 1 from public.profiles p where lower(p.username) = lower(v_name)) loop
    v_n := v_n + 1;
    v_name := left(v_wanted, 13) || v_n::text;
  end loop;
  insert into public.profiles (id, username) values (new.id, v_name);
  return new;
end $$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created after insert on auth.users
  for each row execute function public.handle_new_user();

-- ¿Está libre este nombre? (la web lo comprueba antes de registrar)
create or replace function public.username_available(p_name text)
returns boolean language sql security definer set search_path = '' stable as $$
  select not exists (select 1 from public.profiles p where lower(p.username) = lower(trim(p_name)));
$$;
revoke all on function public.username_available(text) from public;
grant execute on function public.username_available(text) to anon, authenticated;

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
grant select, update on public.profiles to authenticated;
