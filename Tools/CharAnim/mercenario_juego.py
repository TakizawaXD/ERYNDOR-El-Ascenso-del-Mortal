"""El Mercenario del jugador (2026-12-27): el soldado del juego (HeroSoldier) pixel a pixel, con su armadura de acero y su tamano, y encima
lo que lo hace mercenario: pelo revuelto, panuelo y bufanda rojos, barba de dias y jubon de cuero en vez del rojo del reino.
  python mercenario_juego.py  -> Tools/CharAnim/figuras/HeroMercenary/ + Resources/Skins/HeroMercenary.bytes + _map.txt
(mercenario.py pinta igual la variante de cuero, sin acero: su salida se llama HeroMercenary y hay que copiarla como HeroMercenaryLeather)"""
import os
import mercenario as m
m.OUT = os.path.join(m.HERE, 'figuras', 'HeroMercenary')
m.INK.update({'g': '8a99a3'})
m.HEAD = [r.split() for r in """
. . . . . . . # . # . . . . .
. . . . . . # h # h # # . . .
. . . . . # H h h H h h # . .
. . . . # H h H H h H H H # .
. . . . # H H H h H H h H # .
. . . . # R q q R R R R R # .
. . = = # r R R R R R R r # .
. = = = R r H S b b S S # . .
= = = = # R H = = = = = # . .
= = = = # r # = = = = = # . .
. = = = = = # B B S S B # . .
. . = = = = # R q R R R # # .
. . . = = = = r R R r = = = .""".strip('\n').split('\n')]
m.BODY = {'672020': '4a3020', '8f3838': '7a5232', '431a0b': '33201a', '946835': 'c08a34', 'b78c61': 'e8c060'}      # el acero se queda como esta
if __name__ == '__main__': m.main()
