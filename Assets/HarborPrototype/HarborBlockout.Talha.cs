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
                case "Seat upholstered base" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Poltrona");
                case "Upholstered back" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Concha");
                case "Chair frame" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Estribo");
                case "Low sofa" when forma == PrimitiveType.Cube:
                case "Upholstered bench" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Sofa");
                case "Bench back" when forma == PrimitiveType.Cube:
                case "Sofa back" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Duplo");
                case "Pillow" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Travesseiro");
                case "Medical mattress" when forma == PrimitiveType.Cube && tamanho.z > 1f:
                case "Fabric cushion" when forma == PrimitiveType.Cube && tamanho.z > 1f:
                    return MalhaDoAtelie("CidadeMobiliario", "Colchao");
                case "Fabric cushion" when forma == PrimitiveType.Cube && tamanho.z <= 1f:
                    return MalhaDoAtelie("CidadeMobiliario", "Almofada");
                case "Platform bed" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Cama");
                case "Headboard" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Cabeceira");
                case "Bed base" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "MacaClinica");
                case "Rodízios da cama hospitalar" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Rodizio");
                case "Cafe chair" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "SemEncosto");
                case "Cafe table" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "MesaCafe");
                case "Cafe table pedestal" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "PeCentral");
                case "Cup" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeMobiliario", "Xicara");
                case "Low visitor table" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Mesinha");
                case "Work surface" when forma == PrimitiveType.Cube:
                case "Service desk" when forma == PrimitiveType.Cube:
                case "Computer display table" when forma == PrimitiveType.Cube:
                case "Mesa do mosaico" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Escrivaninha");
                case "Visitor brochures" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Folheto");
                case "Reception rug" when forma == PrimitiveType.Cube:
                case "Tapete personalizável" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMobiliario", "Tapete");
                case "Bedside cabinet" when forma == PrimitiveType.Cube:
                case "Oak side cabinet" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Criado");
                case "Tool drawers" when forma == PrimitiveType.Cube:
                case "Work bench" when forma == PrimitiveType.Cube:
                case "Bancada personalizável da garagem" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Ferramentas");
                case "Records and stock shelving" when forma == PrimitiveType.Cube:
                case "Upper cabinet" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Estante");
                case "Exhibition cabinet" when forma == PrimitiveType.Cube:
                case "Display cabinet" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Vitrine");
                case "Storage trays" when forma == PrimitiveType.Cube:
                case "Spare parts bins" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Gaveta");
                case "Display shelf" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Prateleira");
                case "Counter stone top" when forma == PrimitiveType.Cube:
                case "Countertop" when forma == PrimitiveType.Cube:
                case "Shelf rail" when forma == PrimitiveType.Cube:
                case "Workbench steel top" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Tampo");
                case "Morning stock" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Estoque");
                case "Service counter" when forma == PrimitiveType.Cube:
                case "Visitor counter" when forma == PrimitiveType.Cube:
                case "Loot exchange counter" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Balcao");
                case "Street opening sign" when forma == PrimitiveType.Cube:
                case "Exhibition divider panel" when forma == PrimitiveType.Cube:
                case "Facade sign panel" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Painel");
                case "Loot exchange awning" when forma == PrimitiveType.Cube:
                case "Entry canopy" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Sanefa");
                case "Caixa eletrônico" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Caixa");
                case "Reading lamp" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Abajur");
                case "Pendant housing" when forma == PrimitiveType.Cube && tamanho.x < .75f:
                case "Ceiling luminaire" when forma == PrimitiveType.Cube && tamanho.x < .75f:
                    return MalhaDoAtelie("CidadeLoja", "Arandela");
                case "Ceiling luminaire" when forma == PrimitiveType.Cube && tamanho.x >= .75f:
                    return MalhaDoAtelie("CidadeLoja", "Calha");
                case "Keyboard" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Teclado");
                case "Monitor" when forma == PrimitiveType.Cube:
                case "Patient monitor" when forma == PrimitiveType.Cube:
                case "Computer display" when forma == PrimitiveType.Cube:
                case "Public information terminal" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Expositor");
                case "Computer panel" when forma == PrimitiveType.Cube:
                case "Visor do caixa" when forma == PrimitiveType.Cube:
                case "Painel do mosaico" when forma == PrimitiveType.Cube:
                case "Exhibit frame" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "PainelPC");
                case "Powered display" when forma == PrimitiveType.Cube:
                case "Exhibit panel" when forma == PrimitiveType.Cube:
                case "Mounted canvas" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Tela");
                case "Light switch" when forma == PrimitiveType.Cube:
                case "Elevator call button" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Liga");
                case "Device stand" when forma == PrimitiveType.Cube:
                case "Artifact mount" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "Suporte");
                case "Sculpture" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeMuseu", "FlorDaMare");
                case "Ceramic vessel" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("CidadeMuseu", "Anfora");
                case "Pedestal do núcleo" when forma == PrimitiveType.Cube:
                case "Exhibit plinth" when forma == PrimitiveType.Cube:
                case "Museum plinth" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMuseu", "Pedestal");
                case "Núcleo Cintilante" when forma == PrimitiveType.Sphere:
                case "Núcleo entregue" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeMuseu", "Nucleo");
                case "Aro da exposição" when forma == PrimitiveType.Cube:
                case "Faixa de luz do núcleo" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMuseu", "AroExpositor");
                case "Peça prismática" when forma == PrimitiveType.Sphere:
                case "Jewellery display" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeMuseu", "Joia");
                case "Peça prismática" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMuseu", "Prisma");
                case "Mirror frame" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMuseu", "Espelho");
                case "Room door" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "PortaInterna");
                case "Hinged entrance leaf" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "PortaDoEdificio");
                case "Property entrance" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "Portao");
                case "Room lever" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "Macaneta");
                case "Stair rail" when forma == PrimitiveType.Cube:
                case "Stairwell guard" when forma == PrimitiveType.Cube:
                case "Cab rail" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "Corrimao");
                case "Revolving spindle" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeFerragens", "Mastro");
                case "Revolving glass wings" when forma == PrimitiveType.Cube:
                case "Left sliding glass" when forma == PrimitiveType.Cube:
                case "Right sliding glass" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "VidroCortado");
                case "Garage shutter" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "PersianaOficina");
                case "Lift landing gate" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "PortaElevador");
                case "Cab controls" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "PainelCabine");
                case "Cab rear wall" when forma == PrimitiveType.Cube && tamanho.x >= tamanho.z:
                case "Cab side wall" when forma == PrimitiveType.Cube && tamanho.x >= tamanho.z:
                    return MalhaDoAtelie("CidadeFerragens", "Cabine");
                case "Cab rear wall" when forma == PrimitiveType.Cube && tamanho.x < tamanho.z:
                case "Cab side wall" when forma == PrimitiveType.Cube && tamanho.x < tamanho.z:
                    return MalhaDoAtelie("CidadeFerragens", "CabineLado");
                case "Cab ceiling" when forma == PrimitiveType.Cube:
                case "Cab platform" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "CabineTeto");
                case "Base do monitor" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "SuporteTela");
                case "Metal entry column" when forma == PrimitiveType.Cube:
                case "Upper facade mullion" when forma == PrimitiveType.Cube:
                case "Lift jamb" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "Pilar");
                case "Stone window base" when forma == PrimitiveType.Cube:
                case "Stone window lintel" when forma == PrimitiveType.Cube:
                case "Lift header" when forma == PrimitiveType.Cube:
                case "Workshop fascia" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "Friso");
                case "Stone window jamb" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFerragens", "Moldura");
                default: return null;
            }
        }
    }
}
