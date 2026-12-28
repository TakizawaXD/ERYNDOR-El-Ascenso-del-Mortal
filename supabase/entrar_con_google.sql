-- ERYNDOR: entrar con Google (2026-12-26)
-- Pegar entero en Supabase > SQL Editor > New query > Run. Se puede ejecutar más de una vez.
--
-- Quien se registra con Google recibe un nombre provisional («heroe_1a2b3c4d»). Con esta función elige el suyo, una sola vez:
-- en cuanto deja de ser el provisional ya no se puede cambiar desde aquí, para que nadie se haga pasar por otra persona.

create or replace function public.choose_username(p_username text)
returns text language plpgsql security definer set search_path = '' as $$
declare
  me uuid := (select auth.uid());
  mine text;
  wanted text := trim(p_username);
begin
  if me is null then raise exception 'sin sesión'; end if;
  if wanted is null or wanted !~ '^[A-Za-z0-9_]{3,16}$' then raise exception 'nombre no válido'; end if;
  select username::text into mine from public.profiles where user_id = me for update;
  if mine is null then raise exception 'sin perfil'; end if;
  if mine !~ ('^heroe_' || substr(replace(me::text, '-', ''), 1, 5)) then return mine; end if;
  if exists (select 1 from public.profiles where lower(username::text) = lower(wanted) and user_id <> me) then
    raise exception 'nombre ocupado';
  end if;
  update public.profiles set username = wanted where user_id = me;
  return wanted;
end;
$$;
revoke all on function public.choose_username(text) from public, anon;
grant execute on function public.choose_username(text) to authenticated;
