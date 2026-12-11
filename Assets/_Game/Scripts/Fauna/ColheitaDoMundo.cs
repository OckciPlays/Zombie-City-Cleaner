using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Fauna
{
    /// <summary>O que se colhe num ponto (06/12/2026, Docs/31-A-Vegetacao-Nova.md).</summary>
    public enum TipoDeColheita : byte
    {
        /// <summary>O pé de mirtilo (o arbusto fica; os frutos somem): 2 a 4 punhados de mirtilos.</summary>
        Mirtilo,
        /// <summary>O cacho de cogumelos no tronco caído: 1 ou 2 cogumelos.</summary>
        CachoDoTronco,
        /// <summary>O cogumelo do chão comestível (o Boletus, a Macrolepiota): 1 cogumelo.</summary>
        CogumeloDoChao,
        /// <summary>A Amanita (venenosa; o jogador não sabe: o texto é o de qualquer cogumelo): 1 Amanita.</summary>
        Amanita,
    }

    /// <summary>
    /// Um ponto de colheita (06/12/2026): a chave (<see cref="ChaveDaColheita.De"/> da posição; com 0, o
    /// <see cref="ColheitaDoMundo.Registrar"/> calcula), o tipo, onde fica a origem da malha (o pé no chão; o cacho na
    /// superfície do tronco), o giro, a escala e a variação.
    /// <para>
    /// A variação é o índice da malha no catálogo (<see cref="VegetacaoDaMata"/>): o mirtilo em <c>mirtilos</c>; o cogumelo do
    /// chão em <c>cogumelosDoChao</c>; a Amanita em <c>amanitas</c>; o cacho do tronco na lista dos de cima seguida da dos de
    /// lado (de 0 a <c>cachosDoTopo.Length - 1</c>, um do alto do tronco, com a normal da superfície em +Y do giro; dali para
    /// cima, <c>cachosDoLado[variacao - cachosDoTopo.Length]</c>, com a normal em +Z do giro). Veja
    /// <see cref="ColheitaNaTela.MalhaDe"/>.
    /// </para>
    /// </summary>
    [Serializable]
    public struct PontoDeColheita
    {
        public uint chave;
        public TipoDeColheita tipo;
        public Vector3 posicao;
        public Quaternion giro;
        public float escala;
        public int variacao;
    }

    /// <summary>
    /// Os pontos de colheita do mundo (06/12/2026, Docs/31-A-Vegetacao-Nova.md), em todas as máquinas: quem planta a mata (a
    /// mata do teste do E; o Lakewood depois) registra os pontos dela, os mesmos em todas as máquinas (sorteados pela mesma
    /// semente), com um dono (ele mesmo) para tirar depois. O estado (o que já foi colhido) fica no
    /// <see cref="FaunaDoMundo"/> (FaunaDoMundo.Colheita.cs), pela chave; o desenho e os gatilhos do E, no
    /// <see cref="ColheitaNaTela"/>.
    /// </summary>
    public static class ColheitaDoMundo
    {
        static readonly Dictionary<object, PontoDeColheita[]> _porDono = new Dictionary<object, PontoDeColheita[]>();
        static readonly List<object> _donos = new List<object>();
        static readonly List<PontoDeColheita> _todos = new List<PontoDeColheita>();
        static readonly Dictionary<uint, int> _indice = new Dictionary<uint, int>();

        /// <summary>Todos os pontos registrados (na ordem dos donos). Muda só no <see cref="Registrar"/> e no <see cref="Remover"/>.</summary>
        public static IReadOnlyList<PontoDeColheita> Todos => _todos;

        /// <summary>Sobe a cada mudança da lista (quem guarda algo pelos índices de <see cref="Todos"/> refaz).</summary>
        public static int Versao { get; private set; }

        /// <summary>A lista mudou (um dono registrou ou tirou os pontos dele).</summary>
        public static event Action Mudou;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar()
        {
            _porDono.Clear();
            _donos.Clear();
            _todos.Clear();
            _indice.Clear();
            Versao = 0;
            Mudou = null;
        }

        /// <summary>
        /// Os pontos de um dono (copiados; os de antes do mesmo dono saem). A chave 0 é calculada pela posição. Duas chaves
        /// iguais (dois pontos a menos de 0,25 m) ficam com o primeiro na busca, e o aviso vai ao Console.
        /// </summary>
        public static void Registrar(object dono, IList<PontoDeColheita> pontos)
        {
            if (dono == null) return;
            var copia = new PontoDeColheita[pontos != null ? pontos.Count : 0];
            for (int i = 0; i < copia.Length; i++)
            {
                var p = pontos[i];
                if (p.chave == 0) p.chave = ChaveDaColheita.De(p.posicao);
                if (p.escala <= 0f) p.escala = 1f;
                if (p.giro.x == 0f && p.giro.y == 0f && p.giro.z == 0f && p.giro.w == 0f) p.giro = Quaternion.identity;
                copia[i] = p;
            }
            if (!_porDono.ContainsKey(dono)) _donos.Add(dono);
            _porDono[dono] = copia;
            Refazer();
        }

        /// <summary>Tira os pontos de um dono (a mata saiu da cena).</summary>
        public static void Remover(object dono)
        {
            if (dono == null || !_porDono.Remove(dono)) return;
            _donos.Remove(dono);
            Refazer();
        }

        /// <summary>O ponto da chave (falso: nenhum registrado com ela).</summary>
        public static bool Achar(uint chave, out PontoDeColheita ponto)
        {
            if (_indice.TryGetValue(chave, out int i))
            {
                ponto = _todos[i];
                return true;
            }
            ponto = default;
            return false;
        }

        /// <summary>Há um ponto com esta chave.</summary>
        public static bool Existe(uint chave) => _indice.ContainsKey(chave);

        static void Refazer()
        {
            _todos.Clear();
            _indice.Clear();
            int repetidas = 0;
            foreach (var d in _donos)
                foreach (var p in _porDono[d])
                {
                    if (_indice.ContainsKey(p.chave)) repetidas++;
                    else _indice.Add(p.chave, _todos.Count);
                    _todos.Add(p);
                }
            if (repetidas > 0)
                Debug.LogWarning($"[Colheita] {repetidas} ponto(s) com a chave de outro (a menos de 0,25 m): colher um colhe os dois.");
            Versao++;
            Mudou?.Invoke();
        }
    }
}
