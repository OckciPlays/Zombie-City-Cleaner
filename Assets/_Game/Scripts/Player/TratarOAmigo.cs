using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O curativo no amigo (05/11/2026, a fase 3 do sistema de vida, a pedido: "Mirar e segurar E"), só no dono. Mirando
    /// num amigo machucado a até <see cref="Tratamento.AlcanceDoAmigo"/>, aparece o que dá para fazer nele com o que está na
    /// SUA mochila ("Enfaixar o braço esquerdo de Ana com a atadura"); segurar o E começa o curativo
    /// (<see cref="Tratamento.ComecarNoAmigo"/>: a barra, os sons, a pose; o amigo é avisado). As opções saem das mesmas
    /// regras do próprio corpo (<see cref="PartesDoCorpo.PodeTratar"/>, com o corpo do amigo que vem pela rede): o sangue
    /// primeiro, depois o osso, a infecção (o antibiótico), a febre (o xarope), o resto.
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), as opções vêm na lista do E e a roda escolhe: este componente põe um
    /// <see cref="AmigoNaMira"/> em cada outro jogador (a cápsula dele é o que a mira do E pega) e guarda as regras. Antes,
    /// ele lia o E sozinho e desenhava a própria lista embaixo da mira (tocar o E trocava a opção, segurar começava).
    /// </summary>
    public class TratarOAmigo : MonoBehaviour
    {
        /// <summary>Segurar o E por tanto (s) começa o curativo ou acorda o amigo.</summary>
        internal const float SegurarPor = 0.35f;
        /// <summary>As opções são refeitas de tempos em tempos (s), e não a cada quadro.</summary>
        internal const float RefazerACada = 0.25f;
        const float ProcurarAmigosACada = 0.5f;   // s: quem entrou no jogo depois ganha o AmigoNaMira

        JogadorRede _rede;
        VidaJogador _vida;
        InventarioJogador _inventario;
        TelaDoInventario _tela;
        float _proximaProcura;
        static readonly HashSet<Item> _vistos = new HashSet<Item>();

        /// <summary>Um curativo que dá para fazer no amigo: a primeira pilha do item na mochila e a parte dele.</summary>
        internal struct Curativo
        {
            public ushort id;
            public Item item;
            public ParteDoCorpo parte;
            public int prioridade;
        }

        void Awake()
        {
            _rede = GetComponent<JogadorRede>();
            _vida = GetComponent<VidaJogador>();
            _inventario = GetComponent<InventarioJogador>();
            _tela = GetComponent<TelaDoInventario>();
        }

        // (04/12/2026, a etapa 2 do Docs/28) cada outro jogador ganha o AmigoNaMira, que a mira do E acha na cápsula dele; a
        // cada 0,5 s, para quem chegou depois (o E, a lista e a barra do segurar são do ArmaJogador)
        void Update()
        {
            if (Time.time < _proximaProcura) return;
            _proximaProcura = Time.time + ProcurarAmigosACada;
            var todos = JogadorRede.Todos;
            for (int i = 0; i < todos.Count; i++)
            {
                var j = todos[i];
                if (j == null || j == _rede || j.TryGetComponent<AmigoNaMira>(out _)) continue;
                j.gameObject.AddComponent<AmigoNaMira>();
            }
        }

        /// <summary>
        /// O jogador local pode cuidar de um amigo agora: no controle, sem a tela do inventário, de pé (nem caído, nem
        /// desmaiado, nem dormindo), fora do carro e sem outro curativo correndo.
        /// </summary>
        internal bool PodeCuidar => _rede != null && _rede.IsSpawned && _rede.IsOwner && MenuOnline.Controla && !MenuOnline.Cinema && !ModoVideo.Ligado
                                    && (_tela == null || !_tela.Aberta) && _vida != null && !_vida.Caido.Value && !_vida.Desmaiado.Value && !_vida.Dormindo.Value
                                    && (_rede.Passageiro == null || !_rede.Passageiro.NoCarro)
                                    && (Tratamento.Local == null || !Tratamento.Local.Ativo);

        /// <summary>O amigo serve para o curativo: outro jogador, vivo, fora do carro e a até o alcance.</summary>
        internal bool Alcanca(JogadorRede j) =>
            j != null && j != _rede && j.AlvoValido && j.Vida != null && !Tratamento.NoCarro(j)
            && (j.transform.position - transform.position).sqrMagnitude <= Tratamento.AlcanceDoAmigo * Tratamento.AlcanceDoAmigo;

        /// <summary>
        /// O que dá para fazer no amigo com o que está na mochila (a primeira pilha de cada curativo), o pior primeiro (e, no
        /// empate, sempre na mesma ordem: a lista não pula de um quadro para o outro).
        /// </summary>
        internal void Curativos(JogadorRede alvo, List<Curativo> lista)
        {
            lista.Clear();
            if (alvo == null || alvo.Vida == null || _inventario == null || _inventario.Mochila == null) return;
            var e = alvo.Vida.Corpo.Value;
            float vida = alvo.Vida.Vida.Value, maxima = alvo.Vida.vidaMaxima;
            _vistos.Clear();
            var mochila = _inventario.Mochila;
            for (int i = 0; i < mochila.Count; i++)
            {
                var it = mochila[i];
                if (!PartesDoCorpo.EhTratamento(it.item) || !_vistos.Add(it.item)) continue;
                // o calmante (06/11/2026): só para o amigo abalado (a mente abaixo de 70)
                if (it.item == Item.Calmante && alvo.Vida.Sanidade.Value >= 70f) continue;
                if (PartesDoCorpo.CorpoTodo(it.item) || PartesDoCorpo.PelaBoca(it.item))
                {
                    var p = PartesDoCorpo.Sortear;
                    if (PartesDoCorpo.PodeTratar(e, vida, maxima, it.item, ref p, out _))
                        lista.Add(new Curativo { id = it.id, item = it.item, parte = p, prioridade = Prioridade(e, it.item, p) });
                    continue;
                }
                for (int k = 0; k < PartesDoCorpo.Quantas; k++)
                {
                    var p = (ParteDoCorpo)k;
                    if (it.item == Item.Tala && !PartesDoCorpo.EhMembro(p)) continue;
                    var aqui = p;
                    if (PartesDoCorpo.PodeTratar(e, vida, maxima, it.item, ref aqui, out _))
                        lista.Add(new Curativo { id = it.id, item = it.item, parte = p, prioridade = Prioridade(e, it.item, p) });
                }
            }
            lista.Sort(PelaOrdem);
        }

        static readonly System.Comparison<Curativo> PelaOrdem = (a, b) =>
            a.prioridade != b.prioridade ? a.prioridade.CompareTo(b.prioridade)
            : a.item != b.item ? ((int)a.item).CompareTo((int)b.item)
            : ((int)a.parte).CompareTo((int)b.parte);

        /// <summary>Começa o curativo no amigo (o mesmo de antes, no E segurado: o Tratamento confere tudo de novo).</summary>
        internal bool Comecar(JogadorRede alvo, in Curativo c) => Tratamento.Local != null && Tratamento.Local.ComecarNoAmigo(c.id, c.parte, alvo);

        /// <summary>Acorda o amigo desmaiado ou dormindo (o anfitrião confere).</summary>
        internal void Acordar(JogadorRede alvo)
        {
            if (_inventario != null) _inventario.AcordarOAmigo(alvo);
        }

        static int Prioridade(in EstadoDoCorpo e, Item item, ParteDoCorpo p)
        {
            if (e.Sepse && item == Item.Antibiotico) return 0;
            if (PartesDoCorpo.Valida(p) && e.Sangra(p) && (PartesDoCorpo.Enfaixa(item) || item == Item.KitMedico)) return item == Item.BandagemAntisseptica ? 1 : 2;
            if (item == Item.Tala) return 3;
            if (item == Item.Antibiotico) return 4;
            if (item == Item.Remedio && e.ComFebre) return 5;
            if (item == Item.Calmante) return 6;   // (a mente, 06/11/2026)
            if (item == Item.KitMedico) return 6;
            return 7;
        }

        // ------------------------------------------------------------------ os textos da lista (04/12/2026)

        /// <summary>O nome do amigo, ou null (sem nome: "o amigo" nas frases).</summary>
        internal static string NomeDe(JogadorRede j)
        {
            string nome = j != null ? j.Aparencia.Value.nome.ToString() : null;
            return string.IsNullOrEmpty(nome) ? null : nome;
        }

        /// <summary>
        /// "Enfaixar o braço esquerdo de Ana com a atadura", "Pôr a tala na perna direita de Ana", "Borrifar o spray no braço
        /// esquerdo de Ana", "Usar o kit médico em Ana", "Dar o antibiótico para Ana" (sem o nome: "do amigo", "no amigo",
        /// "para o amigo").
        /// </summary>
        internal static string Acao(Item item, ParteDoCorpo p, string nome)
        {
            string de = nome != null ? "de " + nome : "do amigo";
            if (PartesDoCorpo.PelaBoca(item))
                return $"Dar {(item == Item.Comprimidos ? "o analgésico" : Itens.NomeComArtigo(item))} para {nome ?? "o amigo"}";
            if (PartesDoCorpo.CorpoTodo(item)) return $"Usar o kit médico {(nome != null ? "em " + nome : "no amigo")}";
            if (item == Item.Tala) return $"Pôr a tala {PartesDoCorpo.NaParte(p)} {de}";
            if (item == Item.SprayAntisseptico) return $"Borrifar o spray {PartesDoCorpo.NaParte(p)} {de}";
            return $"Enfaixar {PartesDoCorpo.NomeComArtigo(p)} {de} com {Itens.NomeComArtigo(item)}";
        }

        /// <summary>"Acordar Ana (desmaiada)", "Acordar o amigo (dormindo)".</summary>
        internal static string TextoDeAcordar(JogadorRede j, string nome)
        {
            bool desmaiado = j != null && j.Vida != null && j.Vida.Desmaiado.Value;
            // (sem o nome, a frase diz "o amigo", e o estado concorda com ele: nada de "o amigo (desmaiada)")
            bool feminino = nome != null && j.Aparencia.Value.EhMulher;
            string estado = !desmaiado ? "dormindo" : feminino ? "desmaiada" : "desmaiado";
            return $"Acordar {nome ?? "o amigo"} ({estado})";
        }

        /// <summary>O amigo machucado, sem nada da mochila que sirva.</summary>
        internal static string SemCurativo(string nome) => $"Nenhum curativo da sua mochila serve para {nome ?? "o amigo"} agora";
    }
}
