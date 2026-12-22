using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaProvas
    {
        internal enum Modo { Carro, Lancha, Parkour }
        internal const int Maximo = 8;

        internal static string Nome(Modo modo) => modo switch
        {
            Modo.Carro => L("Car", "Carro"),
            Modo.Lancha => L("Boat", "Lancha"),
            _ => "Parkour"
        };

        internal static float Raio(Modo modo) => modo == Modo.Parkour ? 2f : 4f;

        [Serializable]
        internal sealed class Percurso
        {
            public Modo modo;
            public Vector3[] portoes;

            internal bool Valido => modo is >= Modo.Carro and <= Modo.Parkour && portoes?.Length is >= 3 and <= Maximo;
        }

        [Serializable]
        internal sealed class Vista
        {
            public int criador, convidado, gravados, proximo, quantidade;
            public float tempo, outroTempo;
            public bool publicado, inscrito, convite, acabou, expirou;
            public Modo modo;
            public Vector3 alvo, portaoAssistido;
            public int pilotoEmProva;
        }

        internal sealed class Volta
        {
            internal int Proximo { get; private set; }
            internal float Largada { get; private set; } = -1f;
            internal float Tempo { get; private set; }
            internal bool Expirou { get; private set; }
            internal bool Completa => Tempo > 0f;

            internal bool AtualizarPrazo(float agora)
            {
                if (!Completa && !Expirou && Largada >= 0f && agora > Largada + 240f)
                    Expirou = true;
                return Expirou;
            }

            internal bool Avancar(Percurso prova, Vector3 posicao, float agora)
            {
                if (Completa || Expirou || !prova.Valido)
                    return false;
                if (AtualizarPrazo(agora)) return false;
                Vector3 distancia = prova.portoes[Proximo] - posicao;
                float raio = Raio(prova.modo);
                if (Mathf.Abs(distancia.y) > (prova.modo == Modo.Parkour ? .65f : 2f) ||
                    distancia.x * distancia.x + distancia.z * distancia.z > raio * raio)
                    return false;
                if (Proximo++ == 0)
                    Largada = agora;
                if (Proximo == prova.portoes.Length)
                    Tempo = Mathf.Max(.01f, agora - Largada);
                return Completa;
            }
        }

        internal sealed class Criador
        {
            private readonly List<Vector3> pontos = new(Maximo);
            internal Percurso Publicado { get; private set; }
            internal int Dono { get; private set; }
            internal int Convidado { get; private set; }
            internal Modo Tipo { get; private set; }
            private float conviteAte;
            private Volta voltaDoDono, voltaDoConvidado;

            internal void Novo(int dono, Modo modo)
            {
                if ((Dono != 0 && Dono != dono) || modo is < Modo.Carro or > Modo.Parkour)
                    return;
                Dono = dono;
                Tipo = modo;
                Publicado = null;
                pontos.Clear();
                Convidado = 0;
                voltaDoDono = voltaDoConvidado = null;
                conviteAte = 0f;
            }

            internal void Editar(int dono, Vector3 posicao, bool apagar)
            {
                if (dono != Dono || Publicado != null)
                    return;
                if (apagar)
                {
                    if (pontos.Count > 0)
                        pontos.RemoveAt(pontos.Count - 1);
                    return;
                }
                float distanciaMinima = 2 * Raio(Tipo) + 1;
                if (pontos.Count < Maximo && (pontos.Count == 0 ||
                    (pontos[^1] - posicao).sqrMagnitude >= distanciaMinima * distanciaMinima))
                    pontos.Add(posicao);
            }

            internal void Publicar(int dono)
            {
                if (dono == Dono && pontos.Count >= 3 && Publicado == null)
                    Publicado = new Percurso { modo = Tipo, portoes = pontos.ToArray() };
            }

            internal void Convidar(int dono, int id, float agora)
            {
                if (dono != Dono || Publicado == null || id <= 0 || id == dono)
                    return;
                Convidado = id;
                voltaDoConvidado = null;
                conviteAte = agora + 60f;
            }

            internal void Iniciar(int id, float agora)
            {
                if (Publicado == null)
                    return;
                if (id == Dono)
                    voltaDoDono = new Volta();
                else if (id == Convidado && (voltaDoConvidado != null || agora < conviteAte))
                    voltaDoConvidado = new Volta();
            }

            internal void Atualizar(int id, Vector3 posicao, float agora) =>
                ObterVolta(id)?.Avancar(Publicado, posicao, agora);

            internal void AtualizarPrazo(int id, float agora) => ObterVolta(id)?.AtualizarPrazo(agora);

            internal void Cancelar(int id)
            {
                if (id == Dono) voltaDoDono = null;
                else if (id == Convidado) voltaDoConvidado = null;
            }

            internal bool EmProva(int id) => ObterVolta(id) is { Completa: false, Expirou: false };

            private Volta ObterVolta(int id) => id == Dono ? voltaDoDono : id == Convidado ? voltaDoConvidado : null;

            internal Vista Para(int id, float agora, bool donoNaPista = true, bool convidadoNaPista = true)
            {
                // O snapshot de rede precisa continuar independente por destinatário.
                var vista = new Vista();
                PreencherVista(vista, id, agora, donoNaPista, convidadoNaPista);
                return vista;
            }

            internal void PreencherVista(Vista vista, int id, float agora, bool donoNaPista = true, bool convidadoNaPista = true)
            {
                Volta volta = ObterVolta(id);
                int proximo = volta?.Proximo ?? 0;
                bool Correndo(Volta v) => v is { Largada: >= 0f, Completa: false, Expirou: false } && agora <= v.Largada + 240f;
                int piloto = id != Dono && donoNaPista && Correndo(voltaDoDono) ? Dono :
                    id != Convidado && convidadoNaPista && Correndo(voltaDoConvidado) ? Convidado : 0;
                vista.pilotoEmProva = piloto;
                vista.portaoAssistido = piloto == 0 ? default : Publicado.portoes[ObterVolta(piloto).Proximo];
                vista.criador = Dono;
                vista.convidado = Convidado;
                vista.publicado = Publicado != null;
                vista.modo = Tipo;
                vista.gravados = pontos.Count;
                vista.quantidade = Publicado?.portoes.Length ?? 0;
                vista.proximo = proximo;
                vista.convite = id == Convidado && volta == null && agora < conviteAte;
                vista.inscrito = volta != null;
                vista.acabou = volta?.Completa == true;
                vista.expirou = volta?.Expirou == true;
                vista.tempo = volta == null ? 0f : volta.Completa ? volta.Tempo : Mathf.Max(0, volta.Largada < 0f ? 0f : agora - volta.Largada);
                vista.outroTempo = (id == Dono ? voltaDoConvidado : voltaDoDono)?.Tempo ?? 0f;
                vista.alvo = Publicado != null && proximo < Publicado.portoes.Length ? Publicado.portoes[proximo] : Vector3.zero;
            }
        }
    }
}
