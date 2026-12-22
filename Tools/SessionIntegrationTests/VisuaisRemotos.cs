namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarGuardasDosVisuaisRemotos()
        {
            for(int i=-2400;i<=4800;i++)
            {
                float hora=i/100f, outra=(i+117)/100f;
                var a=HarborWeather.Conditions.Calcular(hora);
                var b=HarborWeather.Conditions.Calcular(outra);
                bool Igual(HarborWeather.Conditions x,HarborWeather.Conditions y)=>
                    x.Rain==y.Rain&&x.Clouds==y.Clouds&&x.Wet==y.Wet&&x.Mist==y.Mist&&x.Flash==y.Flash&&
                    x.ChuvaGlobal==y.ChuvaGlobal&&x.UmidadeGlobal==y.UmidadeGlobal&&x.FrenteDaOrla==y.FrenteDaOrla;
                foreach(float delta in new[]{0f,.016f,.25f,1f})
                    Verificar(Igual(HarborWeather.Conditions.TransicaoDaLuz(a,a,delta),a),
                        "transição de um céu estável preserva todos os canais");
                Verificar(Igual(HarborWeather.Conditions.At(hora),a)&&Igual(HarborWeather.Conditions.At(outra),b)&&
                    Igual(HarborWeather.Conditions.At(hora),a)&&Igual(HarborWeather.Conditions.At(outra),b),
                    "memo de clima não aproxima relógios alternados");
            }
            // Vaga reservada, ainda sem raiz Unity; não constrói ou simula o Player.
            var carro=(global::CostaLivre.CostaVehicle)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(global::CostaLivre.CostaVehicle));
            var frota=new[]{null,carro,null};
            for(int i=-4;i<7;i++)
                Verificar(CostaRemoteView.CarroVisual(frota,i)==(i==1?carro:null),"carro ausente não é desreferenciado");
            Verificar(CostaRemoteView.CarroVisual(null,0)==null,"frota ainda indisponível");
            // Begin/Sample incluem chamadas nativas Unity (ECall neste runner).
            // Exercitar o cancelamento da porta no Player, não fingir que o runtime foi testado.
            foreach(float agora in new[]{-1f,0f,.5f,1f,2f,float.NaN,float.PositiveInfinity})
            foreach(float ate in new[]{0f,.5f,1f,2f,float.NaN,float.PositiveInfinity})
            foreach(bool reduzir in new[]{false,true})
                Verificar(CostaRemoteView.ClaraoTemPrazo(agora,ate,reduzir)==
                    (!reduzir&&float.IsFinite(agora)&&float.IsFinite(ate)&&agora<ate),"prazo do efeito visual não depende do ramo de pose");
        }
    }
}
