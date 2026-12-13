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
                default: return null;
            }
        }
    }
}
