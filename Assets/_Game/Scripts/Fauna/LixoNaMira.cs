using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>
    /// O lixo da cidade na mira (23/11/2026, a pedido: "também daria para lootear os lixos"): a lata da casa, as sacolas, a
    /// caçamba das lojas e o lixo espalhado pelo guaxinim. Segure E para revirar: o anfitrião sorteia o que se acha
    /// (FaunaDoMundo.Lixo.cs) e guarda dentro do lixo (24/11/2026, a pedido: "o correto seria aparecer uma tela de inventário da
    /// lixeira para ver os itens que há dentro"), e a tela do saque abre com a grade do tamanho dele. Depois, o E abre de novo
    /// o que sobrou lá dentro, na hora. Vazio, o lixo fica revirado.
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), na lista do E: uma linha pelo estado do lixo (revirar, segurando; ver o que
    /// sobrou dentro, num toque; ou que ele já foi revirado, que não faz nada).
    /// </summary>
    public sealed class LixoNaMira : Interagivel
    {
        /// <summary>O índice do lixo em <see cref="LixoDaCidade.Pontos"/>.</summary>
        public int indice = -1;
        public TipoDeLixo tipo;
        /// <summary>O lixo espalhado pelo chão (um gatilho largo): revirado e vazio, ele some da mira (não tapa o que está atrás).</summary>
        public bool espalhado;

        /// <summary>Os ids das opções: revirar (segurando) e ver o que sobrou dentro (um toque). A linha do já revirado é -1.</summary>
        public const int Revirar = 0, VerDentro = 1;

        bool Valido => indice >= 0 && indice < LixoDaCidade.Pontos.Count;

        // o recipiente com o que sobrou dentro deste lixo (0: nenhum)
        ushort Dentro()
        {
            var m = MochilasNoChao.Instancia;
            if (m == null || !Valido) return 0;
            return m.AcharDoLixo(FaunaDoMundo.ChaveDoLixo(LixoDaCidade.Pontos[indice]), out var r) ? r.id : (ushort)0;
        }

        // os textos de cada estado, sem a tecla (a dica de antes os traz com ela)
        string TextoDeVer => tipo == TipoDeLixo.Cacamba ? "Abrir a caçamba" : "Ver o que tem no lixo";
        string TextoDeRevirar => tipo == TipoDeLixo.Cacamba ? "Revirar a caçamba" : tipo == TipoDeLixo.Sacolas ? "Revirar as sacolas" : "Revirar o lixo";
        string TextoDeRevirado => tipo == TipoDeLixo.Cacamba ? "A caçamba já foi revirada"
            : tipo == TipoDeLixo.Sacolas ? "As sacolas já foram reviradas" : "O lixo já foi revirado";

        // a caçamba é funda: demora mais
        float SegundosDeRevirar => tipo == TipoDeLixo.Cacamba ? 2.2f : 1.6f;

        public override string Dica(ArmaJogador quem)
        {
            if (!Valido) return null;
            if (Dentro() != 0) return tipo == TipoDeLixo.Cacamba ? "[E] Abrir a caçamba" : "[E] Ver o que tem no lixo";
            if (FaunaDoMundo.Revirado(indice)) return espalhado ? null : TextoDeRevirado;
            return tipo == TipoDeLixo.Cacamba ? "[Segure E] Revirar a caçamba" : tipo == TipoDeLixo.Sacolas ? "[Segure E] Revirar as sacolas" : "[Segure E] Revirar o lixo";
        }

        public override void Usar(ArmaJogador quem)
        {
            ushort id = Dentro();
            if (id != 0) TelaDoSaque.Abrir(id);
        }

        // (o que já foi revirado abre na hora)
        public override float Segurar(ArmaJogador quem) =>
            Valido && Dentro() == 0 && !FaunaDoMundo.Revirado(indice) ? SegundosDeRevirar : 0f;

        public override string Segurando(ArmaJogador quem)
        {
            SomDeRevirar();
            return "Revirando o lixo";
        }

        // (17/12/2026, a pedido do Pedro: os sons do lixo do guaxinim "não só no guaxinim, mas quando reviramos o lixo também")
        // uma vez por revirada: a tampa da caçamba abrindo, e o remexer (as sacolas, o plástico)
        float _somAte;

        void SomDeRevirar()
        {
            if (Time.time < _somAte) return;
            _somAte = Time.time + SegundosDeRevirar + 0.5f;
            var p = transform.position;
            if (tipo == TipoDeLixo.Cacamba) SomDosBichos.Tocar(SomDoBicho.Cacamba, p);
            SomDosBichos.Tocar(tipo == TipoDeLixo.Sacolas ? SomDoBicho.Sacola : SomDoBicho.Remexer, p);
        }

        public override void Segurado(ArmaJogador quem)
        {
            if (!Valido || quem == null || quem.rede == null) return;
            quem.rede.PedirRevirarLixo(indice);
        }

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        /// <summary>
        /// Uma linha, pelo estado (os mesmos da dica): com o que sobrou dentro, "Abrir a caçamba" ou "Ver o que tem no lixo"
        /// num toque; revirado e vazio, o porquê (o espalhado some da mira); senão, "Revirar o lixo" segurando.
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (!Valido) return;
            if (Dentro() != 0)
            {
                lista.Add(new OpcaoDoE { texto = TextoDeVer, dono = this, id = VerDentro });
                return;
            }
            if (FaunaDoMundo.Revirado(indice))
            {
                if (!espalhado) lista.Add(new OpcaoDoE { texto = TextoDeRevirado, pronto = true, dono = this, id = -1 });
                return;
            }
            lista.Add(new OpcaoDoE { texto = TextoDeRevirar, segurar = SegundosDeRevirar, dono = this, id = Revirar });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == VerDentro) Usar(quem);
        }

        public override void SeguradoOpcao(ArmaJogador quem, int id)
        {
            if (id == Revirar) Segurado(quem);
        }

        public override string SegurandoOpcao(ArmaJogador quem, int id) => Segurando(quem);
    }
}
