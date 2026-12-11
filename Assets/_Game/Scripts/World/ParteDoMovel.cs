using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Uma parte que abre de um móvel novo no mundo (a porta, a gaveta, a tampa, o forno): a mira acha o colisor dela (um
    /// gatilho um pouco maior que ela, fora do NavMesh), e o E pede ao anfitrião para abrir ou fechar
    /// (<see cref="MobiliaNovaDoMundo.Alternar"/>): todos veem igual, e quem chega depois vê como ficou.
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), com o nome pela posição no móvel ("a gaveta de cima", "a porta da esquerda")
    /// e, na lista do E, as outras partes do mesmo móvel na ordem de leitura (de cima para baixo, da esquerda para a direita):
    /// a escolha começa na da mira, e a roda desce para a próxima gaveta. Embaixo de cada parte aberta, o saque que ainda está
    /// nela (<see cref="SaqueNaMira"/>).
    /// </summary>
    public class ParteDoMovel : Interagivel
    {
        /// <summary>A chave dela na rede (<see cref="MobiliaNova.ChaveDaParte"/>).</summary>
        public ulong chave;
        public ParteQueAbre parte;

        // o móvel (a raiz das partes), as partes dele na ordem de leitura e o nome desta (feitos uma vez, na primeira mira)
        Transform _raiz;
        ParteDoMovel[] _irmas;
        string _nome, _abrir, _fechar;

        /// <summary>O nome dela pela posição no móvel ("a gaveta do meio").</summary>
        public string NomeCerto
        {
            get
            {
                Arrumar();
                return _nome;
            }
        }

        public override string Dica(ArmaJogador quem)
        {
            if (parte == null) return null;
            Arrumar();
            return parte.Aberta ? "[E] " + _fechar : "[E] " + _abrir;
        }

        public override void Usar(ArmaJogador quem) => MobiliaNovaDoMundo.Alternar(this);

        /// <summary>
        /// Todas as partes do móvel, na ordem de leitura; cada uma abre ou fecha a si mesma. Logo depois de uma parte aberta, os
        /// itens do saque que ainda estão nela ("Pegar a lata de comida": cada item é o dono da sua linha e pega pelo
        /// <see cref="SaqueNaMira.UsarOpcao"/>).
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista) => OpcoesDoMovel(quem, lista, null);

        /// <summary>
        /// As linhas do móvel: as partes e, depois de cada aberta, os itens dela, menos os de 'semOSaqueDe' (com a mira num item
        /// dessa parte, o <see cref="SaqueNaMira.Opcoes"/> já pôs os dela em cima). Os itens entram pelas linhas deles
        /// (<see cref="SaqueNaMira.LinhasDaParte"/>), sem voltar ao Opcoes de ninguém.
        /// </summary>
        internal void OpcoesDoMovel(ArmaJogador quem, List<OpcaoDoE> lista, ParteQueAbre semOSaqueDe)
        {
            if (parte == null) return;
            Arrumar();
            foreach (var p in _irmas)
            {
                if (p == null || p.parte == null || !p.isActiveAndEnabled) continue;
                p.Arrumar();
                bool aberta = p.parte.Aberta;
                lista.Add(new OpcaoDoE { texto = aberta ? p._fechar : p._abrir, dono = p, id = 0 });
                // (04/12/2026, a etapa 2 do Docs/28) o saque da parte aberta, logo embaixo dela
                if (aberta && p.parte != semOSaqueDe) SaqueNaMira.LinhasDaParte(p.parte, quem, lista, null);
            }
        }

        // numa cozinha, vale só o que está na mira (a proximidade pegaria a gaveta errada)
        public override bool PorPerto => false;

        /// <summary>
        /// A bolinha da gaveta vai na frente dela, e não no meio da caixa (que fica lá dentro do móvel: no fogão, o meio da
        /// gaveta caía atrás da porta do forno e a bolinha aparecia em cima do forno; rodada 5 do teste). As portas e tampas
        /// são finas: o meio serve.
        /// </summary>
        public override Vector3 Ancora
        {
            get
            {
                var filtro = parte != null && parte.tipo == ParteQueAbre.Tipo.Gaveta ? parte.GetComponent<MeshFilter>() : null;
                if (filtro == null || filtro.sharedMesh == null) return base.Ancora;
                var t = filtro.transform;
                var b = filtro.sharedMesh.bounds;
                Vector3 frente = t.parent != null ? t.parent.forward : t.forward;
                Vector3 a = t.TransformPoint(b.center + new Vector3(0f, 0f, b.extents.z));
                Vector3 c = t.TransformPoint(b.center - new Vector3(0f, 0f, b.extents.z));
                return Vector3.Dot(a - c, frente) >= 0f ? a : c;
            }
        }

        public override Object Grupo
        {
            get
            {
                Arrumar();
                return _raiz;
            }
        }

        // cada gaveta ou porta é um compartimento: a mira em outra gaveta do mesmo móvel vale mais que a escolha da roda
        public override Object CompartimentoDoE => parte != null ? parte : this;

        void Arrumar()
        {
            if (_irmas != null) return;
            var raiz = transform.parent;
            while (raiz != null && raiz.GetComponent<ParteQueAbre>() != null) raiz = raiz.parent;
            if (raiz == null) raiz = transform;
            NomesPelaPosicao(raiz, raiz.GetComponentsInChildren<ParteDoMovel>(true));
            if (_irmas == null) NomesPelaPosicao(transform, new[] { this });
        }

        // a ordem de leitura e os nomes de todas as partes do móvel. A frente dele é o +Z: quem olha de frente tem a esquerda
        // no +X dele
        static void NomesPelaPosicao(Transform raiz, ParteDoMovel[] todas)
        {
            int n = todas.Length;
            var meios = new Vector3[n];
            for (int i = 0; i < n; i++)
                meios[i] = todas[i].parte != null ? todas[i].parte.MeioFechado(raiz) : raiz.InverseTransformPoint(todas[i].transform.position);
            // a ordem de leitura: as fileiras de cima para baixo, e em cada uma da esquerda para a direita
            var fileira = Faixas(meios, null, true);
            var ordem = new List<int>(n);
            for (int i = 0; i < n; i++) ordem.Add(i);
            ordem.Sort((a, b) => fileira[a] != fileira[b] ? fileira[a].CompareTo(fileira[b]) : meios[b].x.CompareTo(meios[a].x));
            var irmas = new ParteDoMovel[n];
            for (int i = 0; i < n; i++) irmas[i] = todas[ordem[i]];
            // os nomes, entre as do mesmo tipo ("a porta", "a gaveta", "o forno")
            var tipos = new Dictionary<string, List<int>>();
            for (int i = 0; i < n; i++)
            {
                string nome = todas[i].parte != null ? todas[i].parte.Nome : "a porta";
                if (!tipos.TryGetValue(nome, out var lista)) tipos[nome] = lista = new List<int>();
                lista.Add(i);
            }
            var nomes = new string[n];
            foreach (var par in tipos)
            {
                var idx = par.Value;
                if (idx.Count == 1)
                {
                    nomes[idx[0]] = par.Key;
                    continue;
                }
                int espaco = par.Key.IndexOf(' ');
                string artigo = espaco > 0 ? par.Key.Substring(0, espaco) : "a";
                string coisa = espaco > 0 ? par.Key.Substring(espaco + 1) : par.Key;
                string ordinal = artigo == "o" ? "º" : "ª";
                var linhas = Faixas(meios, idx, true);
                var colunas = Faixas(meios, idx, false);
                int nl = 0, nc = 0;
                foreach (int i in idx)
                {
                    nl = Mathf.Max(nl, linhas[i] + 1);
                    nc = Mathf.Max(nc, colunas[i] + 1);
                }
                var usados = new HashSet<string>();
                bool repetiu = false;
                foreach (int i in idx)
                {
                    string l = Lugar(linhas[i], nl, true), c = Lugar(colunas[i], nc, false);
                    string s;
                    // mais de 3 colunas (o guarda-roupa de 4 portas): todas pelo número, da esquerda para a direita ("a 1ª
                    // porta", "a 3ª porta de baixo"), e não "da esquerda" numa e "da 2ª coluna" na outra (rodada 5 do teste)
                    if (nc > 3)
                        s = $"{artigo} {colunas[i] + 1}{ordinal} {coisa}"
                            + (l != null ? " " + l : nl > 3 ? $" da {linhas[i] + 1}ª fileira" : "");
                    else if (l == "do meio" && c == "do meio") s = $"{artigo} {coisa} do centro";
                    else if (l == null && nl > 3) s = $"{artigo} {linhas[i] + 1}{ordinal} {coisa}" + (c != null ? " " + c : "");
                    else s = $"{artigo} {coisa}" + (l != null ? " " + l : "") + (c != null ? " " + c : "");
                    nomes[i] = s;
                    if (!usados.Add(s)) repetiu = true;
                }
                // duas com o mesmo nome (o móvel fora da grade): pela ordem de leitura, "a 1ª porta", "a 2ª porta"
                if (repetiu)
                {
                    int k = 0;
                    foreach (int i in ordem)
                        if (idx.Contains(i)) nomes[i] = $"{artigo} {++k}{ordinal} {coisa}";
                }
            }
            for (int i = 0; i < n; i++)
            {
                var p = todas[i];
                p._raiz = raiz;
                p._irmas = irmas;
                p._nome = nomes[i];
                p._abrir = "Abrir " + nomes[i];
                p._fechar = "Fechar " + nomes[i];
            }
        }

        // o rótulo da fileira (de cima, do meio, de baixo) ou da coluna (da esquerda, do meio, da direita); null: uma só, ou
        // uma do meio com mais de 3 (vai pelo número)
        static string Lugar(int i, int total, bool fileira)
        {
            if (total <= 1) return null;
            if (i == 0) return fileira ? "de cima" : "da esquerda";
            if (i == total - 1) return fileira ? "de baixo" : "da direita";
            return total == 3 ? "do meio" : null;
        }

        // as faixas (as fileiras pelo y, de cima para baixo; as colunas pelo x, da esquerda de quem olha para a direita): duas
        // partes a menos de 12 cm uma da outra ficam na mesma. 'idx' null: todas
        static int[] Faixas(Vector3[] meios, List<int> idx, bool fileira)
        {
            var faixa = new int[meios.Length];
            var lista = idx != null ? new List<int>(idx) : new List<int>();
            if (idx == null)
                for (int i = 0; i < meios.Length; i++) lista.Add(i);
            // do maior para o menor (o alto primeiro; o +X, a esquerda de quem olha, primeiro)
            lista.Sort((a, b) => fileira ? meios[b].y.CompareTo(meios[a].y) : meios[b].x.CompareTo(meios[a].x));
            int atual = 0;
            for (int k = 0; k < lista.Count; k++)
            {
                if (k > 0)
                {
                    float antes = fileira ? meios[lista[k - 1]].y : meios[lista[k - 1]].x;
                    float agora = fileira ? meios[lista[k]].y : meios[lista[k]].x;
                    if (antes - agora > 0.12f) atual++;
                }
                faixa[lista[k]] = atual;
            }
            return faixa;
        }
    }
}
