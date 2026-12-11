using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.DiaZero;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A conversa com quem mora num acampamento da mata (10/12/2026, a Parte B do Docs/32: a etapa 5), posta no
    /// OnNetworkSpawn do acampado, em todas as máquinas. A saudação muda com o estado e o tipo do acampamento; as perguntas,
    /// com o estado (pedir, entregar, limpar, a dica, o convite do M6). O que muda o mundo vai para o anfitrião pelos Rpcs
    /// do SobreviventesDoMundo (SobreviventesDoMundo.Mata.cs), e a resposta de verdade volta pelo Responder. Quem dorme só
    /// resmunga: para pedir, entregar ou convidar, fale com quem está acordado.
    /// </summary>
    public sealed class ConversaDaMata : IConversavel
    {
        const int MaximoDePerguntas = 9;
        readonly Sobrevivente _s;

        public ConversaDaMata(Sobrevivente s) => _s = s;

        // o acampamento, pela identidade (igual em qualquer máquina)
        int A => _s != null ? _s.Identidade.Value.grupo - Sobrevivente.GrupoDaMata : -1;
        EstadoDaMata Estado => SobreviventesDoMundo.EstadoDaMataDe(A);
        AcampamentoDaMata Dados => AcampamentosDaMata.Instancia != null ? AcampamentosDaMata.Instancia.Dados(A) : default;
        bool Dormindo => _s != null && _s.Atividade == AtividadeDoNpc.Dormindo;

        public string NomeNaConversa => _s != null ? _s.Nome : "Sobrevivente";
        public Vector3 Onde => _s != null ? _s.transform.position : Vector3.zero;

        public bool PodeConversar
        {
            get
            {
                if (_s == null || !_s.IsSpawned || _s.Morto) return false;
                var e = Estado;
                return e != EstadoDaMata.Hostis && e != EstadoDaMata.Vazio;
            }
        }

        // ele está no posto: não precisa parar (e o cliente não manda nele)
        public void AoConversar(bool comecou) { }

        public string Saudacao()
        {
            if (Dormindo) return "Hã?... Fala baixo, o pessoal está dormindo.";
            var d = Dados;
            var tipo = (TipoDaMata)d.tipo;
            switch (Estado)
            {
                case EstadoDaMata.Limpando:
                    return "Estão vindo! Fica perto da fogueira!";
                case EstadoDaMata.Amigos:
                {
                    string ola = tipo switch
                    {
                        TipoDaMata.Familia => "Olha quem voltou. Senta aí, a fogueira é sua também.",
                        TipoDaMata.Cacadores => "Bom te ver. A caça anda fraca, mas a companhia melhorou.",
                        _ => "Você de novo! Pensei que nunca ia ver alguém voltar.",
                    };
                    string dica = GanchosDoRefugio.DicaDaPreferencia?.Invoke(_s);
                    return string.IsNullOrEmpty(dica) ? ola : ola + " " + dica;
                }
                default:
                    if (d.pedido == (byte)TipoDePedido.Limpar)
                        return tipo switch
                        {
                            TipoDaMata.Familia => "Tem zumbi rondando a gente toda noite. Não dá para dormir.",
                            TipoDaMata.Cacadores => "Eles estão cercando o acampamento. Faltam braços.",
                            _ => "Os mortos acharam a gente. Logo vamos ter de fugir de novo.",
                        };
                    return tipo switch
                    {
                        TipoDaMata.Familia => "Calma. Somos só nós. A gente não quer confusão.",
                        TipoDaMata.Cacadores => "Mão longe da arma, amigo. A mata é grande para todo mundo.",
                        _ => "Você veio da cidade? Lá ainda tem gente viva?",
                    };
            }
        }

        public List<Pergunta> Perguntas()
        {
            var lista = new List<Pergunta>();
            if (Dormindo)
            {
                lista.Add(new Pergunta("Até mais.", "Hmm...") { fecha = true });
                return lista;
            }
            int a = A;
            var d = Dados;
            var tipo = (TipoDaMata)d.tipo;
            var estado = Estado;
            var pedido = (TipoDePedido)d.pedido;
            string doPedido = d.item != Item.Nada ? Itens.ComNumero(d.item, d.quantos) : "";

            lista.Add(new Pergunta("Quem são vocês?", tipo switch
            {
                TipoDaMata.Familia => "Era uma família inteira. Sobrou o que você vê.",
                TipoDaMata.Cacadores => "A gente caçava aqui antes de tudo. Agora caça para comer.",
                _ => "A gente fugiu de Lakewood quando a cidade caiu.",
            }));

            if (estado == EstadoDaMata.Pedindo)
            {
                lista.Add(new Pergunta("Do que vocês precisam?", pedido switch
                {
                    TipoDePedido.Comida => $"Se tiver {doPedido}, resolve a nossa semana.",
                    TipoDePedido.Remedio => $"Alguém aqui está com febre. {Maiuscula(doPedido)} faria muita diferença.",
                    TipoDePedido.Item => $"Precisamos de {doPedido}. Coisa simples, mas não achamos em lugar nenhum.",
                    _ => "Ajuda a gente a dar conta dos zumbis que rondam aqui. Eles vêm em bando.",
                }));
                if (pedido != TipoDePedido.Limpar)
                {
                    var inv = JogadorRede.Local != null ? JogadorRede.Local.Inventario : null;
                    int tenho = inv != null ? inv.Quantos(d.item) : 0;
                    lista.Add(new Pergunta($"Entregar: {doPedido} (você tem {tenho})", "Deixa eu ver...")
                    {
                        acao = () => SobreviventesDoMundo.Instancia?.PedirEntregaNaMata(a),
                    });
                }
                else
                    lista.Add(new Pergunta("Pode deixar. Eu cuido dos zumbis.", "Eles vêm do lado de lá. Não deixa chegar na fogueira.")
                    {
                        acao = () => SobreviventesDoMundo.Instancia?.PedirLimparNaMata(a),
                    });
            }

            if (estado == EstadoDaMata.Amigos)
            {
                if (d.dica == 0)
                    lista.Add(new Pergunta("Sabe de mais alguém por aqui?", "Deixa eu pensar...")
                    {
                        acao = () => SobreviventesDoMundo.Instancia?.PedirDicaNaMata(a),
                    });
                // o convite para o refúgio (M6)
                GanchosDoRefugio.PerguntasDeConvite?.Invoke(_s, lista);
            }

            // "Até mais." sempre por último (e no máximo 9 perguntas)
            if (lista.Count > MaximoDePerguntas - 1) lista.RemoveRange(MaximoDePerguntas - 1, lista.Count - (MaximoDePerguntas - 1));
            lista.Add(new Pergunta("Até mais.", "Cuidado na trilha.", "Volta quando puder.") { fecha = true });
            return lista;
        }

        static string Maiuscula(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    }
}
