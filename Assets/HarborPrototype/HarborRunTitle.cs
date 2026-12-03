using UnityEngine;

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
            (jobs.Account.ultimoFrete == 1 || HasFreeCheckpoint || jobs.Account.checkpoint is CostaCheckpoint saved && saved.Valid(saved.node));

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
            titleCheckpointReady = RestaurarUltimoFrete(retomarSalvo: true) || RestoreAutoCheckpoint(notify: false);
            if (titleCheckpointReady)
                SetCursor(false);
        }

        private void PositionSavedTitleCamera()
        {
            if (car == null)
                playerBody.Animate(HarborCharacter.Motion.Idle);
            else if (car.IsBike)
                PositionBikeRider(car.Root.TransformPoint(car.GetSeatLocalOffset(0)));
            Vector3 focus = car == null || car.IsBike ? playerBody.Chest.position + Vector3.up * .17f
                : car.Root.position + Vector3.up * 1.16f;
            float arc = Mathf.Sin((Time.unscaledTime - titleShownAt) * .31f) * 9f;
            Vector3 offset = Quaternion.Euler(0, yaw + 55f + arc, 0) *
                new Vector3(0, .60f, car == null ? -3.4f : -6.3f);
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            distance = CameraClearance(focus, direction, distance, car);
            Vector3 position = focus + direction * distance;
            followCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            followCamera.fieldOfView = car == null ? 44f : 50f;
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
            if (!CanContinueTitle)
            {
                if (menu.DeployPage && IsSinglePlayer && !CanResume())
                    StartRun();
                else
                    ResumeRun();
                return;
            }
            if (!worldReady)
            {
                WithWorld(continueTitle, showLoading: false);
                return;
            }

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
