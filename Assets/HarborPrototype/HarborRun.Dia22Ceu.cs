using UnityEngine;
using TouchControl = CostaLivre.CostaTouch.Control;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private readonly CostaCeu22 ceu22 = new();
        private readonly CostaAcrobacia22 manobra22 = new();
        private readonly RaycastHit[] ceu22Hits = new RaycastHit[24];
        private readonly Collider[] ceu22Overlap = new Collider[24];
        private GameObject paraquedas22;
        private Vector3 partidaCeu22;
        private CostaVehicle carroDaManobra22;
        private CostaAcrobacia22.Recorde recordeDeSalto;
        private CostaLedger.Account contaDoRecordeDeSalto;
        private int slotDoRecordeDeSalto=-1;
        internal static readonly Vector3 PontoDoParaquedismo22 = new(-37f, 0f, -45f);

        // Integrar em construção do mundo e no atlas; não cria colisor nem
        // ponto de atividade embaixo de outras estações de interação.
        private void MontarParaquedismo22()
        {
            var p = PontoDoParaquedismo22;
            harbor.Part(transform, PrimitiveType.Cube, "Totem paraquedismo", p + new Vector3(0, .86f, .9f),
                new(.8f, 1.72f, .18f), new Color(.09f, .23f, .28f));
            harbor.Sign("VÔO LIVRE", p + new Vector3(0, 1.41f, .79f), .09f, new Color(.73f, .95f, .86f));
        }

        private bool PodeUsarCeu22(Vector3 local) =>
            (local - PontoDoParaquedismo22).sqrMagnitude < 3.3f * 3.3f &&
            Lazer22Livre && LazerExclusivoDisponivel() && !BecoAtivo && !EventoSantaLuzAtivo && !AberturaAtiva &&
            !UsandoPlanoSolo && !photoActive && !Sliding && car == null && grounded;

        private string DicaDoCeu22(Vector3 local, string usar)
        {
            if (ceu22.Ativo)
            {
                string salto = CostaUi.Entrada == CostaUi.Origem.Toque ? L("Jump", "Pular") :
                    CostaUi.Entrada == CostaUi.Origem.Controle ? padBindings.Badge(1) : bindings.Name(1);
                return ceu22.Fase == CostaCeu22.Estado.Queda
                    ? L($"{salto} · Open parachute  |  {usar} · Cancel", $"{salto} · Abrir paraquedas  |  {usar} · Cancelar")
                    : L($"Steer to land  |  {usar} · Cancel", $"Direcione até pousar  |  {usar} · Cancelar");
            }
            return PodeUsarCeu22(local) ? textoConducao.Acao(usar,CabeVooPanoramico
                ? L("Scenic glide · Chute opens automatically","Voo panorâmico · Paraquedas automático")
                : L("Parachute jump · Crouch for scenic glide","Salto de paraquedas · Agache para voo panorâmico")) : "";
        }

        private bool CabeVooPanoramico => crouching && wantedLevel == 0 && !pursuit &&
            !trocandoSlot && !BecoAtivo && !EventoSantaLuzAtivo && !bandejaDoMorro.Ativa &&
            !mototaxiDaMare.Ativo && !circuitoDoMorro31.Ativo && !despachoDeCalado.Ativo;

        private bool AbrirSaltoDoCeu22(bool interagir)
        {
            if (!interagir || !PodeUsarCeu22(player.transform.position)) return false;
            Vector3 origem = player.transform.position;
            const float altura = 48f;
            // Não teleporte através de teto; recuse também listas saturadas.
            int n = Physics.RaycastNonAlloc(origem + Vector3.up * 1.15f, Vector3.up, ceu22Hits,
                altura + 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool livre = n < ceu22Hits.Length;
            for (int i = 0; i < n; i++)
            {
                var colisor = ceu22Hits[i].collider;
                ceu22Hits[i] = default;
                if (colisor != null && colisor != player && !colisor.transform.IsChildOf(player.transform))
                    livre = false;
            }
            Vector3 noAr = origem + Vector3.up * altura;
            n = Physics.OverlapCapsuleNonAlloc(noAr + Vector3.up * .4f, noAr + Vector3.up * 1.4f, .38f,
                ceu22Overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            livre &= n < ceu22Overlap.Length;
            for (int i = 0; i < n; i++)
            {
                var colisor = ceu22Overlap[i];
                ceu22Overlap[i] = null;
                if (colisor != null && colisor != player && !colisor.transform.IsChildOf(player.transform))
                    livre = false;
            }
            if (!livre)
            {
                ShowWorldNotice(L("Sky obstructed. Move the starting point.", "Céu obstruído. Mude um pouco de posição."));
                return true;
            }
            partidaCeu22 = origem;
            bool panoramico = CabeVooPanoramico;
            ceu22.Iniciar(panoramico);
            player.enabled = false;
            player.transform.position = noAr;
            player.enabled = true;
            grounded = false;
            airbornePeak = noAr.y;
            verticalSpeed = 0f;
            ResetFootMotion();
            string abrir = NomeDoAtalho(1, "Jump", "Pular");
            string sair = NomeDoAtalho(3, "Use", "Usar");
            if (panoramico)
            {
                PrepararParaquedas22();
                paraquedas22.SetActive(true);
                ShowWorldNotice(L($"Scenic glide · Steer to land · {sair}: Cancel",
                    $"Voo panorâmico · Direcione para pousar · {sair}: Cancelar"));
            }
            else
                ShowWorldNotice(L($"Open parachute: {abrir} · Cancel: {sair}", $"Abrir paraquedas: {abrir} · Cancelar: {sair}"));
            PositionCamera(false, true);
            return true;
        }

        private void PrepararParaquedas22()
        {
            if (paraquedas22 != null) return;
            paraquedas22 = new GameObject("Paraquedas · Jogador 1");
            paraquedas22.transform.SetParent(player.transform, false);
            harbor.Part(paraquedas22.transform, PrimitiveType.Sphere, "Velame", new(0, 3.45f, 0),
                new(3.2f, .48f, 2.25f), new Color(.12f, .71f, .67f));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var corda = harbor.Part(paraquedas22.transform, PrimitiveType.Cube, "Tirante", new(lado * .74f, 2.30f, 0),
                    new(.045f, 2.05f, .045f), new Color(.90f, .87f, .76f));
                corda.transform.localRotation = Quaternion.Euler(0, 0, -lado * 31f);
            }
            paraquedas22.SetActive(false);
        }

        // Chamado uma vez por quadro após leitura da câmera, antes de entrada
        // em veículos/combate. Input de interação cancela com confirmação física.
        private bool AtualizarCeu22()
        {
            if (!ceu22.Ativo) return false;
            if (!IsSinglePlayer || !CampanhaPrincipalPausada || secondPlayer != null || deathScreen.BlocksGameplay)
            {
                // Os fluxos críticos (morte/rede/reset) não podem ficar presos
                // esperando uma vaga. A proteção de queda é reinicializada.
                bool voltou = VoltarDaAtividadeCeu22();
                CancelarCeu22();
                airbornePeak = player.transform.position.y;
                verticalSpeed = voltou ? -2.3f : -3.8f;
                grounded = voltou;
                return false;
            }
            if (Pressed(interact, TouchControl.Use))
            {
                if (VoltarDaAtividadeCeu22()) FinalizarCeu22(false, cancelado: true);
                else ShowWorldNotice(L("Landing area busy; keep flying.", "Ponto de retorno ocupado; continue voando."));
                return true;
            }
            if (Pressed(jump, TouchControl.Jump) && ceu22.Abrir())
            {
                PrepararParaquedas22();
                paraquedas22.SetActive(true);
                ShowWorldNotice(L("Parachute open. Steer to land.", "Paraquedas aberto. Direcione até pousar."));
            }
            float dt = Mathf.Min(Time.deltaTime, .1f);
            Vector2 entrada = Vector2.ClampMagnitude(MovementInput(), 1f);
            Vector3 direcao = Quaternion.Euler(0f, yaw, 0f) * new Vector3(entrada.x, 0f, entrada.y);
            Vector3 pos = player.transform.position;
            Vector3 deslocamento = direcao * (ceu22.Fase == CostaCeu22.Estado.Aberto ? 6f : 3f) * dt;
            // Mantém a atividade sobre o terreno do cais, dentro dos limites.
            Vector3 limite = pos + deslocamento;
            if (ceu22.Panoramico)
            {
                var curva = CostaCeu22.DerivaPanoramica(pos.x,pos.z,deslocamento.x,deslocamento.z);
                deslocamento.x = curva.X;
                deslocamento.z = curva.Z;
            }
            else if (limite.x < -48f || limite.x > -26f || limite.z < -57f || limite.z > -33f)
                deslocamento = Vector3.zero;
            deslocamento.y = ceu22.Passo(dt);
            verticalSpeed = ceu22.VelocidadeVertical;
            var colisao = AvancarCapsula(player, deslocamento, 0f);
            playerBody.Animate(HarborCharacter.Motion.Jump, progress: .52f);
            if ((colisao & CollisionFlags.Below) != 0)
            {
                var resultado = ceu22.Pousar();
                FinalizarCeu22(resultado == CostaCeu22.Fim.Aterrissou, cancelado: false);
            }
            else
                PositionCamera(false);
            return true;
        }

        private bool VoltarDaAtividadeCeu22()
        {
            for (int i = -1; i < 16; i++)
            {
                Vector3 ponto = partidaCeu22;
                if (i >= 0)
                {
                    float a = i * Mathf.PI * .25f;
                    float raio = i < 8 ? 1.5f : 3f;
                    ponto += new Vector3(Mathf.Cos(a) * raio, 0, Mathf.Sin(a) * raio);
                }
                if (!TemPisoDeRetomada(ponto + Vector3.up * .28f, out RaycastHit piso) ||
                    piso.collider.attachedRigidbody != null || !TemEspacoDeRetomada(piso.point + Vector3.up * .05f))
                    continue;
                player.enabled = false;
                player.transform.position = piso.point + Vector3.up * .05f;
                player.enabled = true;
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        private void FinalizarCeu22(bool bom, bool cancelado)
        {
            CancelarCeu22();
            grounded = true;
            verticalSpeed = -2.3f;
            airbornePeak = player.transform.position.y;
            ResetFootMotion();
            playerBody.Animate(HarborCharacter.Motion.Idle, snap: true);
            PositionCamera(false, true);
            ShowWorldNotice(cancelado ? L("Jump cancelled", "Salto cancelado") :
                bom ? L("Safe landing!", "Pouso seguro!") : L("Hard landing. Open earlier next time.", "Pouso forte. Abra mais cedo na próxima."));
        }

        private void CancelarCeu22()
        {
            ceu22.Cancelar();
            if (paraquedas22 != null) paraquedas22.SetActive(false);
        }

        private void ObservarManobra22(CostaVehicle veiculo, float delta)
        {
            if (!IsSinglePlayer || !CampanhaPrincipalPausada || secondPlayer != null || veiculo == null)
            { manobra22.Reset(); carroDaManobra22 = null; return; }
            if (carroDaManobra22 != veiculo)
            { manobra22.Reset(); carroDaManobra22 = veiculo; }
            Vector3 p = veiculo.Root.position;
            bool naRampa = CostaRampas.Altura(p, out _);
            Vector2 dano = veiculo.Damage;
            var estado = manobra22.Passo(naRampa, veiculo.PousoPendente,
                veiculo.Wrecked || veiculo.FuelBurning, p.x, p.z, Mathf.Max(dano.x, dano.y), delta);
            if (estado == CostaAcrobacia22.Resultado.Pouso)
            {
                if (!ReferenceEquals(contaDoRecordeDeSalto,jobs?.Account) || slotDoRecordeDeSalto!=CostaSlots.Atual)
                {
                    recordeDeSalto=default;
                    contaDoRecordeDeSalto=jobs?.Account;
                    slotDoRecordeDeSalto=CostaSlots.Atual;
                }
                float metros=manobra22.DistanciaDoVoo, segundos=manobra22.DuracaoDoVoo;
                bool recorde=recordeDeSalto.Registrar(metros);
                string resultado=L($"Clean jump · {metros:0.0} m · {segundos:0.0} s airborne",
                    $"Salto limpo · {metros:0.0} m · {segundos:0.0} s no ar");
                ShowWorldNotice(recorde ? resultado+L(" · Session best"," · Recorde da sessão") : resultado);
            }
            else if (estado == CostaAcrobacia22.Resultado.Impacto)
                ShowWorldNotice(L("Rough landing", "Pouso com impacto"));
        }
    }
}
