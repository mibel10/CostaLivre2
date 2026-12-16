using UnityEngine;
using Timbre = CostaLivre.CostaSinteseDaOrla.Timbre;

namespace CostaLivre
{
    // Um leito direcional e um detalhe pontual para a cidade inteira.
    // As fontes são dos lugares, nunca do jogador. Nenhum Update por objeto.
    internal sealed class CostaPaisagemSonora
    {
        private static readonly string[] Nomes =
            { "Arrebentação", "Chafariz", "Grilo do parque", "Sino da boia", "Calha da entrada" };
        private readonly CostaSpatialAudio espaco;
        private readonly CostaSpatialAudio.Voice agua, detalhe;
        private readonly CostaSinteseDaOrla gerador = new();
        private readonly AudioClip[] banco = new AudioClip[(int)Timbre.Total];
        private readonly float[] proximos = new float[(int)Timbre.Total];
        private readonly CostaAudioVariation variacao = new(14879);
        private readonly int blocos;
        private AudioClip parcial;
        private float retomar, novoDetalhe;
        private Fonte alvo, toque;
        private Timbre atual;
        private Vector3 posicao;
        private float ganho, tom, ganhoDetalhe;
        private bool tocando;
        private Fonte evento;
        private float tomEvento;

        internal readonly struct Fonte
        {
            internal readonly Timbre Som;
            internal readonly Vector3 Ponto;
            internal readonly float Nivel, Alcance;
            internal Fonte(Timbre som, Vector3 ponto, float nivel, float alcance)
            {
                Som = som;
                Ponto = ponto;
                Nivel = nivel;
                Alcance = alcance;
            }
        }

        internal CostaPaisagemSonora(CostaSpatialAudio espaco, bool leve)
        {
            this.espaco = espaco;
            agua = espaco.LoopVoice("Margem e fontes da praça");
            detalhe = espaco.LoopVoice("Pormenores da paisagem");
            blocos = leve ? 2 : 4;
        }

        // A mesma amostragem de bairro (8 Hz). Nenhuma busca de GameObjects,
        // nem raycast adicional: usa o portal aberto que a sala já sondou.
        internal void Amostrar(Vector3 jogador, Vector3 margem, float noite, float chuva, float agora)
        {
            alvo = Agua(espaco.Cena, jogador, margem, chuva);
            toque = agora >= novoDetalhe
                ? Detalhe(espaco.Cena, jogador, espaco.Goteira, noite, chuva, agora, proximos)
                : default;
        }

        internal static Fonte Agua(CostaAcousticScene cena, Vector3 jogador, Vector3 margem, float chuva)
        {
            if (cena.FonteProxima(Timbre.Chafariz, jogador, 20f, out Vector3 fonte))
                return new(Timbre.Chafariz, fonte, .28f * (1f - .47f * chuva), 22f);
            // A projeção na margem é contínua, e não segue o eixo da câmera.
            // Manter a espuma acima da superfície da água (não sob o piso).
            return (margem - jogador).sqrMagnitude < 29f * 29f
                ? new(Timbre.Arrebentacao, margem + Vector3.up * .62f, .32f + .11f * chuva, 32f)
                : default;
        }

        internal static Fonte Detalhe(CostaAcousticScene cena, Vector3 jogador, Vector3? goteira,
            float noite, float chuva, float agora, float[] proximos)
        {
            if (chuva > .17f && goteira is Vector3 entrada && agora >= proximos[(int)Timbre.Calha] &&
                (entrada - jogador).sqrMagnitude < 7f * 7f)
                return new(Timbre.Calha, entrada, .21f + .18f * chuva, 13f);
            if (agora >= proximos[(int)Timbre.Boia] && cena.FonteProxima(Timbre.Boia, jogador, 24f, out var boia))
                return new(Timbre.Boia, boia, .16f + .05f * chuva, 32f);
            if (noite > .34f && chuva < .57f && agora >= proximos[(int)Timbre.Grilo] &&
                cena.FonteProxima(Timbre.Grilo, jogador, 17f, out var gramado))
                return new(Timbre.Grilo, gramado, .115f * noite * (1f - chuva), 23f);
            return default;
        }

        internal void Atualizar(float ambiente, float passagem, bool cabine, bool ocupado, float chuva,
            float dt, float agora, bool preparandoChuva)
        {
            if (!tocando && alvo.Nivel <= 0f && toque.Nivel <= 0f && !detalhe.Playing) return;
            if (!espaco.TryGetListener(out Vector3 listener))
            {
                Silenciar(1f);
                return;
            }
            float nivel = ambiente * (cabine ? .46f : 1f);
            float exterior = nivel * passagem;
            float acento = !ocupado && nivel > .01f ? nivel : 0f;
            if (!preparandoChuva && nivel > .01f)
                Preparar(exterior > .01f ? alvo : default, acento > 0f ? toque : default, agora);

            TocarAgua(alvo, exterior, chuva, dt, listener);
            if (detalhe.Playing)
            {
                float volume = acento * evento.Nivel * (evento.Som == Timbre.Calha ? 1f : passagem);
                if ((evento.Som == Timbre.Calha && chuva < .07f) ||
                    (evento.Som == Timbre.Grilo && chuva > .62f)) volume = 0f;
                MoverDetalhe(volume, 1f - Mathf.Exp(-16f * dt));
                return;
            }

            if (acento <= 0f || agora < novoDetalhe || toque.Nivel <= 0f ||
                agora < proximos[(int)toque.Som] || !Disponivel(toque.Som)) return;
            float amplitude = toque.Nivel;
            tomEvento = variacao.Next(ref amplitude);
            evento = new Fonte(toque.Som, toque.Ponto, amplitude, toque.Alcance);
            // Ataque do próprio PCM parte de zero. Não esconder a primeira gota
            // aplicando a um evento curto o fade lento da camada contínua.
            ganhoDetalhe = acento * amplitude * (evento.Som == Timbre.Calha ? 1f : passagem);
            detalhe.Play(banco[(int)evento.Som], evento.Ponto, ganhoDetalhe, 3f, evento.Alcance,
                169, tomEvento, false, espaco, CostaAudioMix.Canal.Ambiente);
            novoDetalhe = agora + 1.85f;
            float intervalo = evento.Som switch
            {
                Timbre.Boia => 14f - 5f * chuva,
                Timbre.Calha => 6f - 3f * chuva,
                _ => 3.7f
            };
            proximos[(int)evento.Som] = agora + intervalo * (1f + (tomEvento - 1f) * 3.5f);
            toque = default;
        }

        internal static float Rampa(float anterior, float alvo, float dt)
        {
            float peso = 1f - Mathf.Exp(-(alvo > anterior ? 5.2f : 12f) * Mathf.Clamp(dt, 0f, .10f));
            float novo = Mathf.Lerp(anterior, alvo, peso);
            return novo < .001f && alvo <= .001f ? 0f : novo;
        }

        private void TocarAgua(Fonte destino, float nivel, float chuva, float dt, Vector3 listener)
        {
            bool audivel = destino.Nivel * nivel > .003f && Disponivel(destino.Som);
            if (tocando && !agua.Playing)
            {
                tocando = false;
                ganho = 0f;
            }
            if (tocando && (!audivel || atual != destino.Som || (destino.Ponto - posicao).sqrMagnitude > 121f))
            {
                // Trocas de costa / teleporte / porta: jamais deslocar uma
                // fonte audível de uma margem até a outra atravessando a cena.
                ganho = Rampa(ganho, 0f, dt);
                if (ganho == 0)
                {
                    agua.Stop();
                    tocando = false;
                    return;
                }
            }
            else if (audivel)
            {
                if (!tocando)
                {
                    atual = destino.Som;
                    posicao = destino.Ponto;
                    ganho = 0;
                    tom = 1f;
                    agua.ConfigurarMargem(atual == Timbre.Arrebentacao);
                    agua.Play(banco[(int)atual], posicao, 0f, 5f, destino.Alcance, 165, tom, true,
                        espaco, CostaAudioMix.Canal.Ambiente);
                    tocando = true;
                }
                else
                {
                    ganho = Rampa(ganho, nivel * destino.Nivel, dt);
                    posicao = Vector3.Lerp(posicao, destino.Ponto, 1f - Mathf.Exp(-10f * dt));
                    tom = Mathf.Lerp(tom, atual == Timbre.Arrebentacao ? .93f + .16f * chuva : 1f,
                        1f - Mathf.Exp(-2f * dt));
                }
            }
            else return;
            agua.Move(posicao, ganho, tom);
            agua.AtenuarPeloAr(Mathf.Clamp01(Vector3.Distance(posicao, listener) * .024f));
            agua.Update(espaco, 1f - Mathf.Exp(-9f * dt), .23f);
        }

        private void MoverDetalhe(float volume, float peso)
        {
            ganhoDetalhe = Mathf.Lerp(ganhoDetalhe, volume, peso);
            if (ganhoDetalhe < .001f && volume == 0f)
            {
                detalhe.Stop();
                return;
            }
            detalhe.Move(evento.Ponto, ganhoDetalhe, tomEvento);
            detalhe.Update(espaco, peso, .24f);
        }

        private bool Disponivel(Timbre som) => banco[(int)som] != null &&
            banco[(int)som].loadState == AudioDataLoadState.Loaded;

        private void Preparar(Fonte continuo, Fonte proximo, float agora)
        {
            if (agora < retomar) return;
            if (parcial == null)
            {
                Timbre som;
                if (continuo.Nivel > 0f && banco[(int)continuo.Som] == null) som = continuo.Som;
                else if (proximo.Nivel > 0f && banco[(int)proximo.Som] == null) som = proximo.Som;
                else return;
                parcial = AudioClip.Create(Nomes[(int)som], CostaSinteseDaOrla.Tamanho(som),
                    1, CostaSinteseDaOrla.Taxa, false);
                if (parcial == null)
                {
                    retomar = agora + 10f;
                    return;
                }
                gerador.Iniciar(som);
            }

            for (int i = 0; i < blocos; i++)
            {
                float[] dados = gerador.Avancar(out int inicio);
                if (!parcial.SetData(dados, inicio))
                {
                    Object.Destroy(parcial);
                    parcial = null;
                    retomar = agora + 10f;
                    return;
                }
                if (!gerador.Pronta) continue;
                banco[(int)gerador.Som] = parcial;
                parcial = null;
                return;
            }
        }

        internal void Silenciar(float blend)
        {
            alvo = toque = default;
            if (blend >= 1f)
            {
                if (tocando) agua.Stop();
                detalhe.Stop();
                tocando = false;
                ganho = ganhoDetalhe = 0f;
                return;
            }
            if (tocando)
            {
                ganho = Mathf.Lerp(ganho, 0, blend);
                if (ganho < .001f)
                {
                    agua.Stop();
                    tocando = false;
                }
                else
                {
                    agua.Move(posicao, ganho, tom);
                    agua.Update(espaco, blend, .23f);
                }
            }
            if (detalhe.Playing) MoverDetalhe(0f, blend);
        }

        internal void Release()
        {
            Silenciar(1f);
            if (parcial != null) Object.Destroy(parcial);
            foreach (var clip in banco)
                if (clip != null) Object.Destroy(clip);
        }
    }
}
