"""Executa o gerador real de Santa Luz contra um coletor de volumes, fora do Editor."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile


qa = Path(__file__).resolve().parent
jogo = qa.parents[2] / 'Assets' / 'HarborPrototype'


def ler(nome):
    return (jogo / (nome + '.cs')).read_text(encoding='utf-8-sig')


def recorte(nome, de, ate):
    fonte = ler(nome)
    i = fonte.index(de)
    return fonte[i:fonte.index(ate, i)]


with tempfile.TemporaryDirectory(prefix='quadras-') as pasta:
    base = Path(pasta)
    for nome in ('CostaCity.RebornUrbano', 'CostaDailyRoutines', 'CostaOrlaPorto',
                 'CostaVidaDaOrla', 'CostaCitizenRules', 'HarborBlockout.Casario', 'CostaInteriorPlan'):
        shutil.copyfile(jogo / (nome + '.cs'), base / (nome + '.cs'))
    # Só as chamadas de objetos Unity são coletadas. Vias, alturas, lotes e
    # horários vêm dos dados em uso no jogo, não de uma segunda planta de teste.
    vias = recorte('CostaCity.Ruas', 'using System.Collections.Generic;',
                   '    internal sealed partial class HarborBlockout')
    (base / 'Ruas.cs').write_text(vias + '}\n', encoding='utf-8')
    (base / 'Base.cs').write_text('''
using UnityEngine;
namespace CostaLivre;
internal sealed partial class CostaCity
{
''' + recorte('CostaCity', 'internal static readonly Vector3 Hotel', 'internal static readonly District[] Districts') +
        recorte('CostaCity', 'internal static readonly District[] Districts', '        };') + '        };\n' +
        recorte('CostaCity', 'private static bool PontoNoRetangulo', 'private void Mark(') +
        recorte('CostaCity.Orla', 'private static bool PintarTravessa', 'private void PlantarNoParque') +
        recorte('CostaCity.Orla', 'private static readonly float[] SombraDoMercado', 'private static readonly float[] ArvoresOeste') +
        '}\n', encoding='utf-8')
    shutil.copyfile(qa / 'Coletor.cs', base / 'Coletor.cs')
    (base / 'Quadras.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
<NoWarn>CS0649</NoWarn><ImplicitUsings>enable</ImplicitUsings><UseSharedCompilation>false</UseSharedCompilation>
</PropertyGroup></Project>''', encoding='utf-8')
    (base / 'NuGet.Config').write_text(
        '<configuration><packageSources><clear/></packageSources></configuration>', encoding='utf-8')
    subprocess.run([os.getenv('DOTNET', 'dotnet'), 'run', '-c', 'Release'], cwd=base, check=True)

cidade = ler('CostaCity')
assert cidade.index('RenovarSantaLuz()') < cidade.index('art.FinishDecoration()')
assert 'SistemaViario(fatia)' in cidade and 'Travessias();' in cidade
for i in range(3):
    assert f'CostaCity.Largos[{i}].Chegada' in ler('CostaLivingWorld')
    assert f'CostaCity.Largos[{i}].Chegada' in ler('CostaMap')
    assert f'CostaCity.Largos[{i}].Banco' in ler('CostaWorldInteractive')
print('Integração urbana: construção, mapa, eventos e bancos referenciados. Sem Play Mode.')
