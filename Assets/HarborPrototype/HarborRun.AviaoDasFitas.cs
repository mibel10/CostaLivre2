using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static Vector3 MarcaDoAviao => CostaCity.EntradaDoParque(2) + new Vector3(0f,.042f,29f);
        private GameObject aviaoDasFitasVisual;
        private Mesh malhaDoAviao;
        private CostaAviaoDasFitas aviaoDasFitas;
        private CostaLedger.Account contaDoAviao;
        private int slotDoAviao;
        private Vector3 origemDoAviao;
        private float guardarAviaoEm;

        private bool ContextoDoAviao => Lazer22Livre && car == null && !pursuit && wantedLevel == 0 && !photoActive &&
            !trocandoSlot && !AberturaAtiva && !UsandoPlanoSolo && !BecoAtivo && !EventoSantaLuzAtivo &&
            !mototaxiDaMare.Ativo && !bandejaDoMorro.Ativa && player != null && jobs?.Account != null;

        private static bool JuntoDaMarcaDoAviao(Vector3 p)
        {
            Vector3 d = p - MarcaDoAviao;
            return Mathf.Abs(d.y) < .80f && Mathf.Abs(d.x) < .78f && Mathf.Abs(d.z) < 1.0f;
        }

        private void MontarMarcaDoAviao()
        {
            Vector3 p = MarcaDoAviao + new Vector3(1.23f,.95f,-.49f);
            harbor.Part(transform, PrimitiveType.Cube, "Placa de avião de papel", p, new(.76f,.29f,.07f),
                new Color(.10f,.27f,.31f));
            harbor.Part(transform, PrimitiveType.Cube, "Pé da placa de avião", p+Vector3.down*.51f, new(.08f,.88f,.08f),
                new Color(.18f,.27f,.29f));
            harbor.Sign("AVIÃO DE PAPEL", p + Vector3.back*.041f, .060f, new Color(.93f,.90f,.71f));
        }

        private string DicaDoAviao(Vector3 p, string usar)
        {
            if (!JuntoDaMarcaDoAviao(p) || !ContextoDoAviao || !grounded || Sliding || rollClock > 0f) return "";
            return textoConducao.Acao(usar, aviaoDasFitas.Ativo && !aviaoDasFitas.Pousou
                ? L("Recall paper plane","Recolher o avião")
                : crouching ? L("Short throw · Aim at the mosaic","Voo curto · Mire no mosaico") :
                    L("Long throw · Crouch for short","Voo longo · Agache para voo curto"));
        }

        private bool UsarAviaoDasFitas()
        {
            Vector3 p = player.transform.position;
            if (!JuntoDaMarcaDoAviao(p) || !ContextoDoAviao || !grounded || Sliding || rollClock > 0f) return false;
            if (aviaoDasFitas.Ativo && !aviaoDasFitas.Pousou)
            {
                EncerrarAviaoDasFitas();
                return true;
            }
            Vector3 frente = Quaternion.Euler(0f,yaw,0f) * Vector3.forward;
            if (!aviaoDasFitas.Lançar(frente.x,frente.z,crouching))
            {
                ShowWorldNotice(L("Face the round mosaic at the end of the path.",
                    "Olhe para o mosaico redondo no fim da alameda."));
                return true;
            }
            if (aviaoDasFitasVisual == null) MontarAviaoDasFitas();
            contaDoAviao = jobs.Account;
            slotDoAviao = CostaSlots.Atual;
            origemDoAviao = new(p.x,MarcaDoAviao.y,p.z);
            guardarAviaoEm = 0f;
            aviaoDasFitasVisual.SetActive(true);
            aviaoDasFitasVisual.transform.rotation = Quaternion.LookRotation(frente);
            PosicionarAviaoDasFitas();
            return true;
        }

        private void MontarAviaoDasFitas()
        {
            aviaoDasFitasVisual = new GameObject("Avião de papel do Parque das Fitas");
            aviaoDasFitasVisual.transform.SetParent(transform,false);
            malhaDoAviao = new Mesh { name = "Avião de papel local" };
            Vector3 a = new(0,.09f,.31f), b = new(-.30f,0,-.23f), c = new(0,-.03f,-.18f), d = new(.30f,0,-.23f);
            malhaDoAviao.vertices = new[] { a,b,c,d,a,b,c,d };
            malhaDoAviao.triangles = new[] { 0,2,1,0,3,2,4,5,6,4,6,7 };
            malhaDoAviao.RecalculateNormals();
            aviaoDasFitasVisual.AddComponent<MeshFilter>().sharedMesh = malhaDoAviao;
            var r = aviaoDasFitasVisual.AddComponent<MeshRenderer>();
            r.sharedMaterial = harbor.MaterialDeCena(new Color(.95f,.91f,.78f));
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void PosicionarAviaoDasFitas()
        {
            var v = aviaoDasFitas.Posição;
            aviaoDasFitasVisual.transform.position = origemDoAviao + new Vector3(v.X,v.Y,v.Z);
        }

        private void AtualizarAviaoDasFitas()
        {
            if (!aviaoDasFitas.Ativo) return;
            if (!ContextoDoAviao || !ReferenceEquals(contaDoAviao,jobs.Account) || slotDoAviao != CostaSlots.Atual ||
                (player.transform.position - MarcaDoAviao).sqrMagnitude > 18f*18f)
            {
                EncerrarAviaoDasFitas();
                return;
            }
            if (aviaoDasFitas.Pousou)
            {
                if (Time.unscaledTime >= guardarAviaoEm) EncerrarAviaoDasFitas();
                return;
            }
            aviaoDasFitas.Avancar(Time.deltaTime);
            PosicionarAviaoDasFitas();
            if (!aviaoDasFitas.Pousou) return;
            guardarAviaoEm = Time.unscaledTime + 3.2f;
            Vector3 d = origemDoAviao - MarcaDoAviao;
            float erro = aviaoDasFitas.ErroDoCentro(d.x,d.z);
            ShowWorldNotice(erro < 1.20f ? L("Landed on the mosaic!", "Pousou no mosaico!") :
                L($"{erro:F1} m from the center", $"{erro:F1} m do centro"));
        }

        private void EncerrarAviaoDasFitas()
        {
            aviaoDasFitas.Recolher();
            contaDoAviao = null;
            if (aviaoDasFitasVisual != null) aviaoDasFitasVisual.SetActive(false);
        }
    }
}
