using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// A escotilha de trás do caiaque (07/11/2026, a pedido: "um compartimento pequeno no caiaque"): de fora, o E abre o
    /// inventário com o compartimento ao lado (uma estante de 2 × 2, <see cref="EstantesDoBunker.BaseDosCaiaques"/>).
    /// Sentado nele, o TAB abre o mesmo (o E sai do caiaque). Posta pelo <see cref="Caiaque"/>, numa caixa-gatilho em cima da
    /// escotilha.
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), a mesma lista do casco (<see cref="PortaDoCaiaque"/>): "Entrar no caiaque" e
    /// "Abrir o compartimento"; mirando a escotilha, a escolha começa no compartimento.
    /// Desde 16/12/2026 (a pedido do Pedro), de 6 × 3 e com os peixes: "Guardar o peixe no compartimento" põe o peixe grande
    /// das mãos nele, e o peixe grande pescado sentado no caiaque vai direto para ele (InventarioJogador.Pesca.cs).
    /// </summary>
    public class CompartimentoDoCaiaque : Interagivel
    {
        public Caiaque caiaque;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        public const int Abrir = 0;
        /// <summary>(16/12/2026) guardar o peixe grande das mãos.</summary>
        public const int GuardarPeixe = 1;

        string _dicaDe, _dica;
        // o texto, guardado enquanto o número de coisas não muda (a lista é feita a cada quadro)
        int _coisasDe = -1;
        string _abrir;
        // quantas coisas há nele, contadas uma vez por quadro (o casco, que a proximidade pega quase sempre, também pergunta,
        // várias vezes no quadro, e a lista das estantes é a do bunker inteiro)
        int _contadoNoQuadro = -1, _coisas;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        /// <summary>Entrar no caiaque (a opção do casco) e o compartimento, na mesma ordem do casco.</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var porta = Porta;
            if (porta != null) porta.MinhaOpcao(quem, lista);
            MinhaOpcao(quem, lista);
        }

        /// <summary>A opção da escotilha (a de antes): abrir o compartimento, com quantas coisas há nele.</summary>
        internal void MinhaOpcao(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (caiaque == null || !caiaque.IsSpawned || EstantesDoBunker.Instancia == null) return;
            if (PassageiroDoCaiaque.Sentado(quem)) return;
            if (_contadoNoQuadro != Time.frameCount)
            {
                _contadoNoQuadro = Time.frameCount;
                // (pelo índice: o foreach da NetworkList cria um objeto a cada vez; e o número da estante, uma vez só)
                var guardados = EstantesDoBunker.Instancia.Guardados;
                int estante = caiaque.Compartimento, conta = 0;
                for (int i = 0; i < guardados.Count; i++) if (guardados[i].estante == estante) conta++;
                _coisas = conta;
            }
            int n = _coisas;
            if (n != _coisasDe)
            {
                _coisasDe = n;
                _abrir = n == 0 ? "Abrir o compartimento (vazio)" : $"Abrir o compartimento ({n} {(n == 1 ? "coisa" : "coisas")})";
            }
            // (16/12/2026, a pedido do Pedro) o peixe grande das mãos vai para o compartimento (de 6 × 3: EstantesDoBunker)
            var inv = quem != null ? quem.Inventario : null;
            if (inv != null && inv.CarregandoPeixe)
                lista.Add(EstantesDoBunker.Instancia.CabeNaEstante(caiaque.Compartimento, inv.ItemDoPeixeNasMaos)
                    ? new OpcaoDoE { texto = "Guardar o peixe no compartimento", dono = this, id = GuardarPeixe }
                    : new OpcaoDoE { texto = "O peixe não cabe no compartimento", pronto = true, dono = this, id = -1 });
            lista.Add(new OpcaoDoE { texto = _abrir, dono = this, id = Abrir });
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == Abrir) Usar(quem);
            else if (id == GuardarPeixe && caiaque != null && EstantesDoBunker.Instancia != null)
            {
                EstantesDoBunker.Instancia.GuardarPeixeDasMaos(caiaque.Compartimento);
                // (17/12/2026) a tampa e o peixe caindo dentro
                PescaJogador.SomDaPesca("tampa_abrir_", caiaque.PontoDoCompartimento, 0.6f, true, 15f);
                PescaJogador.SomDaPesca("baque_", caiaque.PontoDoCompartimento, 0.6f, true, 15f);
            }
        }

        public override void Usar(ArmaJogador quem)
        {
            if (caiaque == null || PassageiroDoCaiaque.Sentado(quem)) return;
            quem.GetComponent<TelaDoInventario>()?.AbrirEstante(caiaque.Compartimento);
            PescaJogador.SomDaPesca("tampa_abrir_", caiaque.PontoDoCompartimento, 0.6f, true, 15f);   // (17/12/2026: a tampa abrindo)
        }

        // o casco e a escotilha são do caiaque: de longe, uma bolinha só
        public override Object Grupo => caiaque != null ? caiaque : this;

        // o casco deste caiaque (no mesmo objeto do Caiaque), procurado uma vez só
        PortaDoCaiaque _porta;
        bool _procurou;

        PortaDoCaiaque Porta
        {
            get
            {
                if (!_procurou && caiaque != null)
                {
                    _procurou = true;
                    _porta = caiaque.GetComponent<PortaDoCaiaque>();
                }
                return _porta;
            }
        }
    }
}
