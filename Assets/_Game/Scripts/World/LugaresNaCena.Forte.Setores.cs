using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.UI;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.4) As peças dos 5 setores do Fort Crowley (os lugares "Fort Crowley
    /// 1" … "5", Numero 1 a 5), pelo arranjo do <see cref="ArranjoDoForte"/>, no quadro do setor (o giro 0, o pé no chão do
    /// centro), todas com a Parte C ligada (o Vale) e só depois:
    ///  - "Casco": os prédios e os destroços grandes, com os abrigos (cada um com a <see cref="AreaInterna"/>: os zumbis de dia
    ///    nascem embaixo deles, a 130 m, e o teto tem de existir antes); no S5, a porta da sala trancada
    ///    (<see cref="PortaTrancadaNaMira"/>); no S3, a troca da silhueta de longe; 450/520 m;
    ///  - "Miúdo": o interior, os destroços pequenos, a placa e as caixas (os <see cref="PontoDeCaixa"/>: 20 nos 5 setores); no S5,
    ///    o rádio (<see cref="RadioDoForte"/>); 110/140 m;
    ///  - "CLEAR": o "CLEAR" por cima da placa, só com o setor Vazio; 110/140 m.
    /// A legenda "Setor limpo." (o <see cref="VigiaDoSetor"/>, no casco): cada máquina olha o estado do setor a cada 0,5 s; quando
    /// passa de Hostil a Vazio com o jogador local a ≤ 200 m, mostra. Sem RPC. Os pontos das vagas do F10b
    /// (<see cref="PontosDoSetor"/>, <see cref="PontosDeTrabalho"/>) são puros e não dependem das peças na cena.
    /// A conferência (no Depois de cada peça): nenhuma caixa de colisão a menos de 4 m do asfalto da Crowley Road nem dentro da
    /// base provisória + 6 m; o que falhar vai para o log como ERRO.
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>Os nomes das peças do setor.</summary>
        public const string PecaDoCasco = "Casco", PecaDoMiudo = "Miúdo", PecaDoClear = "CLEAR";
        /// <summary>A folga das peças: da beira do asfalto da Crowley Road e da cerca da provisória (m, o projeto 7.4).</summary>
        public const float LongeDaEstrada = 4f, LongeDaCercaDaProvisoria = 6f;

        /// <summary>
        /// Os pontos das vagas do setor n (1 a 5), de noite (o pátio, a grade de 12 m) ou de dia (os abrigos, a grade de 2,5 m), no
        /// quadro do par do setor (o mapa menos o centro do setor; o setor tem o giro 0). O contrato do F10b (o projeto 8.1).
        /// Puro, guardado, qualquer thread; a lista é a mesma a cada chamada (só ler). No S5, o F10b tira os perto da provisória.
        /// </summary>
        public static IReadOnlyList<Vector2> PontosDoSetor(int n, bool noite) => ArranjoDoForte.PontosDoSetor(n, noite);

        /// <summary>Os pontos do "Trabalho" de noite (as macas do S1, os beliches do S2), no mesmo quadro, com o giro de quem está ali.</summary>
        public static IReadOnlyList<(Vector2 noPar, float giroNoPar)> PontosDeTrabalho(int n) => ArranjoDoForte.PontosDeTrabalho(n);

        partial void PecasDoSetor(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.FortCrowley || l.Numero < 1 || l.Numero > DesenhoDoLote3.QuantosSetores) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            int n = l.Numero, antes = m.Pecas.Count;
            var s = DesenhoDoLote3.Setor(n);
            var centro = s.Centro;
            if (Vector2.Distance(centro, l.Centro) > 0.5f)
                Debug.LogWarning($"[Setor] {l.Nome}: o centro do registro ({l.Centro.x:0}; {l.Centro.y:0}) não bate com o do desenho ({centro.x:0}; {centro.y:0}); as peças vão pelo desenho.");
            float baseY = chao.Altura(centro.x, centro.y);
            Func<Vector2, float> altura = uv => chao.Altura(centro.x + uv.x, centro.y + uv.y) - baseY;
            var quadros = ArranjoDoForte.Quadros(n, altura);
            var pe = OrigemDeLakewood.NoMundo(new Vector3(centro.x, baseY, centro.y));
            int indice = l.Indice;
            string nome = l.Nome;

            // o casco
            var saidas = new ArranjoDoForte.Saidas();
            var casco = NovaPecaDoSetor(l, PecaDoCasco, pe, RegrasDoLote3.MontarCasco, RegrasDoLote3.SairCasco, 0, ValeDoForte);
            casco.TrocaASilhueta = n == SilhuetaDoForte.SetorDaSilhueta;
            casco.Fazer = (vis, col, sem) => ArranjoDoForte.Fazer(n, ParteDoSetor.Casco, vis, col, quadros, altura, saidas, new System.Random(sem));
            casco.Depois = go =>
            {
                int areas = 0;
                foreach (var a in saidas.Abrigos)
                {
                    var ai = new GameObject("Área interna");
                    ai.transform.SetParent(go.transform, false);
                    ai.transform.SetLocalPositionAndRotation(a.Meio + new Vector3(0f, a.Altura * 0.5f, 0f), Quaternion.Euler(0f, a.Giro, 0f));
                    ai.AddComponent<AreaInterna>().tamanho = new Vector3(2f * a.Meia.x, a.Altura, 2f * a.Meia.y);
                    areas++;
                }
                if (saidas.TemPorta) PortaTrancadaNaMira.Por(go.transform, saidas.PortaLugar, saidas.PortaGiro, saidas.PortaTamanho, ArranjoDoForte.DicaDaSala);
                var vigia = go.AddComponent<VigiaDoSetor>();
                vigia.lugar = indice;
                vigia.nome = nome;
                vigia.centro = pe;
                int caixas = ConferirAsCaixas(go, chao, out string problemas);
                Debug.Log($"[Setor] {nome}: casco montado ({casco.Triangulos} tri, {caixas} caixas, {areas} abrigos{(saidas.TemPorta ? ", a sala trancada" : "")}){problemas}.");
            };
            m.Por(casco);

            // o miúdo (as caixas; no S5, o rádio)
            var miudo = NovaPecaDoSetor(l, PecaDoMiudo, pe, RegrasDoLote3.MontarMiudo, RegrasDoLote3.SairMiudo, 1, ValeDoForte);
            miudo.Caixas.AddRange(ArranjoDoForte.Caixas(n, quadros));
            miudo.Fazer = (vis, col, sem) => ArranjoDoForte.Fazer(n, ParteDoSetor.Miudo, vis, col, quadros, altura, null, new System.Random(sem));
            int comando = ArranjoDoForte.IndiceDe(n, ArranjoDoForte.Coisa.Comando);
            Matrix4x4 C = comando >= 0 ? quadros[comando] : Matrix4x4.identity;
            miudo.Depois = go =>
            {
                if (comando >= 0)
                {
                    var radio = new GameObject("Rádio do forte");
                    radio.transform.SetParent(go.transform, false);
                    radio.transform.localPosition = C.MultiplyPoint3x4(ArranjoDoForte.RadioNoComando);
                    var r = radio.AddComponent<RadioDoForte>();
                    r.predio = go.transform.localToWorldMatrix * C;
                    r.meiaDoPredio = ArranjoDoForte.MeiaDoComando;
                }
                int caixas = ConferirAsCaixas(go, chao, out string problemas);
                Debug.Log($"[Setor] {nome}: miúdo montado ({miudo.Triangulos} tri, {caixas} caixas de colisão, {miudo.Caixas.Count} caixas que abrem){problemas}.");
            };
            m.Por(miudo);

            // o "CLEAR": só com o setor Vazio
            var clear = NovaPecaDoSetor(l, PecaDoClear, pe, RegrasDoLote3.MontarMiudo, RegrasDoLote3.SairMiudo, 2,
                                        () => RegrasDaParteC.Ligada && SobreviventesDoMundo.EstadoDe(indice) == EstadoDoLugar.Vazio);
            clear.Fazer = (vis, col, sem) => ArranjoDoForte.Fazer(n, ParteDoSetor.Clear, vis, col, quadros, altura, null, new System.Random(sem));
            clear.Depois = go => Debug.Log($"[Setor] {nome}: o \"CLEAR\" na placa.");
            m.Por(clear);

            Debug.Log($"[Setor] {nome} ({s.Apelido}): {m.Pecas.Count - antes} peças na lista, {miudo.Caixas.Count} caixas (unidade {s.Unidade}); "
                      + "os pontos das vagas são feitos fora do quadro.");
            // (a revisão da onda 1) os pontos das vagas desenham o kit inteiro do setor (uns 10 ms cada, mais de 0,5 s no primeiro):
            // feitos numa thread (o PontosDoSetor é guardado e com trava), e não no quadro da primeira conferência dos lugares nem
            // no primeiro povoamento do setor
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    int pn = PontosDoSetor(n, true).Count, pd = PontosDoSetor(n, false).Count;
                    Debug.Log($"[Setor] {nome}: {pn} pontos de noite e {pd} de dia para as vagas.");
                }
                catch (Exception e) { Debug.LogWarning($"[Setor] {nome}: os pontos das vagas deram erro ({e.Message})."); }
            });
        }

        static PecaDoLugar NovaPecaDoSetor(LugarDaParteC l, string nome, Vector3 pe, float montar, float sair, int k, Func<bool> vale) => new PecaDoLugar
        {
            Nome = nome, Centro = pe, Giro = 0f, RaioDeMontar = montar, RaioDeSair = sair, SoDepois = true, SoAntes = false,
            Semente = unchecked(l.Semente * 31 + k * 7919 + 13), Vale = vale,
        };

        /// <summary>
        /// Confere as caixas de colisão da peça na cena: nenhuma a menos de <see cref="LongeDaEstrada"/> do asfalto da Crowley Road
        /// nem dentro da base provisória + <see cref="LongeDaCercaDaProvisoria"/>. Devolve quantas caixas; 'problemas': vazio ou
        /// "; ERRO: …" para o log.
        /// </summary>
        public static int ConferirAsCaixas(GameObject go, ChaoDeLakewood chao, out string problemas)
        {
            problemas = "";
            var linha = LinhaDaCrowleyRoad(chao);
            float meia = MeiaDaCrowleyRoad(chao);
            PlantaDaBase planta = null;
            var bases = BasesMilitaresDoMundo.Instancia;
            if (bases != null)
            {
                int b = bases.MaisPerto(go.transform.position, out float dist);
                if (b >= 0 && dist < 400f) planta = bases.Planta(b);
            }
            int caixas = 0, naEstrada = 0, naBase = 0;
            float pior = float.MaxValue;
            foreach (var bc in go.GetComponentsInChildren<BoxCollider>())
            {
                if (bc.isTrigger) continue;
                caixas++;
                var t = bc.transform;
                var h = bc.size * 0.5f;
                bool estrada = false, provisoria = false;
                foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f), (0f, 0f) })
                {
                    var w = t.TransformPoint(bc.center + new Vector3(sx * h.x, 0f, sz * h.z));
                    if (linha != null)
                    {
                        float d = DistanciaALinha(OrigemDeLakewood.NoMapa(new Vector2(w.x, w.z)), linha) - meia;
                        pior = Mathf.Min(pior, d);
                        if (d < LongeDaEstrada) estrada = true;
                    }
                    if (planta != null && planta.Dentro(w, LongeDaCercaDaProvisoria)) provisoria = true;
                }
                if (estrada) naEstrada++;
                if (provisoria) naBase++;
            }
            if (naEstrada > 0) problemas += $"; ERRO: {naEstrada} caixas a menos de {LongeDaEstrada:0} m da Crowley Road (a pior a {pior:0.0} m do asfalto)";
            if (naBase > 0) problemas += $"; ERRO: {naBase} caixas dentro da base provisória + {LongeDaCercaDaProvisoria:0} m";
            return caixas;
        }

        /// <summary>A distância (m) do ponto à linha (o meio da estrada).</summary>
        public static float DistanciaALinha(Vector2 p, IList<Vector2> linha)
        {
            float melhor = float.MaxValue;
            for (int i = 1; i < linha.Count; i++) melhor = Mathf.Min(melhor, DistanciaAoSegmento(p, linha[i - 1], linha[i]));
            return melhor;
        }
    }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.4) A legenda "Setor limpo.": no casco de cada setor, nesta máquina,
    /// olha o estado do setor a cada 0,5 s; quando passa de Hostil a Vazio com o jogador local a ≤ 200 m, mostra a legenda e loga.
    /// Sem rede (o estado já vem pela rede do SobreviventesDoMundo).
    /// </summary>
    public sealed class VigiaDoSetor : MonoBehaviour
    {
        public int lugar = -1;
        public string nome;
        public Vector3 centro;
        EstadoDoLugar _antes;
        float _proxima;
        bool _comecou;

        void Update()
        {
            if (Time.time < _proxima) return;
            _proxima = Time.time + 0.5f;
            var agora = SobreviventesDoMundo.EstadoDe(lugar);
            if (!_comecou)
            {
                _comecou = true;
                _antes = agora;
                return;
            }
            if (agora == _antes) return;
            var era = _antes;
            _antes = agora;
            if (era != EstadoDoLugar.Hostil || agora != EstadoDoLugar.Vazio) return;
            var eu = JogadorRede.Local;
            float d = eu != null ? Vector3.Distance(eu.transform.position, centro) : float.MaxValue;
            // (12/12/2026, o juntar da onda 1: o "[Setor] … LIMPO" é o log do F10b, no anfitrião, pelo AoMudarOEstado; aqui só a legenda
            // desta máquina, para não sair a linha do LIMPO duas vezes no anfitrião)
            bool perto = d <= RegrasDoLote3.LegendaDoSetorAte;
            Debug.Log($"[Setor] {nome}: a legenda \"Setor limpo.\" {(perto ? "na tela" : "não (longe)")} (o jogador local a {(d < float.MaxValue ? $"{d:0} m" : "?")}).");
            if (perto) LegendasNaTela.Mostrar("", "Setor limpo.", 4f);
        }
    }
}
