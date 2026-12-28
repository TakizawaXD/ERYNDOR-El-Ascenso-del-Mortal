# servidor de mentira con el protocolo de Supabase Realtime (solo 127.0.0.1): reenvia a los demas de la sala. python relevo.py [segundos]
import asyncio,base64,hashlib,json,struct,sys
rooms={}
async def rd(r):
    data=b''
    while True:
        a,b=await r.readexactly(2); L=b&127
        if L==126: L=struct.unpack('>H',await r.readexactly(2))[0]
        elif L==127: L=struct.unpack('>Q',await r.readexactly(8))[0]
        m=await r.readexactly(4) if b&128 else b'\0'*4; d=bytearray(await r.readexactly(L))
        for i in range(L): d[i]^=m[i&3]
        op=a&15
        if op==8: return None
        if op in(9,10): continue
        data+=d
        if a&128: return data.decode()
def wr(w,o):
    b=json.dumps(o).encode(); L=len(b); w.write(bytes([0x81])+(bytes([L]) if L<126 else b'\x7e'+struct.pack('>H',L) if L<65536 else b'\x7f'+struct.pack('>Q',L))+b)
async def cli(r,w):
    try: h=(await r.readuntil(b'\r\n\r\n')).decode()
    except asyncio.IncompleteReadError: return w.close()   # solo miraban si estaba encendido
    k=[l.split(':',1)[1].strip() for l in h.split('\r\n') if l.lower().startswith('sec-websocket-key')][0]
    w.write(('HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: '+base64.b64encode(hashlib.sha1((k+'258EAFA5-E914-47DA-95CA-C5AB0DC85B11').encode()).digest()).decode()+'\r\n\r\n').encode())
    mine=set()
    try:
        while True:
            s=await rd(r)
            if s is None: break
            m=json.loads(s); t=m['topic']; e=m['event']
            if e=='phx_join': assert m['payload']['config']['broadcast']['self'] is False; rooms.setdefault(t,set()).add(w); mine.add(t); wr(w,dict(topic=t,event='phx_reply',ref=m['ref'],payload=dict(status='ok',response=dict(postgres_changes=[])))); wr(w,dict(topic=t,event='presence_state',ref=None,payload={}))
            elif e=='heartbeat': wr(w,dict(topic=t,event='phx_reply',ref=m['ref'],payload=dict(status='ok',response={})))
            elif e=='broadcast':
                for o in rooms.get(t,()):
                    if o is not w: wr(o,dict(topic=t,event='broadcast',ref=None,payload=m['payload']))
            await w.drain()
    except (asyncio.IncompleteReadError,ConnectionError): pass
    for t in mine: rooms[t].discard(w)
    w.close()
async def main():
    s=await asyncio.start_server(cli,'127.0.0.1',47811); print('listo',flush=True); await asyncio.sleep(float(sys.argv[1]) if len(sys.argv)>1 else 900); s.close()
asyncio.run(main())
