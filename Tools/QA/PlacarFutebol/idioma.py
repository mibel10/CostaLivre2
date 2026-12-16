"""Testa o cabeçalho real do futebol sem renderizar (.NET 8)."""
import argparse
import os
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

raiz = Path(__file__).resolve().parents[3]
arquivo = "Assets/HarborPrototype/CostaBeachFootball.cs"
cli = argparse.ArgumentParser(description=__doc__)
cli.add_argument("--ref", help="revisão Git opcional")
args = cli.parse_args()
s = subprocess.check_output(["git", "show", f"{args.ref}:{arquivo}"],
                            cwd=raiz, encoding="utf-8") if args.ref else (raiz / arquivo).read_text()
campos = s[s.index("private string cachedScore;"):s.index("private bool liberada;")]
miolo = s[s.index("int seconds = view.Seconds;"):s.index("GUI.Label(new Rect(x, y, width, 38f)")]
with TemporaryDirectory(prefix="costa-placar-") as d:
    p = Path(d)
    (p / "Teste.csproj").write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>'
        'net8.0</TargetFramework><OutputType>Exe</OutputType></PropertyGroup></Project>')
    (p / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (p / "Program.cs").write_text("""
using System;
class Placar {
    class Jogador { public string name; public int goals; }
    class Estado {
        public int Seconds = 65;
        public bool goldenGoal;
        public Jogador[] runners = { new Jogador { goals = 2 }, new Jogador {name = "Bot", goals = 1} };
    }
    private Estado view = new Estado();
    private int side;
    private bool Portuguese;
    private string L(string en, string pt) => Portuguese ? pt : en;
""" + campos + """
    private string Mostrar() {
""" + miolo + """
        return cachedScore;
    }
    static void Conferir(string valor, params string[] trechos) {
        foreach (var trecho in trechos) if (!valor.Contains(trecho))
            throw new Exception($"Placar incorreto: {valor}, esperado {trecho}");
    }
    public static void Main() {
        var p = new Placar();
        Conferir(p.Mostrar(), "You 2", "1:05", "1 Bot");
        p.Portuguese = true;
        Conferir(p.Mostrar(), "Você 2", "1:05", "1 Bot");
        p.view.goldenGoal = true;
        Conferir(p.Mostrar(), "Você 2", "Gol de ouro");
        p.Portuguese = false;
        Conferir(p.Mostrar(), "You 2", "Golden goal");
        Console.WriteLine("4/4: mesmo placar e tempo, troca PT/EN imediata, inclusive no gol de ouro.");
    }
}
""", encoding="utf-8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release"], cwd=p, check=True)
