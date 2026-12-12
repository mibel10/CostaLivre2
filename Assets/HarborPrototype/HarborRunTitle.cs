using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private const float TitleBlendSeconds = .72f;
        private System.Action continueTitle, restartTitle;
        private bool titleCheckpointChecked, titleCheckpointReady, titleCheckpointVisible;
        private float titleContinueAt = -1f;
        private Pose titleExitCamera, titleGameplayCamera;
        private float titleExitFov, titleGameplayFov;

        private bool HasTitleCheckpoint => !enteredRun && !worldLoadFailed && !jobs.InProgress &&
            CostaSlots.Continuacao(jobs.Account).Ponto != null;

        private bool CanContinueTitle => HasTitleCheckpoint &&
            (!worldReady || IsSinglePlayer && titleCheckpointReady);

        private bool TitleContinuing => titleContinueAt >= 0f;

        private float TitleContinueProgress =>
            Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - titleContinueAt) / TitleBlendSeconds);

        private void PrepareTitleCheckpoint()
        {
            if (titleCheckpointChecked || !worldReady || !IsSinglePlayer || !HasTitleCheckpoint)
                return;

            titleCheckpointChecked = true;
            titleCheckpointReady = RestoreCheckpoint(notify: false,
                livre: CostaSlots.Continuacao(jobs.Account).Modo == CostaSlots.Retomada.Livre, capturarCursor: false);
            if (titleCheckpointReady)
                SetCursor(false);
        }

        private int CapituloDoFundo
        {
            get
            {
                var progresso = jobs?.Account?.campaign;
                if (string.IsNullOrEmpty(progresso?.node))
                    return 1;
                var atual = session?.Campaign?.Current(progresso);
                return atual != null && atual.id == progresso.node ? Mathf.Clamp(atual.act, 1, 4) : 1;
            }
        }

        private CostaVehicle vitrineDaCapa;
        private int modeloEmExibicao = -1;

        private void MostrarGaragemDaCapa(bool visivel)
        {
            if (!visivel)
            {
                menu.ModeloDaCapa = null;
                menu.VeiculoExibido = -1;
                vitrineDaCapa?.Root.gameObject.SetActive(false);
                return;
            }

            int indice = menu.FavoritoDaCapa;
            if ((uint)indice >= (uint)cars.Length || (jobs.Account.ownedVehicles & (1 << indice)) == 0)
                indice = FindFirstOwnedVehicle();
            if (indice < 0) indice = 8;
            if (modeloEmExibicao != indice)
            {
                if (vitrineDaCapa != null)
                {
                    vitrineDaCapa.Root.gameObject.SetActive(false);
                    foreach (var filtro in vitrineDaCapa.Root.GetComponentsInChildren<MeshFilter>(true))
                        harbor.ReleaseModel(filtro.sharedMesh);
                    Destroy(vitrineDaCapa.Root.gameObject);
                }
                var modelo = cars[indice];
                vitrineDaCapa = new CostaVehicle(harbor, transform, new Vector3(65.5f, 0, 59f), 162,
                    modelo.OriginalPaint, style: modelo.VisualStyle, preview: true);
                modeloEmExibicao = indice;
            }
            vitrineDaCapa.Root.gameObject.SetActive(true);
            vitrineDaCapa.ApplyBuild(jobs.Account.mods[indice]);
            vitrineDaCapa.SetRunningLights(HarborDaylight.CityNight(menu.HoraDaGaragem));
            menu.VeiculoExibido = indice;
            if (CostaDealership.FindListing(indice, out var ficha))
                menu.ModeloDaCapa = ficha.Name;
            Vector3 foco = vitrineDaCapa.Root.position + Vector3.up * .85f;
            Vector3 olho = foco + new Vector3(-5.35f, 1.12f, -4.6f);
            Quaternion rotacao = Quaternion.LookRotation(foco - olho);
            float deslocamento = Mathf.Clamp(followCamera.aspect * 8f, 9, 18);
            followCamera.transform.SetPositionAndRotation(olho, rotacao * Quaternion.Euler(-2, -deslocamento, 0));
            followCamera.fieldOfView = 41f;
        }

        private void PositionSavedTitleCamera()
        {
            if (car == null)
                playerBody.Animate(HarborCharacter.Motion.Idle);
            else if (car.IsBike)
                PositionBikeRider(car.Root.TransformPoint(car.GetSeatLocalOffset(0)));
            Vector3 focus = car == null || car.IsBike ? playerBody.Chest.position + Vector3.up * .17f
                : car.Root.position + Vector3.up * 1.16f;
            int capitulo = CapituloDoFundo;
            float arc = Mathf.Sin((Time.unscaledTime - titleShownAt) * .31f) * 9f;
            float angulo = capitulo switch { 2 => 36f, 3 => 68f, 4 => 43f, _ => 55f };
            Vector3 offset = Quaternion.Euler(0, yaw + angulo + arc, 0) *
                new Vector3(0, .60f, car == null ? -3.4f : -6.3f);
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            distance = CameraClearance(focus, direction, distance, car);
            Vector3 position = focus + direction * distance;
            followCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            followCamera.fieldOfView = (car == null ? 44f : 50f) - (capitulo - 1) * 1.5f;
        }

        private void RestartFromTitle()
        {
            if (CanContinueTitle)
                skipCheckpointOnStart = true;
            deploy();
        }

        private void ContinueFromTitle()
        {
            if (TitleContinuing)
                return;
            if (!PodeTrocarSlot)
            {
                if (CanResume())
                    ResumeRun();
                return;
            }
            if (!worldReady)
            {
                WithWorld(continueTitle);
                return;
            }

            if (!PodeAbrirSlot())
                return;
            var retomada = CostaSlots.Continuacao(jobs.Account);
            if (retomada.Modo == CostaSlots.Retomada.Nenhuma || retomada.Modo == CostaSlots.Retomada.Campanha && retomada.Ponto == null)
            {
                EntrarNaCampanha();
                return;
            }
            if (retomada.Modo == CostaSlots.Retomada.Frete)
            {
                if (RestaurarUltimoFrete(retomarSalvo: true))
                {
                    menu.AvisarNoInicio("");
                    enteredRun = true;
                    skipCheckpointOnStart = false;
                    ResumeRun(restored: true);
                }
                else
                {
                    menu.AvisarNoInicio(L("Could not resume Last Delivery. Try again or select another save.",
                        "Não foi possível retomar Último Frete. Tente de novo ou selecione outro save."));
                }
                return;
            }
            PrepareTitleCheckpoint();
            if (!titleCheckpointReady)
            {
                menu.AvisarNoInicio(L("Could not restore this save. Select another slot or try again.",
                    "Não foi possível retomar este save. Escolha outro slot ou tente novamente."));
                titleCheckpointChecked = false;
                return;
            }
            menu.AvisarNoInicio("");
            titleExitCamera = new Pose(followCamera.transform.position, followCamera.transform.rotation);
            titleExitFov = followCamera.fieldOfView;
            PositionCamera(false, true);
            titleGameplayCamera = new Pose(followCamera.transform.position, followCamera.transform.rotation);
            titleGameplayFov = followCamera.fieldOfView;
            if (!titleCheckpointVisible)
            {
                titleExitCamera = titleGameplayCamera;
                titleExitFov = titleGameplayFov;
            }
            MostrarGaragemDaCapa(false);
            titleContinueAt = Time.unscaledTime;
            ApplyWorldHour();
            TickTitleContinue();
        }

        private bool TickTitleContinue()
        {
            if (!TitleContinuing)
                return false;
            if (!Application.isFocused)
                return true;
            float blend = TitleContinueProgress;
            if (blend >= 1f)
            {
                titleContinueAt = -1f;
                titleCheckpointVisible = false;
                skipCheckpointOnStart = false;
                enteredRun = true;
                ResumeRun(restored: true);
                if (CostaSlots.Continuacao(jobs.Account).Modo == CostaSlots.Retomada.Campanha &&
                    session.Campaign != null && jobs.Account.campaign?.node != null)
                    transitions.Begin(L("Previously in Costa Livre", "Antes, em Costa Livre"), 4.8f, .12f,
                        session.Campaign.ResumoDoCapitulo(jobs.Account.campaign));
                return true;
            }

            followCamera.transform.SetPositionAndRotation(
                Vector3.Lerp(titleExitCamera.position, titleGameplayCamera.position, blend),
                Quaternion.Slerp(titleExitCamera.rotation, titleGameplayCamera.rotation, blend));
            followCamera.fieldOfView = Mathf.Lerp(titleExitFov, titleGameplayFov, blend);
            city.Animate(followCamera.transform.position, followCamera.farClipPlane, title: true);
            return true;
        }
    }
}
