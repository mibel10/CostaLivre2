"""Verifica contratos da cenografia sem executar a física ou o renderizador do Unity."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[3] / 'Assets' / 'HarborPrototype'
regra = (root / 'CostaPrisonEscape.cs').read_text()
arte = (root / 'CostaAlaDaPrisaoVisual.cs').read_text()
checks = 0

def check(ok, msg):
    global checks
    assert ok, msg
    checks += 1

for token in [
    'Station + new Vector3(0f, 0f, 11.5f)',
    'Station + new Vector3(3.7f, 0f, 17f)',
    'Station + new Vector3(0f, 0f, 19f)',
    'Cela + new Vector3(0f, 1.42f, 1.9f), new(3.2f, 2.85f, .19f)',
    'Patio + Vector3.up * 1.5f, new(2.8f, 3f, .18f)',
    'Cela + new Vector3(-1.6f, 1.45f, .2f), new(.16f, 2.9f, 3.4f)',
    'Cela + new Vector3(1.6f, 1.45f, .2f), new(.16f, 2.9f, 3.4f)',
    'arte.Box(nome, centro, tamanho, material, solid: true, bake: false)',
    '(jogador - (Cela + Vector3.forward)).sqrMagnitude < 2.8f',
    '(jogador - Painel).sqrMagnitude < 3.1f',
    '(jogador - Patio).sqrMagnitude > 32f * 32f',
]:
    check(token in regra, 'contrato da fuga: ' + token)

for trecho in [
    'porta.SetActive(true);\n            portao.SetActive(true);',
    'porta.SetActive(false);\n                portao.SetActive(false);',
    'porta.SetActive(false);\n                alaVisual.Atualizar(porta, portao);',
    'portao.SetActive(false);\n                alaVisual.Atualizar(porta, portao);'
]:
    check(trecho in regra, 'regra não mais sincroniza a folha')
check(regra.count('alaVisual.Atualizar(porta, portao)') == 4, 'entrada solo, online, duas etapas de fuga')
check('abertaCela.gameObject.SetActive(!porta.activeSelf)' in arte, 'folha aberta no online')
check('abertoPatio.gameObject.SetActive(!portao.activeSelf)' in arte, 'folha aberta no pátio')
check('t.SetParent(pai, true)' in arte, 'pai usa a escala do colisor; preservar escala visual')
check('new MeshCollider' not in arte and not re.search(r'AddComponent<[^>]*Collider>', arte), 'decoração jamais altera a colisão')
check('mesh.UploadMeshData(true)' in arte and 'arte.FinishedModel(pai, mesh' in arte, 'sem cópia de CPU após upload; malha registrada')
check('LightShadows.None' in arte and '!Application.isMobilePlatform && !HarborGraphics.PerfilLeveDoLauncher' in arte, 'limite mobile de luzes')

for largura, dobradica in [(3.20, -1.66), (2.80, -1.48)]:
    max_x_aberta = dobradica + .155 / 2
    check(max_x_aberta < -.45, 'folha recolhida fora do eixo de passagem')
    x = [(-.47 + .94 * i / 13) * largura for i in range(14)]
    check(all(a < b for a, b in zip(x, x[1:])), 'barras distribuídas')
    check(max(b-a for a, b in zip(x, x[1:])) < .245, 'espaçamento coerente')
print(f'{checks} verificações da planta e do ciclo de portas, sem rodar o Unity.')
