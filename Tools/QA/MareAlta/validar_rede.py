#!/usr/bin/env python3
"""Roda campanha de rede em processo único; não abre Unity/PhysX.

Replica em C# gerenciado apenas as duas rotações em Y do barco: o
Quaternion.Euler nativo da Unity não é invocável pelo executável .NET.
As regras de sessão, protocolo e campanha vêm do código de produção.
"""
import argparse
from pathlib import Path
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[3]
BOAT = ROOT / "Assets" / "HarborPrototype" / "CostaArquipelago.cs"
PROJECT = ROOT / "Tools" / "SessionIntegrationTests" / "SessionIntegrationTests.csproj"


def preparar_barco() -> str:
    source = BOAT.read_text(encoding="utf-8")
    replacements = (
        ("Quaternion.Euler(0, rumo, 0) * new Vector3(0, 0, piloto == id ? .55f : -.78f);",
         "FrenteDaBancada(rumo) * (piloto == id ? .55f : -.78f);"),
        ("Quaternion.Euler(0, barco.rumo, 0) * Vector3.forward * (barco.velocidade * dt)",
         "FrenteDaBancada(barco.rumo) * (barco.velocidade * dt)"),
        ("        internal static bool Terra(Vector3 pos)", """        private static Vector3 FrenteDaBancada(float rumo)
        {
            float a = rumo * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        }

        internal static bool Terra(Vector3 pos)""")
    )
    for before, after in replacements:
        if source.count(before) != 1:
            raise SystemExit("A rotação em Y da lancha mudou; confira o espelho do teste antes de rodar.")
        source = source.replace(before, after, 1)
    return source


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--managed", type=Path, required=True, help="Pasta Managed de um Player Costa Livre 2")
    parser.add_argument("--dotnet", default="dotnet", help="Executável .NET SDK 8")
    args = parser.parse_args()
    managed = args.managed.resolve()
    if not (managed / "UnityEngine.CoreModule.dll").is_file():
        parser.error("UnityEngine.CoreModule.dll não está na pasta --managed")
    with tempfile.TemporaryDirectory(prefix="mare-alta-rede-") as temp:
        boat = Path(temp) / "CostaArquipelagoBancada.cs"
        boat.write_text(preparar_barco(), encoding="utf-8")
        return subprocess.run([
            args.dotnet, "run", "--project", str(PROJECT), "-c", "Release",
            f"-p:UnityManagedDir={managed}", f"-p:MareAltaNavegacaoGerenciada={boat}",
            "--", "mareAlta", "mareAltaKcp",
        ], cwd=ROOT, check=False).returncode


if __name__ == "__main__":
    raise SystemExit(main())
