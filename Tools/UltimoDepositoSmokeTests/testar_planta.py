"""Checks walkable clearance in the authored floor plan, not Unity PhysX."""
from collections import deque
from pathlib import Path
import re

source = (Path(__file__).resolve().parents[2] /
          'Assets/HarborPrototype/HarborRunUltimoDeposito.cs').read_text()
locations = {
    int(i): (float(x), float(z))
    for i, x, z in re.findall(r'(\d+)\s*=>\s*new\((-?[0-9.]+)f?, y, (-?[0-9.]+)f?\)', source)
}
assert len(locations) == 10

solids = []
numbers = r'(-?[.\d]+)f?'
xyz = r',\s*'.join([numbers] * 3)
for name, *v in re.findall(r'Caixa\("([^"]+)", new\(' + xyz + r'\), new\(' + xyz + r'\)', source):
    x, y, z, w, h, d = map(float, v)
    if y - h / 2 < 1.8 and y + h / 2 > .05:
        solids.append((name, x, z, w, d))
for name, *v in re.findall(r'Caixa\("([^"]+)", new\(sinal \* ' + xyz + r'\), new\(' + xyz + r'\)', source):
    x, y, z, w, h, d = map(float, v)
    if y - h / 2 < 1.8 and y + h / 2 > .05:
        solids.extend([(name, x * side, z, w, d) for side in (-1, 1)])
assert len(solids) >= 11

def reachable(start, closed):
    def libre(cell):
        i, j = cell
        x, z = i / 5, j / 5
        return -11.6 < x < 11.6 and .2 < z < 25.8 and not any(
            abs(x-cx) <= w/2+.38 and abs(z-cz) <= d/2+.38
            for name, cx, cz, w, d in solids
            if closed or 'Folha do cofre' not in name
        )
    inicio = tuple(round(v * 5) for v in start)
    assert libre(inicio), start
    fila, visitados = deque([inicio]), {inicio}
    while fila:
        a, b = fila.popleft()
        for novo in ((a+1,b), (a-1,b), (a,b+1), (a,b-1)):
            if novo not in visitados and libre(novo):
                visitados.add(novo)
                fila.append(novo)
    return visitados

def has(visited, n):
    return tuple(round(v * 5) for v in locations[n]) in visited

for i, spawn in enumerate(((-6.8, 3.35), (6.8, 3.35))):
    fechado = reachable(spawn, True)
    for posto in [i, 2, 3, 4+i, 8]:
        assert has(fechado, posto), (i, posto, 'closed: necessary station')
    for posto in [6, 7, 9]:
        assert not has(fechado, posto), (i, posto, 'closed: bypass')
    aberto = reachable(spawn, False)
    for posto in range(10):
        assert has(aberto, posto), (i, posto, 'open: unreachable station')
print('36 verificações de rota na planta; dois spawns, cofre fechado/aberto e duas saídas.')
