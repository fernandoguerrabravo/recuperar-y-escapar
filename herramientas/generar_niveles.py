"""Genera los mapas ASCII de los tres niveles (Assets/Niveles/nivelN.txt) y una vista previa PNG.

Leyenda: # suelo, = plataforma de un sentido, ^ púas, C cristal, P jugador, D puerta,
E enemigo, L lanzador que dispara a la izquierda, p planta, t árbol, s cartel.
Coordenadas: x de izquierda a derecha, y desde abajo (y = 0 es la fila inferior).
"""
import os, sys

ALTO = 15
AQUI = os.path.dirname(os.path.abspath(__file__))
SALIDA = os.path.join(AQUI, "..", "Assets", "Niveles")


class Nivel:
    def __init__(self, ancho):
        self.ancho = ancho
        self.m = [["." for _ in range(ancho)] for _ in range(ALTO)]

    def pon(self, c, x, y):
        self.m[ALTO - 1 - y][x] = c

    def suelo(self, x0, x1, tope):
        for x in range(x0, x1 + 1):
            for y in range(0, tope + 1):
                self.pon("#", x, y)

    def plataforma(self, x0, x1, y):
        for x in range(x0, x1 + 1):
            self.pon("=", x, y)

    def puas(self, x0, x1, y):
        for x in range(x0, x1 + 1):
            self.pon("^", x, y)

    def texto(self):
        return "\n".join("".join(f) for f in self.m) + "\n"


def nivel1():
    n = Nivel(72)
    n.suelo(0, 0, 14); n.suelo(71, 71, 14)
    n.suelo(0, 11, 3); n.pon("P", 3, 4); n.pon("s", 8, 4); n.pon("p", 5, 4)
    n.suelo(15, 36, 3); n.puas(21, 22, 4); n.plataforma(24, 27, 6); n.pon("C", 25, 7)
    n.pon("D", 34, 4); n.pon("t", 18, 4); n.pon("p", 30, 4)
    n.suelo(40, 52, 3); n.pon("E", 46, 4); n.pon("p", 41, 4)
    n.suelo(53, 58, 5); n.pon("C", 56, 6)
    n.suelo(61, 70, 5); n.plataforma(65, 68, 8); n.pon("C", 66, 9); n.pon("L", 69, 6)
    return n


def nivel2():
    n = Nivel(84)
    n.suelo(0, 0, 14); n.suelo(83, 83, 14)
    n.suelo(0, 9, 3); n.pon("P", 2, 4); n.pon("t", 6, 4)
    n.suelo(10, 16, 5); n.pon("s", 11, 6)
    n.suelo(17, 20, 3); n.puas(17, 20, 4)
    n.suelo(21, 36, 3); n.pon("E", 26, 4)
    n.plataforma(22, 25, 6); n.plataforma(27, 30, 9); n.pon("C", 29, 10)
    n.pon("D", 33, 4); n.pon("t", 30, 4)
    n.suelo(41, 60, 3); n.puas(47, 48, 4); n.pon("C", 52, 4); n.pon("L", 59, 4); n.pon("t", 43, 4)
    n.suelo(61, 70, 6); n.pon("p", 66, 7)
    n.suelo(74, 82, 4); n.pon("E", 77, 5); n.pon("C", 81, 5)
    return n


def nivel3():
    n = Nivel(96)
    n.suelo(0, 0, 14); n.suelo(95, 95, 14)
    n.suelo(0, 8, 3); n.pon("P", 2, 4); n.pon("t", 6, 4)
    n.suelo(12, 20, 3); n.pon("E", 17, 4)
    n.suelo(21, 38, 0); n.puas(21, 38, 1)
    n.plataforma(21, 25, 5); n.plataforma(26, 30, 7); n.plataforma(31, 35, 9); n.pon("C", 33, 10)
    n.suelo(39, 50, 3); n.pon("D", 42, 4); n.pon("s", 40, 4)
    n.suelo(51, 62, 6); n.pon("E", 57, 7); n.pon("p", 61, 7)
    n.suelo(67, 94, 4); n.puas(73, 74, 5); n.plataforma(81, 84, 7); n.pon("C", 82, 8)
    n.pon("E", 87, 5); n.pon("C", 90, 5); n.pon("L", 93, 5); n.pon("t", 68, 5)
    return n


def vista_previa(niveles, ruta):
    from PIL import Image, ImageDraw
    colores = {"#": (120, 80, 50), "=": (200, 150, 90), "^": (220, 30, 30), "C": (60, 140, 255),
               "P": (40, 200, 60), "D": (250, 220, 40), "E": (160, 40, 200), "L": (255, 120, 0),
               "p": (150, 230, 150), "t": (90, 170, 90), "s": (190, 160, 120)}
    t = 8
    ancho = max(n.ancho for n in niveles) * t
    img = Image.new("RGB", (ancho, len(niveles) * (ALTO * t + 10)), (230, 240, 250))
    d = ImageDraw.Draw(img)
    for i, n in enumerate(niveles):
        oy = i * (ALTO * t + 10)
        for fila, linea in enumerate(n.m):
            for x, c in enumerate(linea):
                if c in colores:
                    d.rectangle([x * t, oy + fila * t, x * t + t - 1, oy + fila * t + t - 1], fill=colores[c])
        for x in range(0, n.ancho, 10):
            d.text((x * t + 1, oy), str(x), fill=(0, 0, 0))
    img.save(ruta)


if __name__ == "__main__":
    niveles = [nivel1(), nivel2(), nivel3()]
    os.makedirs(SALIDA, exist_ok=True)
    for i, n in enumerate(niveles, 1):
        with open(os.path.join(SALIDA, f"nivel{i}.txt"), "w") as f:
            f.write(n.texto())
    if len(sys.argv) > 1:
        vista_previa(niveles, sys.argv[1])
