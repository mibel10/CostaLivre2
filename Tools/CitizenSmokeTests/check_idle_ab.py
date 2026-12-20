#!/usr/bin/env python3
"""Compara o laço autoritativo dos 64 moradores. Sem Player, bake ou PhysX."""
import argparse
import os
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

from check_route_ab import FOLDER, REPO, WORLD

BASE = "ed557084e31c6b5c53077c67ec22b7dce0a06972"
SOURCE = REPO / "Assets" / "HarborPrototype"


def trecho(texto, inicio, fim):
    a = texto.index(inicio)
    return texto[a:texto.index(fim, a)]


def substituir(texto, antigo, novo):
    if texto.count(antigo) != 1:
        raise RuntimeError(f"Rever trecho de bancada: {antigo}")
    return texto.replace(antigo, novo)


def duplos():
    # Adapta apenas a cópia temporária: piso plano, teto em x>18, rota direta
    # e transform simplificado. O código de navegação roda sem alterar a origem.
    fonte = (FOLDER.parent / "RegioesSmokeTests" / "UnityDeTeste.cs").read_text(encoding="utf-8-sig")
    for antigo, novo in [
        ("readonly record struct Vector3", "record struct Vector3"),
        ("public static Vector3 up", """public Vector3 normalized => this / magnitude;
        public static Vector3 left => new(-1,0,0);
        public static Vector3 right => new(1,0,0);
        public static Vector3 forward => new(0,0,1);
        public static Vector3 up"""),
        ("public static Quaternion Euler", """public static Quaternion RotateTowards(Quaternion a, Quaternion b, float t)=>b;
        public static Quaternion LookRotation(Vector3 a)=>new(MathF.Atan2(a.x,a.z));
        public static Quaternion Euler"""),
        ("public Vector3 position;", "public Vector3 position; public Quaternion rotation;"),
        ("public static float Max(", """public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float Sin(float a)=>MathF.Sin(a);
        public static float Cos(float a)=>MathF.Cos(a);
        public static float Max("""),
        ("Planos++;", "Planos++; Cantos[0]=a; Cantos[1]=b;"),
        ("public static Vector3[] Cantos;", "public static Vector3[] Cantos = new Vector3[2];"),
        ("throw new NotSupportedException();\n        public static bool Linecast",
         "a.x > 18f;\n        public static bool Linecast"),
        ("internal class CostaNpcReactions {}", """internal class CostaNpcReactions {
        internal struct Memory {}
        internal enum SurrenderState {None, CallingPolice, Fleeing}
        internal SurrenderState Surrender;
        internal bool IsLaunched, IsIntimidated, IsRecovering;
        internal UnityEngine.Vector3 ThreatOrigin;
        internal void TickAuthority(float d, double n){}
    }""")
    ]:
        fonte = substituir(fonte, antigo, novo)
    return fonte


def mundo(nome, codigo):
    loop = trecho(codigo, "            bool podeSondarRetorno = true;", "            if (now >= nextPoolCheck)")
    nav = trecho(codigo, "        private static Vector3 NaOrla(", "        private void Animate(")
    fugir = trecho(codigo, "        private static void Afastar(", "        internal void ReagirAVeiculo(")
    return f"""using System;
using UnityEngine;
using CostaLivre;
sealed class Mundo{nome} : Mundo
{{
    internal override int Tick(float delta, double now, float hour, int paths, bool dangerActive)
    {{
        bool choveNaCosta = false; // Percursos artificiais sem o mapa de Santa Luz.
{loop}
        return paths;
    }}
{nav}
{fugir}
}}"""


def testar(pasta, opts):
    def ler(nome):
        return (SOURCE / (nome + ".cs")).read_text(encoding="utf-8-sig")

    def gravar(nome, texto):
        (pasta / nome).write_text(texto, encoding="utf-8")

    antigo = subprocess.check_output(["git", "show", f"{opts.base}:{WORLD}"], cwd=REPO, text=True)
    atual = ler("CostaLivingWorld")
    for arquivo in ("CostaCitizenRules", "CostaVidaDaOrla", "CostaOrlaPorto", "CostaClimaVisual", "CostaSantaLuzAgenda"):
        gravar(arquivo + ".cs", ler(arquivo))
    assinatura = "internal float DistanceSquared(Vector3 point)\n        {"
    contador = "" if opts.medir else "\n            Consultas++;"
    gravar("Nav.cs", substituir(ler("CostaCitizenNavigation"), assinatura,
                                "internal long Consultas;\n        " + assinatura + contador))
    gravar("Unity.cs", duplos())
    rotina = ler("CostaDailyRoutines")
    gravar("Profiles.cs", trecho(rotina, "using UnityEngine;", "        // Cadastro lógico") +
           trecho(rotina, "        internal static Vector3 ActivitySpot(",
                  "        internal static Vector3 PreferredSpot(") + "}}")
    gravar("A.cs", mundo("A", antigo))
    gravar("B.cs", mundo("B", atual))
    cidadao = trecho(atual, "        private sealed class Citizen\n", "        private sealed class BodySlot\n")
    gravar("World.cs", "using System; using CostaLivre; using UnityEngine;\nabstract partial class Mundo {\n" +
           substituir(cidadao, "private sealed class Citizen", "internal sealed class Citizen") + "}")
    gravar("Program.cs", (FOLDER / "Fixtures" / "idle_ab.cs.txt").read_text(encoding="utf-8"))
    gravar("Test.csproj", """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType>
  <NoWarn>CS0649;CS0169;CS0219</NoWarn></PropertyGroup></Project>""")
    subprocess.run([opts.dotnet, "run", "--project", str(pasta / "Test.csproj"),
                    "-c", "Release", "-p:NuGetAudit=false", "--", "medir" if opts.medir else "comparar"],
                   env={**os.environ, "DOTNET_TieredCompilation": "0"}, check=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default=BASE)
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--medir", action="store_true", help="Cronometrar sem contador de distância.")
    with TemporaryDirectory(prefix="costa-moradores-ab-") as tmp:
        testar(Path(tmp), parser.parse_args())
