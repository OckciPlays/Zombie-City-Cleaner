using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// A troca de roda com o macaco: um gatilho do lado de fora de cada roda, do tamanho dela (para fora da caixa de
    /// colisão de baixo, sem encostar nos das portas), o que a mira procura. Com o macaco na mochila e o carro vazio e
    /// parado, E apoia o macaco ao lado da roda. Apoiado, a roda dele e o próprio macaco (<see cref="MacacoApoiado"/>)
    /// mostram a mesma lista: "Levantar o carro" e "Pegar o macaco"; erguido, "Tirar a roda" (vai para a mochila, ou para o
    /// chão, com o estado do pneu) ou "Pôr o pneu" (o melhor da mochila, no lugar vazio) e "Baixar o carro".
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), tudo pelo E: antes, subir e descer o carro era no clique esquerdo, e pegar o
    /// macaco de volta só no gatilho dele.
    /// </summary>
    public class RodaDoCarro : Interagivel
    {
        public Carro carro;
        [Tooltip("A roda deste gatilho, na ordem dos WheelColliders (0 dianteira esquerda, 1 dianteira direita, 2 e 3 atrás).")]
        public int roda;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        /// <summary>Os ids das opções da roda e do macaco apoiado (os mesmos nos carros da cidade).</summary>
        public const int ApoiarOMacaco = 0, LevantarOuBaixar = 1, ARoda = 2, PegarOMacaco = 3;

        string _dicaDe, _dica;

        // a primeira opção, no jeito de antes (a mira e as bolinhas só perguntam se há o que fazer)
        public override string Dica(ArmaJogador quem) => PrimeiraDaLista.Dica(this, quem, ref _dicaDe, ref _dica);

        /// <summary>
        /// Sem o macaco apoiado: "Apoiar o macaco" (com ele na mochila) ou o porquê. Apoiado, só a roda dele tem o E: a lista do
        /// macaco (<see cref="OpcoesDoMacaco"/>).
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (!Pode(quem)) return;
            int m = carro.MacacoNaRoda;
            if (m >= 0)
            {
                if (carro.NaRodaDoMacaco(roda))
                    OpcoesDoMacaco(quem, this, this, Macaco, m, carro.MacacoMexendo, carro.Erguido, carro.Pneus,
                        carro.Estepe >= 0 ? (carro.cacamba ? "Sem pneu nas mãos: o estepe está na caçamba" : "Sem pneu nas mãos: o estepe está no porta-malas") : "Sem pneu nas mãos", lista);   // (o pneu fica só nas mãos, 05/12/2026)
                return;
            }
            if (!PortaMalasDoCarro.Achar(quem.Inventario, Item.Macaco, out _))
            {
                var pneus = carro.Pneus;
                if (!pneus.Tem(roda) || pneus.Furado(roda)) lista.Add(Porque("Para trocar a roda, pegue o macaco no porta-malas"));
                return;
            }
            if (carro.Virado || carro.Velocidade > Carro.VelocidadeParaOMacaco) return;
            if (!carro.Vazio) lista.Add(Porque("Saiam do carro para apoiar o macaco"));
            else if (carro.MotorLigado) lista.Add(Porque("Desligue o motor para apoiar o macaco"));
            else lista.Add(new OpcaoDoE { texto = "Apoiar o macaco", dono = this, id = ApoiarOMacaco });
        }

        OpcaoDoE Porque(string texto) => new OpcaoDoE { texto = texto, pronto = true, dono = this, id = -1 };

        /// <summary>A principal (a primeira da lista), como o E de antes.</summary>
        public override void Usar(ArmaJogador quem) => PrimeiraDaLista.Usar(this, quem);

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id < 0 || !Pode(quem)) return;
            if (id == ApoiarOMacaco)
            {
                if (carro.MacacoNaRoda < 0 && PortaMalasDoCarro.Achar(quem.Inventario, Item.Macaco, out _) && carro.Vazio) carro.PedirApoiarMacaco(roda);
                return;
            }
            if (carro.NaRodaDoMacaco(roda)) UsarNoMacaco(carro, quem, id);
        }

        /// <summary>
        /// O E numa opção do macaco apoiado (na roda dele ou no próprio macaco): cada toque faz o que um clique ou um E fazia
        /// (subir ou descer o carro, pegar o macaco, tirar a roda ou pôr o pneu). O anfitrião confere tudo de novo.
        /// </summary>
        internal static void UsarNoMacaco(Carro carro, ArmaJogador quem, int id)
        {
            int m = carro.MacacoNaRoda;
            if (m < 0 || carro.MacacoMexendo) return;
            switch (id)
            {
                case LevantarOuBaixar:
                    carro.PedirErguer(!carro.Erguido);
                    break;
                case PegarOMacaco:
                    if (!carro.Erguido) carro.PedirTirarMacaco();
                    break;
                case ARoda:
                    var inv = quem.Inventario;
                    if (!carro.Erguido || inv == null) break;
                    if (carro.Pneus.Tem(m)) carro.PedirTirarRoda(m);
                    else if (PortaMalasDoCarro.AcharPneu(inv, out _, out ushort pneu)) carro.PedirPorRoda(m, pneu);
                    break;
            }
        }

        /// <summary>
        /// As opções do macaco apoiado, as mesmas na roda dele e no próprio macaco (a proximidade pega um ou o outro, e a lista
        /// não muda), também nos carros da cidade: parado, "Levantar o carro" e "Pegar o macaco"; erguido, a roda ("Tirar a
        /// roda" ou "Pôr o pneu") e "Baixar o carro" (sem pneu nenhum, "Baixar o carro" e o porquê); subindo ou descendo, só o
        /// que está acontecendo. Todas do 'dono' (a coisa da mira: a escolha começa sempre na primeira), com a bolinha na roda
        /// ('naRoda') ou no macaco ('noMacaco').
        /// </summary>
        internal static void OpcoesDoMacaco(ArmaJogador quem, Interagivel dono, Component naRoda, Component noMacaco, int m,
                                            bool mexendo, bool erguido, PneusDoCarro pneus, string semPneu, List<OpcaoDoE> lista)
        {
            if (mexendo)
            {
                lista.Add(new OpcaoDoE { texto = erguido ? "Levantando o carro..." : "Baixando o carro...", pronto = true, dono = dono, id = -1, ponto = noMacaco });
                return;
            }
            if (!erguido)
            {
                lista.Add(new OpcaoDoE { texto = "Levantar o carro", dono = dono, id = LevantarOuBaixar, ponto = noMacaco });
                lista.Add(new OpcaoDoE { texto = "Pegar o macaco", dono = dono, id = PegarOMacaco, ponto = noMacaco });
                return;
            }
            var inv = quem.Inventario;
            bool semNada = false;
            if (inv != null)
            {
                if (pneus.Tem(m)) lista.Add(new OpcaoDoE { texto = TextoDeTirar(pneus.Estado(m), inv), dono = dono, id = ARoda, ponto = naRoda });
                else if (PortaMalasDoCarro.AcharPneu(inv, out int estado, out _)) lista.Add(new OpcaoDoE { texto = TextoDePor(estado), dono = dono, id = ARoda, ponto = naRoda });
                else semNada = true;
            }
            lista.Add(new OpcaoDoE { texto = "Baixar o carro", dono = dono, id = LevantarOuBaixar, ponto = noMacaco });
            // sem a roda e sem pneu para pôr: o porquê, embaixo (o que dá para fazer, baixar, fica em destaque)
            if (semNada) lista.Add(new OpcaoDoE { texto = semPneu, pronto = true, dono = dono, id = -1, ponto = naRoda });
        }

        // os textos da roda, guardados enquanto não mudam (a lista é feita a cada quadro)
        static int _tirarDe = -1, _porDe = -1;
        static string _tirar, _por;

        // "Tirar a roda (80%)": o pneu vai para as mãos (desde 05/12/2026, todo pneu fica nelas); com outro pneu nas mãos, ela
        // fica no chão
        static string TextoDeTirar(int estado, InventarioJogador inv)
        {
            int jeito = !inv.PodeReceber(Item.Pneu, out _) ? 1 : 0;
            int chave = estado * 4 + jeito;
            if (chave != _tirarDe)
            {
                _tirarDe = chave;
                _tirar = jeito == 1 ? $"Tirar a roda ({estado}%; com as mãos ocupadas, fica no chão)" : $"Tirar a roda ({estado}%)";
            }
            return _tirar;
        }

        static string TextoDePor(int estado)
        {
            if (estado != _porDe)
            {
                _porDe = estado;
                _por = $"Pôr o pneu ({estado}%)";
            }
            return _por;
        }

        // o gatilho do macaco apoiado deste carro (a bolinha de levantar, baixar e pegar o macaco fica nele)
        MacacoApoiado _macaco;
        bool _procurouOMacaco;

        MacacoApoiado Macaco
        {
            get
            {
                if (!_procurouOMacaco && carro != null)
                {
                    _procurouOMacaco = true;
                    if (carro.macacoApoiado != null) _macaco = carro.macacoApoiado.GetComponent<MacacoApoiado>();
                }
                return _macaco;
            }
        }

        // as rodas e o macaco são do carro: de longe, uma bolinha só
        public override Object Grupo => carro != null ? carro : this;

        bool Pode(ArmaJogador quem)
        {
            if (carro == null || !carro.IsSpawned || quem == null || quem.Inventario == null) return false;
            var p = quem.GetComponent<PassageiroDoCarro>();
            return p == null || !p.NoCarro;
        }
    }

    /// <summary>
    /// A dica de antes e o E de antes tirados da primeira opção da lista (04/12/2026, a etapa 2 do Docs/28), para as peças dos
    /// carros, o caiaque e o carro quebrado na estrada: a mira, a proximidade e as bolinhas só perguntam se a coisa tem o que
    /// fazer agora (a dica não nula), e quem chama o <see cref="Interagivel.Usar"/> recebe a principal.
    /// </summary>
    internal static class PrimeiraDaLista
    {
        static readonly List<OpcaoDoE> _lista = new List<OpcaoDoE>();

        /// <summary>A primeira opção, com a tecla ("[E] Levantar o carro"), ou o porquê como está; null sem nenhuma.</summary>
        internal static string Dica(Interagivel coisa, ArmaJogador quem, ref string de, ref string dica)
        {
            _lista.Clear();
            coisa.Opcoes(quem, _lista);
            if (_lista.Count == 0) return null;
            var o = _lista[0];
            if (o.pronto) return o.texto;
            // (o mesmo texto do quadro de antes: a dica com a tecla não é refeita)
            if (!ReferenceEquals(o.texto, de))
            {
                de = o.texto;
                dica = "[E] " + o.texto;
            }
            return dica;
        }

        /// <summary>O E na primeira opção (o porquê, com o id -1, não faz nada).</summary>
        internal static void Usar(Interagivel coisa, ArmaJogador quem)
        {
            _lista.Clear();
            coisa.Opcoes(quem, _lista);
            if (_lista.Count == 0) return;
            var o = _lista[0];
            if (o.dono != null && o.id >= 0) o.dono.UsarOpcao(quem, o.id);
        }
    }
}
