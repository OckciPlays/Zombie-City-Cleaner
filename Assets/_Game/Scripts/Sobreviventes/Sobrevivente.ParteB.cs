using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (10/12/2026, a Parte B do Docs/32) O sobrevivente que pode ser convidado para o refúgio (o do carro quebrado ajudado e o
    /// do acampamento da mata amigo): a chave dele (igual em qualquer máquina), o nome, a preferência e o "partindo" (o M6
    /// escreve em Sobrevivente.Partida.cs; aqui só a leitura e a variável de rede, que o PodeSerConvidado precisa). O DaMata é
    /// do M5 (Sobrevivente.Mata.cs) e o DoRefugio do M8 (Sobrevivente.Refugio.cs).
    /// </summary>
    public partial class Sobrevivente : IRecrutavel
    {
        public const int GrupoDaMata = 5000, GrupoDosRecrutados = 6000;

        /// <summary>O corpo sorteado é de mulher (em qualquer máquina, depois do Vestir).</summary>
        internal bool Mulher => corpo != null && corpo.vestimenta != null && corpo.vestimenta.corpo == Roupas.SorteioDosNPCs.Mulher;

        public ChaveDoNpc Chave
        {
            get
            {
                var id = Identidade.Value;
                // (11/12/2026, a Parte C, lote 2) a pessoa de um acampamento que é base aliada (o grupo 1000 + a, igual em qualquer
                // máquina) tem a origem Base, com o lugar = o índice do acampamento
                var origem = DaEstrada ? OrigemDoNpc.Carro
                    : id.grupo >= GrupoDaMata && id.grupo < GrupoDaMata + 1000 ? OrigemDoNpc.Mata
                    : id.grupo >= AcampamentosDoMundo.GrupoBase && id.grupo < AcampamentosDoMundo.GrupoBase + 1000
                      && SobreviventesDoMundo.BaseAliadaDoAcampamento(id.grupo - AcampamentosDoMundo.GrupoBase) != null ? OrigemDoNpc.Base
                    : OrigemDoNpc.Nenhuma;
                int lugar = origem == OrigemDoNpc.Carro ? CenaNaRede : origem == OrigemDoNpc.Mata ? id.grupo - GrupoDaMata
                    : origem == OrigemDoNpc.Base ? id.grupo - AcampamentosDoMundo.GrupoBase : 0;
                return new ChaveDoNpc { origem = origem, indice = id.indice, lugar = (ushort)Mathf.Max(0, lugar), semente = id.semente };
            }
        }

        // o nome é lido a cada quadro (a tela da conversa, no OnGUI): guardado, e refeito só quando a semente ou o corpo mudam
        public string Nome
        {
            get
            {
                int semente = Identidade.Value.semente;
                bool mulher = Mulher;
                if (_nome == null || semente != _sementeDoNome || mulher != _mulherDoNome)
                {
                    _nome = NomesDosNpcs.Nome(semente, mulher);
                    _sementeDoNome = semente;
                    _mulherDoNome = mulher;
                }
                return _nome;
            }
        }
        string _nome;
        int _sementeDoNome;
        bool _mulherDoNome;
        public ArgumentoDoRecrutamento Prefere => RegrasDaParteB.PreferenciaDe(Identidade.Value.semente);

        public bool PodeSerConvidado
        {
            get
            {
                if (!IsSpawned || Morto || Partindo) return false;
                var c = Chave;
                if (c.origem == OrigemDoNpc.Carro)
                    return CarrosQuebradosDoMundo.Instancia != null && CarrosQuebradosDoMundo.Instancia.Estado(c.lugar) == EstadoDoCarroQuebrado.Ajudados;
                if (c.origem == OrigemDoNpc.Base)
                {
                    // (11/12/2026, a Parte C, lote 2) o morador de uma base aliada não hostil, depois do primeiro pedido entregue e
                    // antes do recrutado dela sair (um por base); os guardas e os comerciantes não saem
                    var acampamentos = AcampamentosDoMundo.Instancia;
                    var l = SobreviventesDoMundo.BaseAliadaDoAcampamento(c.lugar);
                    return acampamentos != null && l != null && !acampamentos.Hostil(c.lugar) && Identidade.Value.papel == PapelDoSobrevivente.Morador
                        && SobreviventesDoMundo.BaseAliada(l.Indice, out var b) && b.pedidos >= 1 && b.recrutou == 0;
                }
                return c.origem == OrigemDoNpc.Mata && SobreviventesDoMundo.EstadoDaMataDe(c.lugar) == EstadoDaMata.Amigos;
            }
        }

        public Sobrevivente Corpo => this;

        /// <summary>M6 escreve (Sobrevivente.Partida.cs); aqui só a leitura para os outros módulos.</summary>
        public bool Partindo => IsSpawned && _partindo.Value;
        readonly NetworkVariable<bool> _partindo = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    }
}
