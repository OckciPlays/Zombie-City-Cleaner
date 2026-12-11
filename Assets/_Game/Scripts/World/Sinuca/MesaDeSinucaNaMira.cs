using System.Collections.Generic;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O gatilho em volta da mesa de sinuca (um pouco maior que ela: a mira acha ele antes do colisor da mesa), e E usa a
    /// mesa (<see cref="MesaDeSinuca.Dica"/> e <see cref="MesaDeSinuca.Usar"/>).
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), na lista do E: a linha de antes que juntava a ação e o aviso ("[E] Recolher as
    /// bolas · segure um taco para jogar") virou duas, "Recolher as bolas" e, embaixo, o aviso (que não faz nada). O resto
    /// (pôr as bolas, jogar, os porquês) continua numa linha só, como a mesa diz.
    /// </summary>
    public class MesaDeSinucaNaMira : Interagivel
    {
        public MesaDeSinuca mesa;

        // a ação da mesa (o que o MesaDeSinuca.Usar faz agora) e o aviso, que não faz nada
        const int AcaoDaMesa = 0, Aviso = -1;

        // a dica da mesa já sem a tecla (refeita só quando ela muda)
        string _dicaFeita, _texto;
        bool _pronto;

        public override string Dica(ArmaJogador quem) => mesa != null ? mesa.Dica(quem) : null;

        public override void Usar(ArmaJogador quem)
        {
            if (mesa != null) mesa.Usar(quem);
        }

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            string dica = Dica(quem);
            if (dica == null) return;
            if (Recolhe(quem))
            {
                lista.Add(new OpcaoDoE { texto = "Recolher as bolas", dono = this, id = AcaoDaMesa });
                lista.Add(new OpcaoDoE { texto = "Segure um taco para jogar", pronto = true, dono = this, id = Aviso });
                return;
            }
            if (dica != _dicaFeita)
            {
                _dicaFeita = dica;
                _texto = SemATecla(dica, out _pronto);
            }
            lista.Add(new OpcaoDoE { texto = _texto, pronto = _pronto, dono = this, id = AcaoDaMesa });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == AcaoDaMesa) Usar(quem);
        }

        // a mesa livre (ou a minha), com as bolas, sem o taco na mão e com a caixa vazia na mochila: o E recolhe as bolas
        // (as mesmas condições do MesaDeSinuca.Dica e do Usar)
        bool Recolhe(ArmaJogador quem)
        {
            var inventario = quem != null ? quem.Inventario : null;
            if (mesa == null || inventario == null || !mesa.ComBolas || (mesa.Ocupada && !mesa.EuJogo)) return false;
            return !inventario.CarregandoPneu && !Itens.EhTaco(inventario.NaMao) && inventario.Primeiro(Item.CaixaDeBolasVazia) != 0;
        }
    }
}
