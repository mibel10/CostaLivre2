using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private void BuildSignatureBody(HarborBlockout art, Color paint, Color glass, HarborBlockout.Finish glazing)
        {
            bool wedge = style is Style.Vertice or Style.Arraia;
            Color graphite = new(.062f, .073f, .082f);
            // Perfis autorais de carroceria. Sem modelos externos ou marcas de terceiros.
            void Skin(string label, Color color, HarborBlockout.Finish finish, bool flat,
                params CostaMesh.Section[] sections) =>
                art.FinishedModel(shell, CostaMesh.Coachwork(label, flat, sections), color, finish);

            if (style == Style.Arraia)
            {
                // Supercarro original: cab-forward, ombros largos e traseira vazada, sem logotipos reais.
                Skin("Wedge body", paint, HarborBlockout.Finish.Paint, true,
                    new(-2.21f,.83f,.31f,.68f), new(-1.83f,1.035f,.24f,.77f),
                    new(-1.17f,1.017f,.24f,.79f), new(-.61f,.94f,.23f,.69f),
                    new(-.08f,.89f,.23f,.63f), new(.55f,.985f,.23f,.59f),
                    new(1.46f,1.026f,.21f,.54f), new(2.02f,.92f,.24f,.46f),
                    new(2.21f,.70f,.25f,.37f));
                Skin("Swept glazing", glass, glazing, true,
                    new(-1.44f,.69f,.64f,.74f), new(-.90f,.72f,.70f,.99f),
                    new(-.34f,.70f,.67f,1.13f), new(.24f,.66f,.60f,1.07f),
                    new(.92f,.65f,.56f,.70f), new(1.19f,.57f,.54f,.56f));
                Skin("Swept roof", paint, HarborBlockout.Finish.Paint, true,
                    new(-1.03f,.50f,.97f,1.03f), new(-.54f,.57f,1.07f,1.17f),
                    new(.04f,.56f,1.05f,1.14f), new(.40f,.48f,.90f,.95f));
                Skin("Arraia splitter", graphite, HarborBlockout.Finish.Metal, true,
                    new(1.73f,.96f,.18f,.24f), new(2.25f,.79f,.19f,.24f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(art, shell, PrimitiveType.Cube, "Deep side cooling", new(side*.98f,.51f,-.78f),
                        new(.054f,.16f,.61f), graphite).transform.localRotation = Quaternion.Euler(32,0,side*11);
                    Part(art, shell, PrimitiveType.Cube, "Floating rear wing mount", new(side*.53f,.84f,-1.84f),
                        new(.082f,.22f,.13f), graphite).transform.localRotation = Quaternion.Euler(-18,0,0);
                    Part(art, shell, PrimitiveType.Cylinder, "High exhaust", new(side*.21f,.59f,-2.20f),
                        new(.17f,.055f,.17f), graphite).transform.localRotation = Quaternion.Euler(90,0,0);
                }
                Part(art, shell, PrimitiveType.Cube, "Floating rear wing", new(0,.968f,-1.92f),
                    new(1.64f,.055f,.26f), graphite).transform.localRotation = Quaternion.Euler(-8,0,0);
            }
            else if (wedge)
            {
                Skin("Wedge body", paint, HarborBlockout.Finish.Paint, true,
                    new(-2.19f, .87f, .30f, .74f), new(-1.67f, 1.025f, .23f, .86f),
                    new(-.87f, .98f, .24f, .79f), new(-.26f, .91f, .25f, .70f),
                    new(.56f, .97f, .22f, .67f), new(1.49f, 1.02f, .24f, .59f),
                    new(1.95f, .96f, .25f, .50f), new(2.17f, .74f, .27f, .43f));
                Skin("Swept glazing", glass, glazing, true,
                    new(-1.50f, .65f, .74f, .82f), new(-.76f, .67f, .73f, 1.16f),
                    new(.12f, .64f, .67f, 1.14f), new(.74f, .67f, .60f, .76f),
                    new(1.12f, .65f, .59f, .63f));
                Skin("Swept roof", paint, HarborBlockout.Finish.Paint, true,
                    new(-.94f, .52f, 1.08f, 1.11f), new(-.71f, .56f, 1.12f, 1.20f),
                    new(.06f, .55f, 1.105f, 1.19f), new(.35f, .51f, .98f, 1.01f));
                Skin("Faceted lower splitter", graphite, HarborBlockout.Finish.Metal, true,
                    new(1.78f, .93f, .22f, .29f), new(2.17f, .75f, .22f, .30f),
                    new(2.21f, .65f, .23f, .29f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var blade = Part(art, shell, PrimitiveType.Cube, "Flying intake blade",
                        new(side * .97f, .56f, -.77f), new(.055f, .22f, .59f), graphite);
                    blade.transform.localRotation = Quaternion.Euler(23f, side * 7f, side * 14f);
                    var seam = Part(art, shell, PrimitiveType.Cube, "Engine cover louver",
                        new(side * .33f, .837f, -1.55f), new(.29f, .029f, .49f), graphite);
                    seam.transform.localRotation = Quaternion.Euler(-5f, side * 12f, 0f);
                }
            }
            else
            {
                Skin("Sculpted body", paint, HarborBlockout.Finish.Paint, false,
                    new(-2.18f, .79f, .36f, .68f), new(-2.02f, .92f, .30f, .76f),
                    new(-1.57f, 1.02f, .25f, .88f), new(-1.20f, .97f, .23f, .84f),
                    new(-.60f, .89f, .22f, .73f), new(.25f, .88f, .22f, .68f),
                    new(.69f, .91f, .22f, .69f), new(1.16f, .98f, .24f, .72f),
                    new(1.66f, .97f, .27f, .65f), new(2.07f, .82f, .31f, .56f),
                    new(2.18f, .74f, .34f, .51f));
                Skin("Swept glazing", glass, glazing, false,
                    new(-1.55f, .53f, .78f, .86f), new(-1.25f, .62f, .76f, 1.02f),
                    new(-.79f, .66f, .73f, 1.16f), new(-.24f, .65f, .69f, 1.22f),
                    new(.32f, .61f, .65f, 1.13f), new(.70f, .61f, .64f, .94f),
                    new(1.14f, .62f, .64f, .71f));
                Skin("Swept roof", paint, HarborBlockout.Finish.Paint, false,
                    new(-.95f, .38f, 1.08f, 1.15f), new(-.50f, .49f, 1.14f, 1.23f),
                    new(-.08f, .52f, 1.12f, 1.23f), new(.30f, .47f, 1.06f, 1.16f));
                Skin("Sculpted tail lip", paint, HarborBlockout.Finish.Paint, false,
                    new(-2.17f, .74f, .67f, .73f), new(-1.96f, .84f, .69f, .79f),
                    new(-1.66f, .90f, .71f, .80f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var intake = Part(art, shell, PrimitiveType.Sphere, "Sculpted intake",
                        new(side * .905f, .48f, -.83f), new(.060f, .14f, .49f), graphite);
                    intake.transform.localRotation = Quaternion.Euler(13f, side * 10f, 0f);
                    var grille = Part(art, shell, PrimitiveType.Sphere, "Twin lower intake",
                        new(side * .39f, .355f, 2.142f), new(.56f, .104f, .078f), graphite);
                    grille.transform.localRotation = Quaternion.Euler(0f, side * 8f, side * 4f);
                }
            }

            Skin("Rear aerodynamic undertray", graphite, HarborBlockout.Finish.Metal, wedge,
                new(-2.19f, .80f, .26f, .38f), new(-1.76f, .88f, .22f, .32f));
            for (int i = -2; i <= 2; i++)
                Part(art, shell, PrimitiveType.Cube, "Diffuser fence",
                    new(i * .26f, .30f, -2.03f), new(.023f, .12f, .33f), graphite);
        }

        private void AddSignatureLamps(HarborBlockout art, int side)
        {
            Color white = new(.72f, .86f, .97f);
            Color red = new(.78f, .083f, .072f);
            if (style == Style.Arraia)
            {
                Part(art, shell, PrimitiveType.Cube, "Headlight", new(side*.73f,.48f,1.989f),
                    new(.35f,.036f,.072f), white).transform.localRotation = Quaternion.Euler(7,side*-34,0);
                for (int i = 0; i < 3; i++)
                    Part(art, shell, PrimitiveType.Cube, "Tail light", new(side*(.49f+i*.145f),.69f-i*.025f,-2.193f+i*.025f),
                        new(.098f,.039f,.025f), red).transform.localRotation = Quaternion.Euler(0,side*11f,side*9f);
            }
            else if (style == Style.Vertice)
            {
                Transform blade = Part(art, shell, PrimitiveType.Cube, "Headlight",
                    new(side * .76f, .49f, 1.995f), new(.29f, .038f, .248f), white).transform;
                blade.localRotation = Quaternion.Euler(13f, side * -29f, 0f);
                Transform marker = Part(art, shell, PrimitiveType.Cube, "Headlight",
                    new(side * .88f, .52f, 1.86f), new(.15f, .035f, .040f), white).transform;
                marker.localRotation = Quaternion.Euler(0f, side * 28f, 0f);
                Part(art, shell, PrimitiveType.Cube, "Tail light",
                    new(side * .57f, .64f, -2.202f), new(.39f, .048f, .032f), red).transform
                    .localRotation = Quaternion.Euler(0f, 0f, side * 11f);
                Part(art, shell, PrimitiveType.Cube, "Tail light",
                    new(side * .34f, .615f, -2.203f), new(.065f, .034f, .032f), red);
            }
            else
            {
                Part(art, shell, PrimitiveType.Sphere, "Headlight",
                    new(side * .70f, .604f, 1.926f), new(.22f, .044f, .39f), white).transform
                    .localRotation = Quaternion.Euler(12f, side * -28f, side * 13f);
                Part(art, shell, PrimitiveType.Sphere, "Tail light",
                    new(side * .59f, .603f, -2.185f), new(.20f, .15f, .05f), red);
                Part(art, shell, PrimitiveType.Sphere, "Tail light",
                    new(side * .35f, .57f, -2.193f), new(.115f, .086f, .046f), red);
            }
        }
    }
}
