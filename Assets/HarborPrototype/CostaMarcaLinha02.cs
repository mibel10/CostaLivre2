using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Só aparece ao aceitar um turno. As peças não têm corpo, sombra nem luz
    // adicional. Materiais reaproveitam a paleta e o descarte do HarborBlockout.
    internal sealed class CostaMarcaLinha02
    {
        private readonly Transform marca, medidor, caixa;
        private readonly GameObject setas;
        private readonly Transform[] cantos = new Transform[4];
        private int etapa = -1;

        internal CostaMarcaLinha02(HarborBlockout art, Transform pai)
        {
            Transform Grupo(string nome, Transform onde)
            {
                var grupo = new GameObject(nome).transform;
                grupo.SetParent(onde,false);
                return grupo;
            }
            var tinta = new Color(.09f,.82f,.72f);
            var claro = new Color(1f,.84f,.50f);
            var bloco = new MaterialPropertyBlock();
            Transform Peca(Transform pessoa, string nome, Vector3 pos, Vector3 tamanho, Color cor, bool luz)
            {
                var parte = art.Part(pessoa,PrimitiveType.Cube,nome,pos,tamanho,cor);
                Renderer r = parte.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (luz)
                {
                    r.sharedMaterial = art.RunningLightMaterial(r.sharedMaterial);
                    bloco.SetColor("_EmissionColor",cor * .85f);
                    r.SetPropertyBlock(bloco);
                }
                return parte.transform;
            }
            marca = Grupo("Linha 02 · ponto atual",pai);
            for (int i = 0; i < 4; i++)
            {
                var traco = Peca(marca,"Aro de azulejo",Vector3.zero,new(.76f,.026f,.105f),tinta,true);
                traco.localRotation = Quaternion.Euler(0,90f*i,0);
                cantos[i] = traco;
            }
            medidor = Peca(marca,"Confirmação",new(0,.018f,-.49f),new(1f,.025f,.125f),claro,true);
            setas = Grupo("Orientação da via",marca).gameObject;
            for (int s = -1; s <= 1; s+=2)
            {
                var ponta = Peca(setas.transform,"Seta no asfalto",new(s*.46f,.012f,.08f),
                    new(.25f,.032f,1.52f),claro,true);
                ponta.localRotation = Quaternion.Euler(0,-s*42f,0);
            }
            caixa = Grupo("Bolsa térmica",pai);
            Peca(caixa,"Isolamento",Vector3.zero,new(.405f,.29f,.22f),tinta,false);
            Peca(caixa,"Tampa",new(0,.167f,0),new(.425f,.056f,.246f),Color.white,false);
            Peca(caixa,"Fecho",new(.081f,.137f,-.127f),new(.052f,.103f,.018f),claro,false);
            Ocultar();
        }

        internal void Ocultar()
        {
            if (marca.gameObject.activeSelf) marca.gameObject.SetActive(false);
            if (caixa.gameObject.activeSelf) caixa.gameObject.SetActive(false);
        }

        internal void Mostrar(CostaLinha02 linha, bool buscandoCarro, Transform corpo, bool dePe)
        {
            bool carregar = linha.ComGelo && dePe && corpo != null && corpo.gameObject.activeInHierarchy;
            if (caixa.gameObject.activeSelf != carregar) caixa.gameObject.SetActive(carregar);
            if (carregar)
            {
                Quaternion giro = Quaternion.Euler(0,corpo.eulerAngles.y,0);
                caixa.SetPositionAndRotation(corpo.position + giro*new Vector3(0,1.03f,-.245f), giro);
            }
            bool via = linha.Assinado && linha.Atual == CostaLinha02.Turno.Giro;
            bool mostrar = !buscandoCarro;
            if (marca.gameObject.activeSelf != mostrar) marca.gameObject.SetActive(mostrar);
            if (!mostrar) return;
            int chave = !linha.Assinado ? 0 : (int)linha.Atual * 10 + linha.Etapa;
            if (etapa != chave)
            {
                etapa = chave;
                float rumo = via ? linha.Etapa switch { 1 => 0, 2 => -90, 3 => 180, _ => 90 } : 0;
                var p = linha.Destino;
                marca.SetPositionAndRotation(new(p.X,.071f,p.Z),Quaternion.Euler(0,rumo,0));
                setas.SetActive(via);
                for (int i = 0; i < cantos.Length; i++)
                    cantos[i].localPosition = cantos[i].localRotation * Vector3.forward * (via ? 1.44f : .64f);
            }
            bool progresso = linha.Espera > .015f;
            if (medidor.gameObject.activeSelf != progresso) medidor.gameObject.SetActive(progresso);
            if (progresso) medidor.localScale = new(linha.Espera,.025f,.125f);
        }
    }
}
