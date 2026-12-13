// Gerado por Tools/CostaCarros/atelie.py. Não altere os seletores à mão.
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh MalhaDoAtelie(string album, string modelo)
        {
            var partes = ConsultarAtelie(album, modelo);
            return partes != null && partes.Length == 1 ? partes[0].Malha : null;
        }

        private Mesh Talha(string nome, PrimitiveType forma, Vector3 tamanho)
        {
            switch (nome)
            {
                case "Hair base" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Raiz");
                case "Hair top volume" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Topete");
                case "Mecha lateral" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Risca");
                case "Coiffure" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Corte");
                case "Hair nape" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Nuca");
                case "Sobrancelha" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Sobrancelha");
                case "Cap crown" when forma == PrimitiveType.Sphere:
                case "Crown" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Gomos");
                case "Cap visor" when forma == PrimitiveType.Cube:
                case "Brim" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Pala");
                case "Cap emblem" when forma == PrimitiveType.Cube:
                case "Chest badge" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Brasao");
                case "Bucket crown" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Pescador");
                case "Bucket band" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("Figurino", "Faixa");
                case "Bucket brim" when forma == PrimitiveType.Cylinder:
                case "Brim" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("Figurino", "AbaCircular");
                case "Police helmet" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Capacete");
                case "Police visor" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Viseira");
                case "Lens" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Lente");
                case "Rim" when forma == PrimitiveType.Cube && tamanho.x < .2f:
                    return MalhaDoAtelie("Figurino", "Armacao");
                case "Temple arm" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Haste");
                case "Bridge" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Ponte");
                case "Chain pendant" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Figurino", "Pingente");
                case "Gold chain" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("Figurino", "Corrente");
                case "Watch band" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("Figurino", "Pulseira");
                case "Watch dial" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("Figurino", "Relogio");
                case "Bead" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Figurino", "Conta");
                case "Jacket body" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Oficina", "Jaqueta");
                case "Jacket body" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("Oficina", "Courino");
                case "Trouser fabric" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("Oficina", "Calca");
                case "Contrasting lapel" when forma == PrimitiveType.Cube:
                case "Jacket lapel" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Lapela");
                case "Collar facing" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Gola");
                case "Etiqueta de tecido da jaqueta" when forma == PrimitiveType.Cube:
                case "Side pocket" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Etiqueta");
                case "Pocket button" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Botao");
                case "Recessed front seam" when forma == PrimitiveType.Cube:
                case "Track stripe" when forma == PrimitiveType.Cube:
                case "Sling strap" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Pesponto");
                case "Jersey stripe" when forma == PrimitiveType.Cube:
                case "Jacket waist band" when forma == PrimitiveType.Cube:
                case "Pocket welt" when forma == PrimitiveType.Cube:
                case "Sling zip" when forma == PrimitiveType.Cube:
                case "Reflective back stripe" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Bainha");
                case "Belt strap" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Cinto");
                case "Belt buckle" when forma == PrimitiveType.Cube:
                case "Zipper pull" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Presilha");
                case "Sneaker upper" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("Oficina", "Tenis");
                case "Sneaker sole" when forma == PrimitiveType.Cube:
                case "Left sneaker sole" when forma == PrimitiveType.Cube:
                case "Right sneaker sole" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Sola");
                case "Canvas shell" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("Oficina", "Mochila");
                case "Crossbody bag" when forma == PrimitiveType.Capsule:
                case "Sling case" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("Oficina", "Bolsa");
                case "Front pocket" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Bolso");
                case "Waterproof back" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("Oficina", "Impermeavel");
                case "Folded hood" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("Oficina", "Capuz");
                case "Duty radio" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("Oficina", "Radio");
                case "Tree trunk" when forma == PrimitiveType.Cylinder && tamanho.x >= .24f:
                    return MalhaDoAtelie("CidadeFlora", "Tronco");
                case "Tree trunk" when forma == PrimitiveType.Cylinder && tamanho.x < .24f && Application.isMobilePlatform:
                case "Preview palm trunk" when forma == PrimitiveType.Cylinder && tamanho.x < .24f && Application.isMobilePlatform:
                    return MalhaDoAtelie("CidadeFlora", "CoqueiroMovel");
                case "Tree trunk" when forma == PrimitiveType.Cylinder && tamanho.x < .24f:
                case "Preview palm trunk" when forma == PrimitiveType.Cylinder && tamanho.x < .24f:
                    return MalhaDoAtelie("CidadeFlora", "Coqueiro");
                case "Tree crown" when forma == PrimitiveType.Sphere && tamanho.x >= 3f:
                    return MalhaDoAtelie("CidadeFlora", "Ipe");
                case "Tree crown" when forma == PrimitiveType.Sphere && tamanho.x < 3f:
                    return MalhaDoAtelie("CidadeFlora", "IpeGalho");
                case "Folhas costeiras" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFlora", "Folhagem");
                case "Terrace planter" when forma == PrimitiveType.Cube:
                case "Boulevard planter" when forma == PrimitiveType.Cube:
                case "Jardim da vila" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFlora", "Jardineira");
                case "Planter soil" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFlora", "Terra");
                case "Preview palm frond" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFlora", "PalmaMenu");
                case "Street lamp" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadePasseio", "Poste");
                case "Lamp column" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "PostePorto");
                case "Street lamp diffuser" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Difusor");
                case "Lamp head" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Lampada");
                case "Lamp arm" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Consolo");
                case "Gondola" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Gondola");
                case "Wheel footing" when forma == PrimitiveType.Cube:
                case "Base da exposição das marés" when forma == PrimitiveType.Cube:
                case "Park entry post" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "BaseRoda");
                case "Steel brace" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadePasseio", "Escora");
                case "Bandeirola de lona" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Bandeira");
                case "Brise de fim de tarde" when forma == PrimitiveType.Cube && tamanho.x >= tamanho.y:
                    return MalhaDoAtelie("CidadePasseio", "Brise");
                case "Brise de fim de tarde" when forma == PrimitiveType.Cube && tamanho.x < tamanho.y:
                    return MalhaDoAtelie("CidadePasseio", "Fuste");
                case "Quay maintenance plate" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Grade");
                case "Utility cover" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Tampao");
                case "Market stall" when forma == PrimitiveType.Cube:
                case "Banca de Dona Luzia" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Banca");
                case "Lift post" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Levantador");
                case "Workshop bench" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Bancada");
                case "Tire stack" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePasseio", "Pneu");
                case "Mooring bollard" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeDoca", "Cabeco");
                case "Estaca do antigo cais de Calado" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Estaca");
                case "Shipping container" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Container");
                case "Container corner" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Canto");
                case "Container top rail" when forma == PrimitiveType.Cube:
                case "Container base rail" when forma == PrimitiveType.Cube:
                case "Crane crossbar" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Longarina");
                case "Door locking bar" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Trava");
                case "Loose dock crate" when forma == PrimitiveType.Cube:
                case "Loose delivery crate" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Caixote");
                case "Caixa de lembranças" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Baul");
                case "Boia vermelha" when forma == PrimitiveType.Cube:
                case "Boia verde" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Boiote");
                case "Casco naufragado" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "CascoPartido");
                case "Costado partido" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Costado");
                case "Crane block" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Guincho");
                case "Crane top beam" when forma == PrimitiveType.Cube:
                case "Crane boom brace" when forma == PrimitiveType.Cube:
                case "Tirante do cais" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Trilho");
                case "Crane leg" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Trelica");
                case "Crane hoist" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Talha");
                case "Crane cable" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Corda");
                case "Roll-up shutter" when forma == PrimitiveType.Cube:
                case "Roof ventilation" when forma == PrimitiveType.Cube:
                case "Porta da vila" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Persiana");
                case "Telhado da vila" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Telhado");
                case "Casa da vila" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeDoca", "Casa");
                default: return null;
            }
        }
    }
}
