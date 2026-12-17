using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.DiaZero;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A conversa com quem mora ou guarda uma base aliada (11/12/2026, a Parte C, lote 2: o D7b; o molde do ConversaDaMata.cs),
    /// posta no OnNetworkSpawn do morador e do guarda de um acampamento que é base aliada (a North Shore, a serraria), em todas
    /// as máquinas. Só conversa com o estilo Cidadela e a base não hostil. As perguntas: quem são, o que fazem (a especialidade),
    /// o pedido aberto, a entrega, o convite para o refúgio (o do refúgio de hoje, pelo GanchosDoRefugio) e o "Até mais.". O
    /// que muda o mundo vai ao anfitrião pelos Rpcs do SobreviventesDoMundo.Lote2 (o D0), e a resposta de verdade volta pelo
    /// Responder. O comerciante continua com o ComercianteNaMira (ele só vende).
    /// </summary>
    public sealed class ConversaDaCidadela : IConversavel
    {
        const int MaximoDePerguntas = 9;
        readonly Sobrevivente _s;

        public ConversaDaCidadela(Sobrevivente s) => _s = s;

        /// <summary>
        /// Do Sobrevivente.OnNetworkSpawn (qualquer máquina): o morador ou o guarda de um acampamento que é base aliada (o grupo
        /// 1000 + a da identidade, igual nas duas máquinas).
        /// </summary>
        public static bool Serve(Sobrevivente s)
        {
            if (s == null) return false;
            var id = s.Identidade.Value;
            if (id.papel != PapelDoSobrevivente.Morador && id.papel != PapelDoSobrevivente.Guarda) return false;
            int a = id.grupo - AcampamentosDoMundo.GrupoBase;
            return a >= 0 && a < 1000 && AcampamentosDoMundo.LugarDaBaseAliada(a) != null;
        }

        // o acampamento e o lugar, pela identidade (iguais em qualquer máquina)
        int A => _s != null ? _s.Identidade.Value.grupo - AcampamentosDoMundo.GrupoBase : -1;
        LugarDaParteC Lugar => AcampamentosDoMundo.LugarDaBaseAliada(A);
        bool Serraria => Lugar != null && Lugar.Nome == LugaresDaParteC.NomeDaSerraria;
        bool Dormindo => _s != null && _s.Atividade == AtividadeDoNpc.Dormindo;

        bool Pedido(out BaseAliadaNaRede b)
        {
            b = default;
            var l = Lugar;
            return l != null && SobreviventesDoMundo.BaseAliada(l.Indice, out b) && b.TemPedido && b.item != 0 && b.quantos > 0;
        }

        public string NomeNaConversa => _s != null ? _s.Nome : "Sobrevivente";
        public Vector3 Onde => _s != null ? _s.transform.position : Vector3.zero;

        public bool PodeConversar
        {
            get
            {
                if (_s == null || !_s.IsSpawned || _s.Morto) return false;
                int a = A;
                var m = AcampamentosDoMundo.Instancia;
                return m != null && Lugar != null && !m.Hostil(a) && AcampamentosDoMundo.CidadelaAgora(a);
            }
        }

        // ele está no posto: não precisa parar (e o cliente não manda nele)
        public void AoConversar(bool comecou) { }

        public string Saudacao()
        {
            if (Dormindo) return "Hã?... Fala baixo, o pessoal está dormindo.";
            string ola = Pedido(out _) ? "Tá apertado por aqui. Se puder ajudar, a gente não esquece."
                : Serraria ? "A serraria ainda corta madeira. Se precisar de tábua, é com a gente."
                : "Bem-vindo à North Shore. Aqui ninguém passa fome, mas ninguém trabalha de graça.";
            // (a dica da preferência só para quem pode ser convidado: o morador, depois do primeiro pedido entregue)
            if (!_s.PodeSerConvidado) return ola;
            string dica = GanchosDoRefugio.DicaDaPreferencia?.Invoke(_s);
            return string.IsNullOrEmpty(dica) ? ola : ola + " " + dica;
        }

        public List<Pergunta> Perguntas()
        {
            var lista = new List<Pergunta>();
            if (Dormindo)
            {
                lista.Add(new Pergunta("Até mais.", "Hmm...") { fecha = true });
                return lista;
            }
            var l = Lugar;
            bool serraria = Serraria;
            bool temPedido = Pedido(out var b);
            var item = (Item)b.item;
            string doPedido = temPedido ? Itens.ComNumero(item, b.quantos) : "";

            lista.Add(new Pergunta("Quem são vocês?", serraria
                ? "Os da serraria e quem chegou depois. Madeira não falta."
                : "Gente da cidade que achou um canto longe dos mortos. Tem regra, mas tem comida."));
            lista.Add(new Pergunta("O que vocês fazem aqui?", serraria
                ? "Tábua, tora, prego. E muro, se você tiver onde pôr."
                : "Munição de prego e parafuso, e remédio quando dá. Troca com a gente."));
            lista.Add(new Pergunta("Precisam de alguma coisa?", temPedido
                ? $"Se tiver {doPedido}, resolve a semana."
                : "Está tudo certo por agora. Volta daqui a uns dias."));

            if (temPedido && l != null)
            {
                var inv = JogadorRede.Local != null ? JogadorRede.Local.Inventario : null;
                int tenho = inv != null ? inv.Quantos(item) : 0;
                int lugar = l.Indice;
                lista.Add(new Pergunta($"Entregar: {doPedido} (você tem {tenho})", "Deixa eu ver...")
                {
                    acao = () => SobreviventesDoMundo.Instancia?.PedirEntregaNaBase(lugar),
                });
            }

            // o convite para o refúgio (o de hoje: o ConversaDeRecrutar confere o PodeSerConvidado, a origem Base e as vagas); cada
            // ação dele também avisa o anfitrião para marcar o recrutado da base (o ConvidarDaBase, depois do ConviteRpc)
            if (l != null && _s.Identidade.Value.papel == PapelDoSobrevivente.Morador)
            {
                int antes = lista.Count;
                GanchosDoRefugio.PerguntasDeConvite?.Invoke(_s, lista);
                int lugar = l.Indice, semente = _s.Identidade.Value.semente;
                for (int k = antes; k < lista.Count; k++)
                {
                    var p = lista[k];
                    var acao = p.acao;
                    if (acao == null) continue;
                    p.acao = () =>
                    {
                        acao();
                        SobreviventesDoMundo.Instancia?.PedirConviteDaBase(lugar, semente);
                    };
                }
            }

            // "Até mais." sempre por último (e no máximo 9 perguntas)
            if (lista.Count > MaximoDePerguntas - 1) lista.RemoveRange(MaximoDePerguntas - 1, lista.Count - (MaximoDePerguntas - 1));
            lista.Add(new Pergunta("Até mais.", "Cuidado com o clã da pedreira.", "Volta quando puder.") { fecha = true });
            return lista;
        }
    }
}
