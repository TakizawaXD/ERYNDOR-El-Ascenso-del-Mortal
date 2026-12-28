-- ERYNDOR: juego en vivo entre jugadores, PC y teléfono (2026-12-26)
-- Pegar entero en Supabase > SQL Editor > New query > Run, DESPUÉS de salas_publicas.sql. Se puede ejecutar más de una vez.
--
-- El juego usa Supabase Realtime: una sala privada por mundo, «mundo:K7QX-29». Aquí se dice quién puede entrar en ella:
-- el dueño del mundo, y cualquiera con cuenta que sepa el código mientras el mundo esté abierto (señal en los últimos 90 s).
-- No se guarda nada de lo que pasa en la sala.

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
