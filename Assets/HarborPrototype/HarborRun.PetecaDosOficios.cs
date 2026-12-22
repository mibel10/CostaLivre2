using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;
using Peteca = CostaLivre.CostaPetecaDosOficios;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Peteca petecaDosOficios;
        private Transform cenaDaPeteca;
        private CostaLedger.Account contaDaPeteca;
        private int slotDaPeteca;

        private bool MundoDaPeteca => Lazer22Livre && LazerExclusivoDisponivel(LazerAtividade.Peteca) && !BecoAtivo && !EventoSantaLuzAtivo && car == null && !photoActive && !usandoJet &&
            !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && !worldLoadFailed && !pursuit &&
            wantedLevel == 0 && arsenal?.Armed == false && jobs?.Account != null;

        private bool ProntoParaPeteca => cenaDaPeteca != null && MundoDaPeteca && grounded && !Sliding && rollClock <= 0f;

        private string DicaPeteca(Vector3 p,string usar)
        {
            if (!Peteca.NaPraca(p.x,p.y,p.z) || !ProntoParaPeteca ||
                !petecaDosOficios.EmAlcance(Time.time,p.x,p.y,p.z)) return "";
            if (!petecaDosOficios.Ativa) return textoConducao.Acao(usar,L("Play shuttlecock","Jogar peteca"));
            return petecaDosOficios.HoraDoToque(Time.time)
                ? textoConducao.Acao(usar,L("Tap the shuttlecock!","Rebata a peteca!")) : "";
        }

        private bool UsarPeteca()
        {
            Vector3 p = player.transform.position;
            if (!Peteca.NaPraca(p.x,p.y,p.z) || !ProntoParaPeteca ||
                !petecaDosOficios.EmAlcance(Time.time,p.x,p.y,p.z)) return false;
            if (!petecaDosOficios.Ativa)
            {
                petecaDosOficios.Iniciar(Time.time,Time.frameCount);
                contaDaPeteca = jobs.Account;
                slotDaPeteca = CostaSlots.Atual;
                ShowWorldNotice(L("Follow the shuttlecock. Tap Use as it comes down.",
                    "Acompanhe a peteca. Use a ação quando ela estiver descendo."));
                return true;
            }
            if (!petecaDosOficios.Tocar(Time.time,p.x,p.y,p.z)) return true;
            effects?.PlayWithPitch(CostaEffects.Cue.Equip, .21f, 1.21f);
            int n = petecaDosOficios.Toques;
            if (n >= Peteca.Total) EncerrarPeteca();
            ShowWorldNotice(n >= Peteca.Total ? L("Shuttlecock · 10 taps without dropping it!",
                "Peteca · 10 toques sem deixar cair!") : L($"Shuttlecock · {n}/10", $"Peteca · {n}/10"));
            return true;
        }

        private void MontarPetecaDosOficios()
        {
            var baseDaPeteca = new Vector3(Peteca.X,Peteca.Y,Peteca.Z);
            // Cestinho baixo, de cenário: não muda a navegação da praça.
            harbor.Part(transform,PrimitiveType.Cylinder,"Cesto da peteca",baseDaPeteca+Vector3.up*.135f,
                new(.43f,.135f,.43f),new Color(.55f,.30f,.13f));
            cenaDaPeteca = new GameObject("Peteca da Praça dos Ofícios").transform;
            cenaDaPeteca.SetParent(transform,false);
            harbor.Part(cenaDaPeteca,PrimitiveType.Sphere,"Base da peteca",Vector3.zero,
                new(.12f,.09f,.12f),new Color(.93f,.47f,.21f));
            for (int i = 0; i < 3; ++i)
            {
                float a = i * (Mathf.PI * 2f / 3f);
                var d = new Vector3(Mathf.Cos(a),0f,Mathf.Sin(a));
                var pena = harbor.Part(cenaDaPeteca,PrimitiveType.Cube,"Pena da peteca",d*.027f+Vector3.up*.115f,
                    new(.037f,.18f,.032f),new Color(.99f,.85f,.44f));
                pena.transform.localRotation = Quaternion.FromToRotation(Vector3.up,Vector3.up+d*.29f);
                pena.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            PosicionarPetecaDosOficios();
        }

        private void PosicionarPetecaDosOficios()
        {
            if (cenaDaPeteca == null) return;
            var p = petecaDosOficios.Posicao(Time.time);
            cenaDaPeteca.localPosition = new Vector3(p.x,p.y,p.z);
            cenaDaPeteca.localRotation = !petecaDosOficios.Ativa ? Quaternion.identity :
                Quaternion.Euler(0f,Time.time*240f % 360f,16f);
        }

        private void AtualizarPetecaDosOficios()
        {
            if (!petecaDosOficios.Ativa) return;
            if (player == null || !ReferenceEquals(contaDaPeteca, jobs?.Account) || slotDaPeteca != CostaSlots.Atual)
            {
                EncerrarPeteca();
                return;
            }
            if (!MundoDaPeteca)
            {
                bool pausaDaPartida = ((inMenu && pauseMenu) || overlay == FieldOverlay.Map) &&
                    IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null && worldReady && enteredRun &&
                    !trocandoSlot && !worldLoadFailed && !aplicativoSuspenso && !deathScreen.BlocksGameplay &&
                    car == null && !pursuit && wantedLevel == 0;
                if (!pausaDaPartida) EncerrarPeteca();
                return;
            }
            Vector3 p = player.transform.position;
            if (!Peteca.NaPraca(p.x,p.y,p.z)) { EncerrarPeteca(); return; }
            if (petecaDosOficios.ChegouAoChao(Time.time))
            {
                int n = petecaDosOficios.Toques;
                EncerrarPeteca();
                ShowWorldNotice(L($"Shuttlecock fell · {n} taps", $"A peteca caiu · {n} toques"));
                return;
            }
            PosicionarPetecaDosOficios();
        }

        private void EncerrarPeteca()
        {
            if (!petecaDosOficios.Ativa && contaDaPeteca == null) return;
            petecaDosOficios.Parar();
            contaDaPeteca = null;
            PosicionarPetecaDosOficios();
        }
    }
}
