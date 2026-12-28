"""Todos los jefes del juego para la pagina de perfil: una sola imagen con su primer cuadro de reposo y la lista con su marca, nombre y lugar.
   python -X utf8 Tools/Web/jefes.py <carpeta Characters>   ->  web/assets/img/jefes.webp  y  web/assets/data/jefes.json"""
import sys, glob, json, os
from PIL import Image
C = sys.argv[1]; WEB = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'web')
# marca en la partida, sprite, nombre, lugar, tinte que le pone el juego
G = [('Los grandes jefes de la Tierra', [
  ('boss_I', 'Invocador', 'El Invocador', 'Catacumba de los Condenados'), ('boss_K', 'BossOrcWarlord', 'Gorgrak el Caudillo', 'Fosos de Guerra Orcos'),
  ('boss_F', 'BossFrostColossus', 'Coloso de Escarcha', 'Cripta de Escarcha'), ('boss_Q', 'BossBloodMother', 'La Madre de Sangre', 'Cripta Carmesí')]),
 ('Los liches', [
  ('boss_R', 'LichSoul', 'El Rey Sepultado', 'Catacumbas del Rey Olvidado'), ('boss_L1', 'LichFrost', 'El Lich de Escarcha', 'Caverna de Hielo Eterno'), ('boss_L2', 'LichEmber', 'El Lich de Brasas', 'Grieta de Magma'),
  ('boss_L3', 'LichBlood', 'El Lich de Sangre', 'Tumbas bajo la Arena'), ('caza:LichPlague', 'LichPlague', 'El Lich Pestilente', 'Vuelve a levantarse bajo tierra')]),
 ('Las cuevas', [
  ('boss_C1', 'JefeFenrak', 'Fenrak, el Alfa de la Guarida', 'Guarida de los Lobos'), ('boss_C2', 'JefeGrommash', 'Grommash, Capataz de las Minas', 'Minas Abandonadas'), ('boss_C3', 'JefeCentinela', 'El Centinela del Lago', 'Gruta del Lago Sagrado'),
  ('boss_C4', 'JefeSenescal', 'El Senescal Caído de Valtherion', 'Cripta Real de Valtherion'), ('boss_C5', 'JefeMinoEscarcha', 'El Minotauro de Escarcha', 'Caverna de Hielo Eterno'), ('boss_C6', 'JefeAsterionTumbas', 'Asterión, Señor de las Tumbas', 'Tumbas bajo la Arena'),
  ('boss_C7', 'JefeCorazonMagma', 'El Corazón de Magma', 'Grieta de Magma'), ('boss_C8', 'JefeMorgra', 'Morgra, Reina de los Corsarios', 'Cueva de los Corsarios')]),
 ('Los diez castillos', [
  ('boss_K0', 'BossOrcWarlord', 'Gormak, Señor de Rocagrís', 'Castillo de Rocagrís'), ('boss_K1', 'JefeReyLobo', 'El Rey Lobo de Eldoria', 'Fortaleza de las Raíces'), ('boss_K2', 'LichSoul', 'El Guardián Primordial', 'Bastión de los Primordiales'),
  ('boss_K3', 'LichBlood', 'El Señor de la Sangre Eterna', 'Castillo de la Noche Eterna'), ('boss_K4', 'EspectroFatuo', 'El Espectro Fatuo, Azote de Valgrimm', 'La Cripta del Espectro Fatuo'), ('boss_K5', 'JefeAsterionEterno', 'Asterión el Eterno', 'Alcázar de las Arenas'),
  ('boss_K6', 'JefeInfernal', 'El Infernal de Drakmor', 'Fortaleza de Ceniza'), ('boss_K7', 'JefeDemonioTorre', 'El Señor Demonio de la Torre', 'Torre Negra del Brujo'), ('boss_K8', 'JefeReyCaido', 'El Rey Caído de Valtherion', 'Castillo Real Maldito'),
  ('boss_K9', 'LichFrost', 'El Almirante Ahogado', 'Fortaleza de los Ahogados')]),
 ('Las Tierras del Sur', [
  ('boss_S_Castle_Ytzal', 'JefeItzama', 'Itzamá, el Sacerdote Jaguar', 'Templo-Fortaleza de Ytzal'), ('boss_S_Castle_Obsidiana', 'JefeArconte', 'El Arconte de Obsidiana', 'Ciudadela de Obsidiana'),
  ('boss_S_Castle_Brumagris', 'JefeDamaBruma', 'La Dama de Brumagris', 'Castillo de Brumagris'), ('boss_S_Castle_Coral', 'BossOrcWarlord', 'El Leviatán del Coral', 'Fortaleza del Coral Hundido', (.65, 1, .95)),
  ('boss_S_Cave_Raices', 'JefeUrsula', 'Úrsula, la Loba de las Raíces', 'Raíces del Árbol Madre'), ('boss_S_Cave_Micelial', 'JefeMicelia', 'Micelia, la Espora Reina', 'Gruta Micelial'),
  ('boss_S_Cave_Rocaroja', 'JefeKragg', 'Kragg, Capataz de Rocaroja', 'Minas Profundas de Rocaroja'), ('boss_S_Crypt_Bruma', 'JefeReyBruma', 'El Rey de Bruma', 'Cripta de los Reyes de Bruma'),
  ('boss_S_Cave_Mareas', 'JefeEscamas', 'Escamas, Capitán de las Mareas', 'Cueva de las Mareas'), ('boss_S_Cave_Escarabajo', 'JefeReinaEscarabajo', 'La Reina Escarabajo', 'Nido de la Reina Escarabajo')]),
 ('El Infierno', [
  ('boss_H_K', 'HellDragon', 'Ignarath, el Dragón del Volcán', 'Monte Ignarath'), ('boss_H_E', 'HellTitan', 'El Titán de Magma', 'Ríos de Fuego'), ('boss_H_M', 'HellGeneral', 'El General Caído', 'Campo de la Última Guerra'),
  ('boss_HX', 'DemonAsh', 'El Gólem del Horno', 'La Forja del Abismo'), ('boss_HY', 'JefeArchibrujo', 'El Archibrujo', 'Las Cámaras del Brujo'), ('boss_HZ', 'JefeMinoAbismo', 'El Minotauro del Abismo', 'El Laberinto del Minotauro'),
  ('boss_HU', 'JefeGuardiana', 'La Guardiana de los Libros', 'La Biblioteca Prohibida'), ('boss_HV', 'JefeCarcelero', 'El Carcelero de Almas', 'Las Catacumbas del Silencio'), ('boss_HW', 'JefeCapatazMagma', 'El Capataz de Magma', 'La Mina del Azufre'),
  ('boss_HQ', 'Invocador', 'El Primer Invocador', 'La Cámara del Primer Pacto', (1, .78, .5)), ('boss_D', 'HellDevil', 'El Diablo', 'El trono del Infierno')]),
 ('El Vacío', [
  ('boss_V_B', 'VacioArbol', 'El Árbol que Recuerda', 'Bosque de las Sombras Eternas'), ('boss_V_A', 'VacioEco', 'La que Repite', 'Abismo de los Ecos'), ('boss_V_C', 'VacioSepulturero', 'El Sepulturero de Mundos', 'Cementerio de Mundos'),
  ('boss_V_F', 'VacioCarcelero', 'El Carcelero del Olvido', 'Fortaleza del Olvido'), ('boss_V_M', 'VacioLeviatan', 'El Leviatán sin Orilla', 'Mar de Oscuridad'), ('boss_V_N', 'VacioNadie', 'Nadie', 'Núcleo del Vacío')])]
pics, where = [], {}; out = []
for title, L in G:
    row = []
    for flag, art, name, place, *t in L:
        key = (art, t[0] if t else None)
        if key not in where:
            im = Image.open(glob.glob(f'{C}/{art}/Idle/{art}_Idle_Right.png')[0]).convert('RGBA'); c = json.load(open(f'{C}/{art}/{art}_animations.json', encoding='utf8')).get('cell') or im.height; f = im.crop((0, 0, c, c)); f = f.crop(f.getbbox())   # las hojas grandes van en varias filas
            if t: r, g, b, a = f.split(); f = Image.merge('RGBA', [c.point(lambda v, k=k: int(v * k)) for c, k in zip((r, g, b), t[0])] + [a])
            where[key] = len(pics); pics.append(f)
        row.append([flag, name, place, where[key]])
    out.append([title, row])
W, x, y, h, at = 1000, 0, 0, 0, {}
for i in sorted(range(len(pics)), key=lambda i: -pics[i].height):
    p = pics[i]
    if x + p.width > W: x, y, h = 0, y + h + 1, 0
    at[i] = (x, y, p.width, p.height); x += p.width + 1; h = max(h, p.height)
S = Image.new('RGBA', (W, y + h))
for i, p in enumerate(pics): S.paste(p, at[i][:2])
S.save(f'{WEB}/assets/img/jefes.webp', lossless=True, method=6)
json.dump(dict(size=S.size, pics=[at[i] for i in range(len(pics))], groups=out), open(f'{WEB}/assets/data/jefes.json', 'w', encoding='utf8'), ensure_ascii=False, separators=(',', ':'))
print(sum(len(r) for _, r in out), 'jefes', len(pics), 'dibujos', S.size, os.path.getsize(f'{WEB}/assets/img/jefes.webp') >> 10, 'KB')
