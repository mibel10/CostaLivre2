"""Compara a rotina de fachadas da cidade com uma revisão Git anterior, fora da Unity."""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
from tempfile import TemporaryDirectory

TOOL = Path(__file__).resolve().parent
ROOT = TOOL.parents[1]
ARQUIVO = "Assets/HarborPrototype/CostaExteriorStreaming.cs"


def extrair(codigo, nome):
    trecho = codigo[codigo.index("        private readonly List<Casca> cascas"):
                    codigo.index("        private Vector3 anterior, anterior2")]
    # As duas filas de oclusores pertencem ao recorte por câmera, fora deste teste.
    trecho = "\n".join(linha for linha in trecho.splitlines() if
        not ("CostaCorteDeQuadras<Visual>" in linha))
    return f"""using CostaLivre;
internal sealed class {nome} : IRotina
{{
    private static bool PlataformaLeve;
    public {nome}(bool leve) => PlataformaLeve = leve;
{trecho}
    public void Executar(Cena c) => AtualizarCascas(c.P1, c.P2, c.Dupla, c.Alcance, c.Tempo);
    public void Adicionar(GameObject o, bool fachada) => RegistrarCasca(o, new Material(2), null, fachada);
    public bool Distante(int id) => cascas[id].Distante;
}}"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--antes', default='ed557084e31c6b5c53077c67ec22b7dce0a06972')
    args = parser.parse_args()
    sha = subprocess.check_output(['git', 'rev-parse', '--verify', '--end-of-options',
                                   args.antes + '^{commit}'], cwd=ROOT, text=True).strip()
    original = subprocess.check_output(['git', 'show', sha + ':' + ARQUIVO], cwd=ROOT, encoding='utf-8')
    atual = (ROOT / ARQUIVO).read_text(encoding='utf-8')
    with TemporaryDirectory(prefix='costa-cascas-') as temp:
        p = Path(temp)
        for nome, fonte in [('Antes', original), ('Depois', atual)]:
            (p / (nome + '.cs')).write_text(extrair(fonte, nome), encoding='utf-8')
        shutil.copyfile(ROOT / 'Assets/HarborPrototype/CostaPerfisVisuais.cs', p / 'CostaPerfisVisuais.cs')
        shutil.copyfile(TOOL / 'Programa.cs', p / 'Programa.cs')
        (p / 'NuGet.Config').write_text('<configuration><packageSources><clear/></packageSources></configuration>')
        (p / 'Cascas.csproj').write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
  <ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup>
</Project>""")
        subprocess.run(['dotnet', 'run', '-c', 'Release', '-p:UseSharedCompilation=false'],
                       cwd=p, env={**os.environ, 'DOTNET_TieredCompilation': '0'}, check=True)


if __name__ == '__main__':
    main()
