// Gerado por Tools/CostaCarros/atelie.py. Não altere os seletores à mão.
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal Mesh MalhaDoAtelie(string album, string modelo)
        {
            var partes = ConsultarAtelie(album, modelo);
            return partes != null && partes.Length == 1 ? partes[0].Malha : null;
        }

        internal Mesh Talha(string nome, PrimitiveType forma, Vector3 tamanho)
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
                case "Tronco de amendoeira" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFlora", "AmendoeiraTronco");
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
                    return MalhaDoAtelie("CidadeLoja", "Estante");
                case "Upper cabinet" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLoja", "ArmarioAereo");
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
                case "Display pedestal" when forma == PrimitiveType.Cube:
                case "Bullion display" when forma == PrimitiveType.Cube:
                case "Gems display" when forma == PrimitiveType.Cube:
                case "Data module display" when forma == PrimitiveType.Cube:
                case "Records display" when forma == PrimitiveType.Cube:
                case "Artifact display" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "ColunaDoAcervo");
                case "Loot display tray" when forma == PrimitiveType.Cube:
                case "Tray" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "SuporteDeCetim");
                case "Gold watch strap" when forma == PrimitiveType.Cube:
                case "Watch band" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "PulseiraDoRelogio");
                case "Gold watch" when forma == PrimitiveType.Cylinder:
                case "Watch movement" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeMostruario", "MostradorAtlantico");
                case "Watch face" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeMostruario", "VinteQuatroHoras");
                case "Watch hands" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "Ponteiro");
                case "Silverware" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("CidadeMostruario", "Cutelaria");
                case "Cutlery handle" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "CaboDePrata");
                case "Cutlery bowl" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeMostruario", "ConchaDePrata");
                case "Silver tray" when forma == PrimitiveType.Capsule:
                    return MalhaDoAtelie("CidadeMostruario", "Prataria");
                case "Painting frame" when forma == PrimitiveType.Cube:
                case "Picture frame" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "MolduraDourada");
                case "Painted canvas" when forma == PrimitiveType.Cube:
                case "Canvas" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "Barcos");
                case "Painted skyline" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "Casarios");
                case "Historic vase" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeMostruario", "Porcelana");
                case "Artifact" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeMostruario", "TalhaEmBarro");
                case "Ceramic neck" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeMostruario", "BocaDoVaso");
                case "Collectible coin" when forma == PrimitiveType.Cylinder:
                case "Coin relief" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeMostruario", "Dobloes");
                case "Diamond" when forma == PrimitiveType.Cube:
                case "Ruby" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "Lapidacao");
                case "Gems" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeMostruario", "JoiaDaVitrine");
                case "Bullion" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "Lingote");
                case "Records" when forma == PrimitiveType.Cube:
                case "StealthValuable" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeMostruario", "Cedulas");
                case "Cash register" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Registradora");
                case "Station safe box" when forma == PrimitiveType.Cube:
                case "VIP vault box" when forma == PrimitiveType.Cube:
                case "StealthSafe" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Cofre");
                case "Pharmacy lockbox" when forma == PrimitiveType.Cube:
                case "Lottery cash case" when forma == PrimitiveType.Cube:
                case "Marked case" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Caixeta");
                case "Maleta de evidências" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Pasta");
                case "Safe dial" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeEletronicos", "Catraca");
                case "Perfume bottle" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "VidroDePerfume");
                case "Perfume cap" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "TampaDoPerfume");
                case "Latch" when forma == PrimitiveType.Cube:
                case "Gold band" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "FechoMetalico");
                case "Laptop keyboard" when forma == PrimitiveType.Cube:
                case "Notebook base" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "BaseNotebook");
                case "Laptop screen" when forma == PrimitiveType.Cube:
                case "Notebook lid" when forma == PrimitiveType.Cube:
                case "ATM screen" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "TelaNotebook");
                case "Camera body" when forma == PrimitiveType.Cube:
                case "Digital camera" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "CorpoDeCamera");
                case "Camera lens" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeEletronicos", "Objetiva");
                case "Graphics board" when forma == PrimitiveType.Cube:
                case "Graphics card" when forma == PrimitiveType.Cube:
                case "Data module" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Placa");
                case "Graphics fan" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeEletronicos", "Turbina");
                case "Control cabinet" when forma == PrimitiveType.Cube:
                case "Quadro isolado do palco" when forma == PrimitiveType.Cube:
                case "Maré de Virada · quadro elétrico" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Comando");
                case "ATM pedestal" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Terminal");
                case "ATM keypad" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "Teclas");
                case "Heist door" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "PortaDoCasarao");
                case "Bedroom bed" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "CamaDoCasarao");
                case "Sofa cover" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "SofaDaSala");
                case "Table cover" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "MesaDaSala");
                case "Dresser cover" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "ComodaDaSala");
                case "Robbery counter" when forma == PrimitiveType.Cube:
                case "Balcão do comércio" when forma == PrimitiveType.Cube:
                case "Fashion shop counter" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "BalcaoDeLoja");
                case "Wardrobe" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "GuardaRoupa");
                case "Robbery awning" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEletronicos", "ToldoDeLona");
                case "SideJobBeacon" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeTransito", "Chegada");
                case "Wing support" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "ColunaDaAsa");
                case "Wing blade" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "Aerofolio");
                case "Hood intake" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "EntradaDeAr");
                case "Exhaust tip" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeAcessorios", "Ponteira");
                case "Body stripe" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "FaixaDaOficina");
                case "Faixa da equipe da orla" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "BrasaoNaPorta");
                case "Acabamento da soleira" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "Soleira");
                case "Cordão do retrovisor" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "Cordao");
                case "Pingente" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeAcessorios", "SolDoEspelho");
                case "Cabin seat" when forma == PrimitiveType.Cube:
                case "Almofada do banco" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "AssentoConcha");
                case "Seat back" when forma == PrimitiveType.Cube:
                case "Encosto do banco" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "EncostoConcha");
                case "Apoio de cabeça" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "TravesseiroDoBanco");
                case "Revestimento interno da porta" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "ForroDaPorta");
                case "Painel do sedã" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "PainelCurvo");
                case "Console central" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "ConsoleCurvo");
                case "Mostrador analógico" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "Ponteiros");
                case "Raio do volante" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "CuboDoVolante");
                case "Placa de identificação da orla" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "PlacaDaOrla");
                case "Underglow neon" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "SoleirasDeLuz");
                case "Nitro canister" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeAcessorios", "Cilindro");
                case "Gang bandana" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeAcessorios", "Bandana");
                case "Temporary roadwork" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "Obras");
                case "Delivery trolley" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "Carrinho");
                case "Reflective incident marker" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "Alerta");
                case "Signal pole" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "PosteDoSinal");
                case "Signal housing" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "Semaforo");
                case "Sinal de pedestres" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "Pedestres");
                case "Traffic signal lens" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTransito", "FocoDoSinal");
                case "Goalpost" when forma == PrimitiveType.Cube:
                case "Gym post" when forma == PrimitiveType.Cube:
                case "Hoop post" when forma == PrimitiveType.Cube:
                case "Flag pole" when forma == PrimitiveType.Cube:
                case "Coluna da marquise" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Trave");
                case "Crossbar" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Travessao");
                case "Sideboard" when forma == PrimitiveType.Cube:
                case "Course side wall" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Tapume");
                case "Course end wall" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "PlacaDeFundo");
                case "Spectator rail" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Alambrado");
                case "Gate post" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "PosteDaProva");
                case "Gate bar" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "PortalDaProva");
                case "Flag" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "BandeiraDaEquipe");
                case "Team marker" when forma == PrimitiveType.Cylinder:
                case "Ball indicator" when forma == PrimitiveType.Cylinder:
                case "Checkpoint" when forma == PrimitiveType.Cylinder:
                case "Portão dos telhados" when forma == PrimitiveType.Cylinder:
                case "Sinal do golpe" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeEsporte", "MarcaDoTime");
                case "Low gravity launch zone" when forma == PrimitiveType.Cylinder:
                case "Arena launch zone" when forma == PrimitiveType.Cylinder:
                case "Flag delivery zone" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeEsporte", "Impulso");
                case "Safe arena" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeEsporte", "ZonaDaArena");
                case "Starting line" when forma == PrimitiveType.Cube:
                case "Linha de largada" when forma == PrimitiveType.Cube:
                case "Start stripe" when forma == PrimitiveType.Cube:
                case "Checkpoint stripe" when forma == PrimitiveType.Cube:
                case "Portão da avenida" when forma == PrimitiveType.Cube:
                case "Área de troca" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Largada");
                case "Bench press" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Supino");
                case "Barbell" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "Halter");
                case "Wall run face" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeEsporte", "DivisoriaDeParkour");
                case "Arcade cabinet" when forma == PrimitiveType.Cube:
                case "Fliperama do boteco" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeSaloes", "GabineteDeJogo");
                case "Arcade screen" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeSaloes", "VisorDoArcade");
                case "Balcão do boteco" when forma == PrimitiveType.Cube:
                case "Club bar" when forma == PrimitiveType.Cube:
                case "EMPÓRIO SANTA LUZ counter" when forma == PrimitiveType.Cube:
                case "RESTAURANTE CALADO counter" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeSaloes", "Boteco");
                case "EMPÓRIO SANTA LUZ awning" when forma == PrimitiveType.Cube:
                case "RESTAURANTE CALADO awning" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeSaloes", "ToldosDeLoja");
                case "DESAFIO DE DRIFT arch" when forma == PrimitiveType.Cube:
                case "CORRIDA NOTURNA arch" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeSaloes", "ArcoDeCorrida");
                case "Maré de Virada · barreira 1" when forma == PrimitiveType.Cube:
                case "Maré de Virada · barreira 2" when forma == PrimitiveType.Cube:
                case "Cancela da operação" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "Bloqueio");
                case "Caixa da festa" when forma == PrimitiveType.Cube:
                case "Fishing crate" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "CaixaDaOrla");
                case "Caixa da mesa de som" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "CaixaTecnica");
                case "Maré de Virada · equipamento municipal" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "CargaDaPrefeitura");
                case "Encomenda" when forma == PrimitiveType.Cube:
                case "Encomenda da orla" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "Pacote");
                case "Gancho do frete" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "Gancho");
                case "Cabo do frete" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "CaboDaBarca");
                case "Convés da barca-palco" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "CascoDaBarca");
                case "Mesa do show" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "MesaDeCena");
                case "Marca de estacionamento do frete" when forma == PrimitiveType.Cube:
                case "Área de entrega" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeFrete", "MarcaDeEntrega");
                case "Quiosque da orla" when forma == PrimitiveType.Cube:
                case "Roof" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "Pouso");
                case "EMPÓRIO SANTA LUZ facade" when forma == PrimitiveType.Cube:
                case "RESTAURANTE CALADO facade" when forma == PrimitiveType.Cube:
                case "Arcade kiosk" when forma == PrimitiveType.Cube:
                case "Dealer booth" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "Comercio");
                case "Borda do telhado" when forma == PrimitiveType.Cube:
                case "Ledge paint" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "Platibanda");
                case "Marquise da coleta" when forma == PrimitiveType.Cube:
                case "Gym canopy" when forma == PrimitiveType.Cube:
                case "Dealership awning" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "Marquise");
                case "Dealership pillar" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "PilarDaAgencia");
                case "Dealership platform" when forma == PrimitiveType.Cube:
                case "Club stage" when forma == PrimitiveType.Cube:
                case "Piso do palco" when forma == PrimitiveType.Cube:
                case "Palco" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "MostruarioDaAgencia");
                case "Tecido do palco" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "LonaDePalco");
                case "Bandeirola" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "FestaDaPraca");
                case "Poste festivo" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadePalco", "MastroDaFesta");
                case "Coluna luminosa" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "LuzesDoPalco");
                case "Rádio de emergência" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "AvisoDoCais");
                case "Suporte da mesa" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadePalco", "Tripe");
                case "Relic 1" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaAncora");
                case "Relic 2" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaFarol");
                case "Relic 3" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaChave");
                case "Relic 4" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaRodaGigante");
                case "Relic 5" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaVila");
                case "Relic 6" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaSocorro");
                case "Relic 7" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaViola");
                case "Relic 8" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaVeleiro");
                case "Relic 9" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaChip");
                case "Relic 10" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaOficina");
                case "Relic 11" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaPoente");
                case "Relic 12" when forma == PrimitiveType.Sphere:
                    return MalhaDoAtelie("CidadeDistintivo", "InsigniaCrescente");
                case "Painel" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "CapelaDosMostradores");
                case "Instrumentos" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "FaixaDigital");
                case "Velocímetro" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "PonteiroDeFita");
                case "Retrovisor interno" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "RetrovisorCentral");
                case "Palheta" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "PalhetaDupla");
                case "Lightbar" when forma == PrimitiveType.Cube:
                case "Lightbar red" when forma == PrimitiveType.Cube:
                case "Lightbar blue" when forma == PrimitiveType.Cube:
                case "Luz da ambulância" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "Giroflex");
                case "Barrier leg" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "Cavalete");
                case "Barrier beam" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "Cancelada");
                case "Barrier stripe" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "Refletivo");
                case "Dynamic event crate" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "CaixaDaTravessia");
                case "Cargo case" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "FreteLacrado");
                case "Case stripe" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCabine", "Chapinha");
                case "Preview floor" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "PisoLido");
                case "Preview terrace wall" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "ParedeNascente");
                case "Art Deco pilaster" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "PilastraCanela");
                case "Terrace dado band" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "MeiaParede");
                case "Neon accent coral" when forma == PrimitiveType.Cube:
                case "Neon accent cyan" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "LinhaDeLuz");
                case "Piso da orla" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "EstradoDaOrla");
                case "Fachada da orla" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "ParedeDaVitrine");
                case "Painel da fachada" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "VitrineDaOrla");
                case "Friso da fachada" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeTeatro", "LinhaDaVitrine");
                case "Guarda de madeira" when forma == PrimitiveType.Cube && tamanho.x >= 20f:
                    return MalhaDoAtelie("CidadePassarela", "BalaustreLongo");
                case "Guarda de madeira" when forma == PrimitiveType.Cube && tamanho.z >= 20f:
                    return MalhaDoAtelie("CidadePassarela", "BalaustreVertical");
                case "Guarda de madeira" when forma == PrimitiveType.Cube && tamanho.x > tamanho.z:
                    return MalhaDoAtelie("CidadePassarela", "BalaustreDaVila");
                case "Guarda de madeira" when forma == PrimitiveType.Cube && tamanho.z >= tamanho.x:
                    return MalhaDoAtelie("CidadePassarela", "BalaustreDoCais");
                case "Placa do desafio de Calado" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "PlacaDeCalado");
                case "Suporte da placa de Calado" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "PedestalDeCalado");
                case "Tablado do refrão" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "PalcoPortatil");
                case "Borda de cobre" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "LinhaDeCobre");
                case "Travessa superior" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "TrelicaSuperior");
                case "Coluna da travessa" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "TrelicaLateral");
                case "Painel acústico" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "DifusorAcustico");
                case "Remate do painel" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "AcabamentoDoDifusor");
                case "Carcaça da luminária" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "RefletorDePalco");
                case "Indicador da luminária" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeLuzes", "OticaDoRefletor");
                case "Cone 1" when forma == PrimitiveType.Cylinder:
                case "Cone 2" when forma == PrimitiveType.Cylinder:
                    return MalhaDoAtelie("CidadeBaile", "ConeRefletor");
                case "Barreira 1" when forma == PrimitiveType.Cube:
                case "Barreira 2" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeBaile", "BarreiraDaPraca");
                case "Pilar esquerdo" when forma == PrimitiveType.Cube:
                case "Pilar direito" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeBaile", "PilarDoFrevo");
                case "Arco superior" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeBaile", "Cortejo");
                case "Sede do clube" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeBaile", "CasaDeBloco");
                case "Terraço do clube" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeBaile", "TaboasDoClube");
                case "Faixa do clube" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeBaile", "MarquiseDaSede");
                case "Moldura do letreiro de Calado" when forma == PrimitiveType.Cube:
                case "Safehouse sign" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "BalaoDaCosta");
                case "Suporte do letreiro de Calado" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "PilonDaCosta");
                case "Mirante da Orla · deck" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "TabladoDoMirante");
                case "Padaria • cortina de aço" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "CortinaDeAco");
                case "Travessa" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "FechoBoleado");
                case "Loading frame" when forma == PrimitiveType.Cube:
                case "Steel window frame" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "Caixilharia");
                case "Frosted glass" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "VidroCanal");
                case "Robbery roof" when forma == PrimitiveType.Cube:
                case "House roof" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "BeiralDaCasa");
                case "House front lintel" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "LintelDaVila");
                case "Living room carpet" when forma == PrimitiveType.Cube:
                case "Bedroom carpet" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "Passadeira");
                case "Utility metal plate" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "ChapaAntiderrapante");
                case "Backboard" when forma == PrimitiveType.Cube:
                    return MalhaDoAtelie("CidadeCalado", "EspelhoDeTabela");
                default: return null;
            }
        }
    }
}
