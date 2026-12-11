using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.DiaZero;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// As perguntas do convite para o refúgio (10/12/2026, a Parte B do Docs/32: a etapa 6), em qualquer máquina: a dica da
    /// preferência (na saudação) e as perguntas pelo estado do candidato (Livre, Recusou, Esperando). A ConversaDaMata (M5)
    /// chama pelos GanchosDoRefugio; o carro quebrado usa a ConversaDoCarro (abaixo), aberta pelo E do CarroQuebradoNaMira.
    /// O que muda o mundo vai ao anfitrião (PedirConvite, PedirDesistir); a resposta volta pelo TelaDeConversa.Responder.
    /// </summary>
    public static class ConversaDeRecrutar
    {
        // o menu dos argumentos aberto (só uma conversa por vez: a chave de quem está nela)
        static ChaveDoNpc _aberto;
        static bool _temAberto;

        // o pedido que acabou de ir ao anfitrião (no cliente): o convite fica escondido enquanto o candidato da lista de rede
        // continua igual ao de antes do pedido, por até SegundosDoPedido. O TelaDeConversa.Escolher refaz as perguntas logo
        // depois da ação, e a resposta do anfitrião (o Rpc) costuma chegar ANTES do delta da lista (o NGO manda o Rpc na hora e
        // o delta no fim do tique): sem isso, a resposta mostrava as perguntas velhas ("Tenho um refúgio..." depois do aceite)
        static ChaveDoNpc _pedido;
        static CandidatoNaRede _antesDoPedido;
        static bool _tinhaAntesDoPedido;
        static float _pedidoEm = -100f;
        const float SegundosDoPedido = 3f;

        const string TextoDoPresenteQueFalta = "Não tenho nada para dar agora. (presente: 2 sopas, 2 pilhas, um kit médico ou um antibiótico)";

        /// <summary>A dica da preferência (a saudação a soma no fim; a saudação só é lida quando a conversa abre).</summary>
        public static string Dica(IRecrutavel r)
        {
            if (r == null) return null;
            // (a conversa abriu agora: o menu dos argumentos de uma conversa antiga não fica aberto, e um pedido velho não
            // esconde mais o convite)
            _temAberto = false;
            _pedidoEm = -100f;
            return r.Prefere switch
            {
                ArgumentoDoRecrutamento.Seguranca => "Toda noite eu acordo achando que ouvi eles.",
                ArgumentoDoRecrutamento.Comida => "Faz dias que eu sonho com um prato de comida quente.",
                ArgumentoDoRecrutamento.Amizade => "Às vezes sinto falta só de conversar com alguém.",
                _ => "Aqui ninguém dá nada de graça, né?",
            };
        }

        /// <summary>As perguntas do convite, somadas à lista (quem chama põe o "Até mais." depois).</summary>
        public static void Perguntas(IRecrutavel r, List<Pergunta> lista)
        {
            if (r == null || lista == null || !RegrasDaParteB.Ligada) return;
            var refugio = RefugioDoMundo.Instancia;
            if (refugio == null || !r.PodeSerConvidado) return;
            var chave = r.Chave;
            if (chave.origem == OrigemDoNpc.Nenhuma) return;
            bool tem = refugio.CandidatoDe(chave, out var cand);
            if (EsperandoAResposta(chave, tem, cand)) return;
            var estado = tem ? (EstadoDoCandidato)cand.estado : EstadoDoCandidato.Livre;
            switch (estado)
            {
                case EstadoDoCandidato.Saiu:
                case EstadoDoCandidato.Perdido:
                    return;   // (ele já foi, ou não quer mais saber)
                case EstadoDoCandidato.Esperando:
                {
                    float falta = 24f * RegrasDaParteB.DiasDeEspera - (RegrasDaParteB.HorasAgora - cand.desde);
                    int dias = Mathf.Clamp(Mathf.CeilToInt(falta / 24f), 1, RegrasDaParteB.DiasDeEspera);
                    lista.Add(new Pergunta("Ainda quer vir?", dias == 1
                        ? "Quero. Assim que abrir uma vaga, eu vou. Espero mais um dia."
                        : $"Quero. Assim que abrir uma vaga, eu vou. Espero mais uns {dias} dias."));
                    lista.Add(new Pergunta("Esquece, não vai dar.", "Tudo bem. Eu entendo.")
                    {
                        acao = () =>
                        {
                            MarcarOPedido(chave);
                            SobreviventesDoMundo.Instancia?.PedirDesistir(chave);
                        },
                    });
                    return;
                }
                case EstadoDoCandidato.Recusou when RegrasDaParteB.Hoje <= cand.dia:
                    lista.Add(new Pergunta("Pensou no convite?", "Já falei: hoje não. Pergunta amanhã."));
                    return;
            }

            int nivel = ConstrucoesNoMundo.NivelDoRefugio();
            if (!(_temAberto && _aberto.Equals(chave)) || nivel == 0)
            {
                lista.Add(new Pergunta("Tenho um refúgio. Quer vir com a gente?",
                    nivel == 0 ? "Que refúgio? Primeiro arruma um lugar de verdade, com fogo, muro e cama." : "Me convence.")
                {
                    acao = () =>
                    {
                        if (ConstrucoesNoMundo.NivelDoRefugio() == 0)
                        {
                            // (não passa pelo anfitrião: o aviso no HUD é local, na máquina de quem conversa)
                            InventarioJogador.AvisoLocal("Monte o núcleo da base para ter um refúgio");
                            _temAberto = false;
                            return;
                        }
                        _aberto = chave;
                        _temAberto = true;
                    },
                });
                return;
            }

            // o menu aberto: os 4 argumentos (a chance de cada um no texto) e o "Deixa para lá"
            int tentativas = tem ? cand.tentativas : 0;
            int seguranca = RefugioDoMundo.Chance(r, ArgumentoDoRecrutamento.Seguranca, tentativas);
            int comida = RefugioDoMundo.Chance(r, ArgumentoDoRecrutamento.Comida, tentativas);
            int amizade = RefugioDoMundo.Chance(r, ArgumentoDoRecrutamento.Amizade, tentativas);
            bool mulher = r.Corpo != null && r.Corpo.Mulher;
            lista.Add(Argumento($"Lá tem muro e gente armada. (segurança, {seguranca}%)", chave, ArgumentoDoRecrutamento.Seguranca));
            lista.Add(Argumento($"Lá ninguém passa fome. (comida, {comida}%)", chave, ArgumentoDoRecrutamento.Comida));
            lista.Add(Argumento($"Você não precisa ficar {(mulher ? "sozinha" : "sozinho")}. (amizade, {amizade}%)", chave, ArgumentoDoRecrutamento.Amizade));
            var j = JogadorRede.Local;
            if (RefugioDoMundo.AcharPresente(j != null ? j.Inventario : null, out _, out _, out string presente))
            {
                int c = RefugioDoMundo.Chance(r, ArgumentoDoRecrutamento.Presente, tentativas);
                lista.Add(Argumento($"Toma, é para você: {presente}. (presente, {c}%)", chave, ArgumentoDoRecrutamento.Presente));
            }
            else lista.Add(new Pergunta(TextoDoPresenteQueFalta, "Então fica para outra hora."));
            lista.Add(new Pergunta("Deixa para lá.", "Tudo bem. Se mudar de ideia, me fala.") { acao = () => _temAberto = false });
        }

        static Pergunta Argumento(string texto, ChaveDoNpc chave, ArgumentoDoRecrutamento arg) => new Pergunta(texto, "...")
        {
            acao = () =>
            {
                _temAberto = false;   // (o menu fecha a cada argumento; a resposta decide o que vem depois)
                MarcarOPedido(chave);
                SobreviventesDoMundo.Instancia?.PedirConvite(chave, (byte)arg);
            },
        };

        // no cliente: guarda o candidato de antes do pedido (no anfitrião, o Rpc roda na hora e a lista já está nova)
        static void MarcarOPedido(ChaveDoNpc chave)
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer) return;
            _pedido = chave;
            _tinhaAntesDoPedido = RefugioDoMundo.Instancia != null && RefugioDoMundo.Instancia.CandidatoDe(chave, out _antesDoPedido);
            _pedidoEm = Time.unscaledTime;
        }

        // o refazer do próprio clique e o da resposta, com o candidato ainda igual ao de antes: o convite some (a fala da
        // resposta fica, com o "Até mais."). Quando a resposta não muda o candidato ("Chega mais perto", "Agora não"), as
        // perguntas voltam no próximo refazer depois de SegundosDoPedido (ao conversar de novo)
        static bool EsperandoAResposta(ChaveDoNpc chave, bool tem, CandidatoNaRede cand)
        {
            if (Time.unscaledTime - _pedidoEm > SegundosDoPedido || !_pedido.Equals(chave)) return false;
            return tem == _tinhaAntesDoPedido && (!tem || cand.Equals(_antesDoPedido));
        }
    }

    /// <summary>
    /// A conversa com quem estava no carro quebrado ajudado (10/12/2026, a Parte B do Docs/32: a etapa 6). O carro não tem
    /// IConversavel: o E do CarroQuebradoNaMira (Sobrevivente.Estrada.cs) abre esta, só com as perguntas do convite.
    /// </summary>
    public sealed class ConversaDoCarro : IConversavel
    {
        readonly Sobrevivente _s;

        public ConversaDoCarro(Sobrevivente s) => _s = s;

        public static void Abrir(Sobrevivente s)
        {
            if (s == null) return;
            TelaDeConversa.Abrir(new ConversaDoCarro(s));
        }

        public string NomeNaConversa => _s != null ? _s.Nome : "Sobrevivente";
        public Vector3 Onde => _s != null ? _s.transform.position : Vector3.zero;

        // vivo e o carro ainda ajudado (quem aceitou e já parte continua na conversa até sair dos 4,5 m: dá para ler a resposta)
        public bool PodeConversar
        {
            get
            {
                if (_s == null || !_s.IsSpawned || _s.Morto) return false;
                var c = _s.Chave;
                var carros = CarrosQuebradosDoMundo.Instancia;
                return c.origem == OrigemDoNpc.Carro && carros != null && carros.Estado(c.lugar) == EstadoDoCarroQuebrado.Ajudados;
            }
        }

        public string Saudacao() => "Valeu de novo pelo pneu. " + ConversaDeRecrutar.Dica(_s);

        public List<Pergunta> Perguntas()
        {
            var lista = new List<Pergunta>();
            ConversaDeRecrutar.Perguntas(_s, lista);
            lista.Add(new Pergunta("Até mais.", "Até mais. Cuidado na estrada.", "Valeu. A gente se vê.") { fecha = true });
            return lista;
        }

        public void AoConversar(bool comecou) { }
    }
}
