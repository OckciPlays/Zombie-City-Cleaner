using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.DiaZero;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A conversa com o recrutado no refúgio (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8), posta no OnNetworkSpawn do
    /// recrutado, em todas as máquinas. A ficha vem da lista de rede pelo id (o grupo da identidade menos 6000). A saudação
    /// diz como ele está (a fome, o cansaço, a vida ou o trabalho); as perguntas trocam o trabalho (vale na próxima saída),
    /// dizem como ele está (sem números: os números ficam no F1) e dispensam (com a confirmação, só nesta máquina). O que muda
    /// o mundo vai para o anfitrião pelos Rpcs do SobreviventesDoMundo (SobreviventesDoMundo.Recrutados.cs), e a resposta
    /// volta pelo Responder. Abrir e fechar a conversa também vai ao anfitrião: o corpo para e olha para quem fala.
    /// </summary>
    public sealed class ConversaDoRecrutado : IConversavel
    {
        readonly Sobrevivente _s;

        // quem está confirmando a dispensa (por id, só nesta máquina)
        static readonly HashSet<ushort> _confirmarDispensa = new HashSet<ushort>();
        // o texto das perguntas de trabalho, por id: refeito só quando o trabalho muda
        static readonly Dictionary<ushort, (byte trabalho, string[] textos)> _textos = new Dictionary<ushort, (byte, string[])>();

        static readonly string[] Pedidos = { "Descanse por hoje.", "Vá coletar material.", "Vá explorar a região.", "Fique de guarda." };
        // (a ordem das perguntas: coletar, explorar, guarda, descansar)
        static readonly TrabalhoDoRecrutado[] OrdemDosPedidos =
        {
            TrabalhoDoRecrutado.Coletor, TrabalhoDoRecrutado.Explorador, TrabalhoDoRecrutado.Guarda, TrabalhoDoRecrutado.Descanso,
        };

        public ConversaDoRecrutado(Sobrevivente s) => _s = s;

        ushort Id => _s != null ? _s.FichaNaRede : (ushort)0;
        bool Dormindo => _s != null && _s.Atividade == AtividadeDoNpc.Dormindo;
        bool Mulher => _s != null && _s.Mulher;

        // a ficha na lista de rede (em qualquer máquina)
        bool Ficha(out FichaNaRede ficha)
        {
            ficha = default;
            var mundo = SobreviventesDoMundo.Instancia;
            var fichas = mundo != null && mundo.IsSpawned ? mundo.Fichas : null;
            ushort id = Id;
            if (fichas == null || id == 0) return false;
            for (int i = 0; i < fichas.Count; i++)
                if (fichas[i].id == id)
                {
                    ficha = fichas[i];
                    return true;
                }
            return false;
        }

        public string NomeNaConversa => _s != null ? _s.Nome : "Sobrevivente";
        public Vector3 Onde => _s != null ? _s.transform.position : Vector3.zero;

        // (quem está fora ou a caminho não tem corpo; quem foi dispensado sai da lista e a conversa fecha)
        public bool PodeConversar => _s != null && _s.IsSpawned && !_s.Morto && !_s.Partindo && Ficha(out var f)
                                     && f.estado == (byte)EstadoDoRecrutado.NaBase;

        public void AoConversar(bool comecou)
        {
            ushort id = Id;
            if (comecou) _confirmarDispensa.Remove(id);
            if (id != 0) SobreviventesDoMundo.Instancia?.PedirConversaDoRecrutado(id, comecou);
        }

        public string Saudacao()
        {
            if (Dormindo) return "Hã?... Fala baixo, o pessoal está dormindo.";
            if (!Ficha(out var f)) return "...";
            bool m = Mulher;
            if (f.fome < 30) return "Tô com fome, chefe. O depósito está vazio?";
            if (f.cansaco >= 80) return "Não aguento mais. Preciso dormir numa cama de verdade.";
            if (f.vida < 50) return $"Ainda estou {(m ? "machucada" : "machucado")}. A enfermaria ajudaria.";
            return (TrabalhoDoRecrutado)f.trabalho switch
            {
                TrabalhoDoRecrutado.Coletor => "Amanhã cedo eu saio para buscar material.",
                TrabalhoDoRecrutado.Explorador => "Tem muita coisa lá fora que a gente não conhece.",
                TrabalhoDoRecrutado.Guarda => "Daqui eu vejo quem chega.",
                _ => "Bom ter um teto de novo.",
            };
        }

        public List<Pergunta> Perguntas()
        {
            var lista = new List<Pergunta>();
            if (Dormindo)
            {
                lista.Add(new Pergunta("Até mais.", "Hmm...") { fecha = true });
                return lista;
            }
            ushort id = Id;
            if (!Ficha(out var f) || id == 0)
            {
                lista.Add(new Pergunta("Até mais.", "Até.") { fecha = true });
                return lista;
            }
            if (_confirmarDispensa.Contains(id))
            {
                lista.Add(new Pergunta("Sim, pode ir. Obrigado por tudo.", "Entendi. Boa sorte para vocês.")
                {
                    acao = () =>
                    {
                        _confirmarDispensa.Remove(id);
                        SobreviventesDoMundo.Instancia?.PedirDispensar(id);
                    },
                });
                lista.Add(new Pergunta("Não, fica. Esquece o que eu disse.", "Ufa.") { acao = () => _confirmarDispensa.Remove(id) });
                return lista;
            }
            bool m = Mulher;
            lista.Add(new Pergunta("Como você está?", ComoEsta(f, m)));
            var textos = TextosDosPedidos(id, f.trabalho);
            for (int i = 0; i < OrdemDosPedidos.Length; i++)
            {
                var trabalho = OrdemDosPedidos[i];
                lista.Add(new Pergunta(textos[i], "...") { acao = () => SobreviventesDoMundo.Instancia?.PedirTrabalho(id, trabalho) });
            }
            lista.Add(new Pergunta("Pode seguir seu caminho.", "Tem certeza? Eu saio hoje mesmo.") { acao = () => _confirmarDispensa.Add(id) });
            lista.Add(new Pergunta("Até mais.", "Até mais.", "Cuidado aí fora.") { fecha = true });
            return lista;
        }

        // os textos dos pedidos de trabalho, com "(agora)" no trabalho atual
        static string[] TextosDosPedidos(ushort id, byte trabalho)
        {
            if (_textos.TryGetValue(id, out var guardado) && guardado.trabalho == trabalho) return guardado.textos;
            var textos = new string[OrdemDosPedidos.Length];
            for (int i = 0; i < OrdemDosPedidos.Length; i++)
            {
                var t = OrdemDosPedidos[i];
                string texto = Pedidos[(int)t];
                textos[i] = (byte)t == trabalho ? texto + " (agora)" : texto;
            }
            _textos[id] = (trabalho, textos);
            return textos;
        }

        // três frases, sem números: a fome, o cansaço e a vida
        static string ComoEsta(in FichaNaRede f, bool mulher)
        {
            string fome = f.fome >= 70 ? "Comi bem." : f.fome >= 30 ? "Tô com um pouco de fome." : f.fome > 0 ? "Tô com fome." : "Faz dias que não como direito.";
            string cansaco = f.cansaco < 40 ? "Dormi bem." : f.cansaco < 80 ? (mulher ? "Tô cansada." : "Tô cansado.") : "Não paro em pé.";
            string vida = f.vida >= 80 ? "" : f.vida >= 50 ? " Uns arranhões, nada sério." : $" Tô {(mulher ? "machucada" : "machucado")}.";
            return fome + " " + cansaco + vida;
        }
    }
}
