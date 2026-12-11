using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O machado nos pinheiros do Lakewood (12/11/2026, o Plano_Lakewood, "O jogo do mundo sorteado no Lakewood", a parte 3):
    /// o mesmo do mundo sorteado (<see cref="MundoDaPartida"/>.Arvores.cs): os 4 lados do tronco, cada um fundo em 2 a 4
    /// golpes; com dois lados opostos fundos ela cai para o lado do primeiro, e ficam as toras no pé dela (de 2 a 5), o XP e
    /// o barulho. A lista das cortadas vai pela rede (e no save do Lakewood); o castor também derruba. Quem desenha o toco, a
    /// queda e os entalhes é o <see cref="LakewoodNaCena"/> (LakewoodNaCena.Arvores.cs).
    /// </summary>
    public partial class MundoDeLakewood
    {
        NetworkList<long> _arvoresCortadas;
        // (05/12/2026, Docs/30-O-Machado-na-Madeira.md) a altura do toco de cada árvore cortada: a árvore se parte no corte
        NetworkList<TocoDaArvore> _tocos;
        // os entalhes das árvores sendo cortadas, no anfitrião (05/12/2026: até 4 por árvore, cada um no ângulo e na altura
        // onde o fio entrou, no lugar dos 4 lados fixos)
        readonly Dictionary<long, CorteNaArvore> _cortesNasArvores = new Dictionary<long, CorteNaArvore>();

        class EntalheNaArvore
        {
            public float angulo, altura;   // onde o fio entrou (o ângulo, do último golpe que aprofundou; a altura, do primeiro): o desenho, o toco e a queda
            // (06/12/2026, a rodada 2 das árvores do teste) de onde o jogador bateu (o ângulo dele em volta do pé): a conta do
            // mesmo entalhe, do lado oposto e do mais raso. O ponto do fio na casca pula até ~30° por golpe com o ajuste do
            // Lateral e a distância (de frente, longe; uns 80° de lado, na distância do clipe); o lado do jogador anda pouco
            public float lado;
            public byte golpes;
        }

        class CorteNaArvore
        {
            public readonly List<EntalheNaArvore> entalhes = new List<EntalheNaArvore>(4);
            // o primeiro entalhe que ficou fundo (o de abate): ela cai para o lado dele
            public int deAbate = -1;
        }

        /// <summary>Até quantos graus de um entalhe o golpe aprofunda esse entalhe; mais longe, abre outro.</summary>
        const float MesmoEntalhe = 30f;
        /// <summary>O outro entalhe fundo precisa ficar a pelo menos isto do de abate para a árvore cair (graus).</summary>
        const float LadoOposto = 120f;
        const int EntalhesPorArvore = 4;

        // os avisos do golpe na árvore (para quem bateu)
        const byte Cortando = 0, Abate = 1, JaFundo = 2, NaoOposto = 3, Caiu = 4;
        // (a revisão) o golpe que não abriu entalhe (os 4 abertos servem para derrubar e o novo não serviria): nada a marcar
        const byte SemEntalhe = 255;

        partial void IniciarAsListas()
        {
            _arvoresCortadas = new NetworkList<long>();
            _arvoresCortadas.OnListChanged += _ => FlorestaDoMundo.DefinirCortadas(Copia(_arvoresCortadas));
            _tocos = new NetworkList<TocoDaArvore>();
            _tocos.OnListChanged += _ => FlorestaDoMundo.DefinirTocos(CopiaDosTocos());
            IniciarOsTroncos();   // as árvores caídas (18/11/2026, MundoDeLakewood.Troncos.cs)
            IniciarOsMachados();   // os machados cravados na madeira (05/12/2026, MundoDeLakewood.Machados.cs)
            IniciarAsOutrasListas();
        }

        List<TocoDaArvore> CopiaDosTocos()
        {
            var c = new List<TocoDaArvore>(_tocos != null ? _tocos.Count : 0);
            if (_tocos != null) foreach (var t in _tocos) c.Add(t);
            return c;
        }

        // no anfitrião: a altura do toco (antes da árvore entrar nas cortadas, para o toco já nascer com ela)
        void PorOToco(long chave, float altura)
        {
            if (_tocos == null) return;
            for (int i = _tocos.Count - 1; i >= 0; i--) if (_tocos[i].chave == chave) _tocos.RemoveAt(i);
            _tocos.Add(new TocoDaArvore { chave = chave, altura = altura });
        }

        /// <summary>As alturas dos tocos (o save).</summary>
        public List<TocoDaArvore> TocosDasArvores() => CopiaDosTocos();

        /// <summary>No anfitrião: as alturas dos tocos de um save (antes das cortadas).</summary>
        public void RestaurarTocos(IEnumerable<TocoDaArvore> tocos)
        {
            if (!IsServer || _tocos == null) return;
            _tocos.Clear();
            if (tocos != null) foreach (var t in tocos) _tocos.Add(t);
        }

        // as listas das partes depois do corte (os painéis, as marcas)
        partial void IniciarAsOutrasListas();

        static List<long> Copia(NetworkList<long> l)
        {
            var c = new List<long>(l.Count);
            foreach (var k in l) c.Add(k);
            return c;
        }

        // (no spawn: quem entra recebe as cortadas; ao sair, a lista estática do jogo fica vazia)
        void AoNascerAsArvores()
        {
            FlorestaDoMundo.DefinirTocos(CopiaDosTocos());
            FlorestaDoMundo.DefinirCortadas(Copia(_arvoresCortadas));
            LakewoodNaCena.DasArvores?.LimparEntalhes();   // (a verificação: os entalhes desenhados da partida de antes)
            AoNascerOsTroncos();
            AoNascerOsMachados();
        }

        void AoSumirAsArvores()
        {
            // (a revisão de 05/12/2026: as cortadas primeiro, e o AcertarTocos esquece os tocos das árvores que não estão mais
            // cortadas; antes, todos os tocos se refaziam com a altura padrão só para sumir no fim do quadro)
            FlorestaDoMundo.DefinirCortadas(new List<long>());
            FlorestaDoMundo.DefinirTocos(new List<TocoDaArvore>());
            _cortesNasArvores.Clear();
            // (a verificação: a cena não recarrega; as cunhas dos entalhes ficavam nas árvores em pé na partida seguinte)
            LakewoodNaCena.DasArvores?.LimparEntalhes();
            AoSumirOsTroncos();
            AoSumirOsMachados();
        }

        // (a revisão de 05/12/2026) no anfitrião, ao abrir a partida (o ZerarAPartidaDeAntes, antes do save): o mundo é um
        // objeto da cena, e o Netcode não zera as listas dele entre uma partida e outra. Sem isto, um jogo novo aberto sem fechar
        // o jogo (ou um save sem elas) começava com as árvores cortadas, os tocos, os troncos caídos, os machados cravados, os
        // painéis desmontados e as marcas do mapa da partida de antes
        void ZerarAMadeira()
        {
            if (!IsServer) return;
            _cortesNasArvores.Clear();
            _quedas.Clear();
            _machados?.Clear();
            _proximoMachado = 1;
            _troncos?.Clear();
            _tocos?.Clear();
            _arvoresCortadas?.Clear();
            _paineisDesmontados?.Clear();
            _marcas?.Clear();
        }

        /// <summary>As árvores cortadas (o save).</summary>
        public List<long> ArvoresCortadas() => _arvoresCortadas != null ? Copia(_arvoresCortadas) : new List<long>();

        /// <summary>No anfitrião: as cortadas de um save.</summary>
        public void RestaurarArvores(IEnumerable<long> chaves)
        {
            if (!IsServer || _arvoresCortadas == null) return;
            _cortesNasArvores.Clear();
            _arvoresCortadas.Clear();
            if (chaves != null) foreach (var k in chaves) _arvoresCortadas.Add(k);
        }

        /// <summary>
        /// No dono: um golpe do machado na árvore, onde o fio entrou (05/12/2026, Player/FioDoMachado.cs): o lado do tronco em
        /// graus (como o atan2(x, z), a partir do norte) e a altura, do pé (m).
        /// </summary>
        public void PedirGolpeNaArvore(long chave, float angulo, float altura)
        {
            if (IsSpawned) GolpeNaArvoreRpc(chave, angulo, altura);
        }

        // (05/12/2026, a pedido: "a árvore vai se quebrar onde batemos realmente") cada golpe aprofunda o entalhe de onde o fio
        // entrou (até 30° dele) ou abre um novo (até 4); o primeiro que fica fundo é o de abate (ela range), e um outro fundo a
        // 120° ou mais dele a derruba, para o lado do de abate. Ela se parte na altura do de abate (o toco).
        [Rpc(SendTo.Server)]
        void GolpeNaArvoreRpc(long chave, float angulo, float altura, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            if (!ArvoreDoGolpe(chave, quem, out var j, out var planta)) return;
            if (float.IsNaN(angulo) || float.IsNaN(altura) || float.IsInfinity(angulo) || float.IsInfinity(altura)) return;
            angulo = Mathf.Repeat(angulo, 360f);
            altura = Mathf.Clamp(altura, 0.35f, 2f);   // (08/12/2026: o Lateral da v2 corta a 1,12 m; sobra para o morro)
            float lado = Player.FioDoMachado.Angulo(planta.Posicao, j.transform.position);
            if (!_cortesNasArvores.TryGetValue(chave, out var corte))
            {
                if (_cortesNasArvores.Count > 128) _cortesNasArvores.Clear();
                corte = new CorteNaArvore();
                _cortesNasArvores[chave] = corte;
            }
            // (18/11/2026) pela altura do pinheiro: a pequena cai com um golpe de cada lado, a grande com três
            float alturaDaArvore = LakewoodNaCena.DasArvores != null ? LakewoodNaCena.DasArvores.AlturaDoPinheiro(planta) : 12f;
            int precisa = alturaDaArvore < 8f ? 1 : alturaDaArvore < 14f ? 2 : 3;
            // o entalhe do golpe: o mais perto, se for a até 30°; senão, um novo
            int qual = -1;
            float melhor = float.MaxValue;
            for (int i = 0; i < corte.entalhes.Count; i++)
            {
                float d = Player.FioDoMachado.Entre(corte.entalhes[i].lado, lado);
                if (d < melhor)
                {
                    melhor = d;
                    qual = i;
                }
            }
            if (qual < 0 || melhor > MesmoEntalhe)
            {
                var novo = new EntalheNaArvore { angulo = angulo, altura = altura, lado = lado };
                if (corte.entalhes.Count < EntalhesPorArvore)
                {
                    corte.entalhes.Add(novo);
                    qual = corte.entalhes.Count - 1;
                }
                else
                {
                    // (a revisão) os 4 abertos e nenhum perto: o novo fica no lugar do que menos serve, para a árvore nunca ficar
                    // sem poder cair (os 4 do mesmo lado). Com o de abate: um que não derruba (a menos de 120° dele), o mais raso;
                    // se todos derrubam, o novo só entra se também derrubar (no lugar do mais raso), e o golpe que não serviria
                    // não abre nada nem conta (antes, ele apagava um entalhe bom). Sem o de abate: o mais raso
                    bool novoServe = corte.deAbate < 0 || Player.FioDoMachado.Entre(corte.entalhes[corte.deAbate].lado, lado) >= LadoOposto;
                    int troca = MaisRaso(corte, true);
                    if (troca < 0 && novoServe) troca = MaisRaso(corte, false);
                    if (troca < 0)
                    {
                        EntalheRpc(chave, SemEntalhe, angulo, altura, 0, (byte)precisa, quem, NaoOposto, (byte)corte.entalhes.Count);
                        return;
                    }
                    corte.entalhes[troca] = novo;
                    qual = troca;
                }
            }
            var e = corte.entalhes[qual];
            bool derruba = false;
            byte aviso;
            if (e.golpes >= precisa) aviso = JaFundo;
            else
            {
                e.golpes++;
                // (a revisão de 06/12/2026) o lado junta os golpes, mas a cunha vai onde a lâmina entrou agora: o fio muda de ângulo
                // na casca com a distância e o giro do jogador (de frente, longe; uns 80° de lado, na distância do clipe)
                e.angulo = angulo;
                if (e.golpes < precisa) aviso = Cortando;
                else if (corte.deAbate < 0)
                {
                    corte.deAbate = qual;
                    aviso = Abate;
                    RangidoRpc(chave);   // o primeiro entalhe fundo: ela range
                }
                else if (Player.FioDoMachado.Entre(corte.entalhes[corte.deAbate].lado, e.lado) >= LadoOposto)
                {
                    derruba = true;
                    aviso = Caiu;
                }
                else aviso = NaoOposto;
            }
            EntalheRpc(chave, (byte)qual, e.angulo, e.altura, e.golpes, (byte)precisa, quem, aviso, (byte)corte.entalhes.Count);
            if (!derruba) return;
            var abate = corte.entalhes[corte.deAbate];
            _cortesNasArvores.Remove(chave);
            // (a revisão e a verificação de 05/12/2026) ela cai longe de quem derrubou, puxada para o lado do de abate até 60°.
            // O fio pega a casca de lado de onde o jogador está (uns 80° na distância do clipe; colado no tronco, até 175°):
            // caindo reto para o de abate, ou para o lado oposto ao corte que derrubou, ela podia cair em cima de quem cortava.
            // Assim quem derrubou fica sempre a 120° ou mais da linha da queda
            float longe = Player.FioDoMachado.Angulo(planta.Posicao, j.transform.position) + 180f;
            float queda = Mathf.Repeat(longe + Mathf.Clamp(Mathf.DeltaAngle(longe, abate.angulo), -60f, 60f), 360f);
            Derrubar(chave, planta, j, queda, abate.altura);
        }

        // o entalhe mais raso (sem o de abate) para dar lugar a um novo; 'soOsQueNaoServem': só os que não derrubam (a menos de
        // 120° do de abate; sem o de abate, todos). -1: nenhum
        static int MaisRaso(CorteNaArvore corte, bool soOsQueNaoServem)
        {
            int troca = -1;
            int menos = int.MaxValue;
            for (int i = 0; i < corte.entalhes.Count; i++)
            {
                if (i == corte.deAbate) continue;
                if (soOsQueNaoServem && corte.deAbate >= 0
                    && Player.FioDoMachado.Entre(corte.entalhes[corte.deAbate].lado, corte.entalhes[i].lado) >= LadoOposto) continue;
                if (corte.entalhes[i].golpes < menos)
                {
                    menos = corte.entalhes[i].golpes;
                    troca = i;
                }
            }
            return troca;
        }

        // a árvore em pé desta chave (pela semente do chão) e quem bateu (perto dela)
        bool ArvoreDoGolpe(long chave, ulong quem, out JogadorRede j, out PlantaDaFloresta planta)
        {
            j = null;
            planta = default;
            if (_arvoresCortadas == null || _arvoresCortadas.Contains(chave)) return false;
            if (!NetworkManager.ConnectedClients.TryGetValue(quem, out var cliente) || cliente.PlayerObject == null) return false;
            j = cliente.PlayerObject.GetComponent<JogadorRede>();
            if (j == null || !ArvoresDoMundo.Planta(chave, out planta) || !ArvoresDoMundo.EmPe(planta)) return false;
            var pe = planta.Posicao;
            var de = j.transform.position;
            return new Vector2(de.x - pe.x, de.z - pe.z).magnitude <= 4.5f;
        }

        [Rpc(SendTo.Everyone)]
        void RangidoRpc(long chave)
        {
            if (ArvoresDoMundo.Planta(chave, out var pl)) Combat.Efeitos.Som(Combat.SomDaMadeira.Estalos, pl.Posicao + Vector3.up * 1f, 0.7f, true, 45f);
        }

        [Rpc(SendTo.Everyone)]
        void EntalheRpc(long chave, byte indice, float angulo, float altura, byte fundura, byte precisa, ulong quem, byte aviso, byte entalhes)
        {
            if (indice != SemEntalhe) LakewoodNaCena.DasArvores?.MarcarEntalhe(chave, indice, angulo, fundura / (float)Mathf.Max(1, (int)precisa), altura);
            LakewoodNaCena.DasArvores?.GolpeNoPinheiro(chave, angulo, altura);   // (18/11/2026)
            if (NetworkManager == null || quem != NetworkManager.LocalClientId) return;
            switch (aviso)
            {
                case JaFundo: InventarioJogador.AvisoLocal("Esse corte já está fundo: corte do lado oposto"); break;
                case Abate: InventarioJogador.AvisoLocal("Um lado cortado: agora corte o lado oposto (ela cai para o lado do primeiro corte)"); break;
                case NaoOposto: InventarioJogador.AvisoLocal("Esse corte não fica do lado oposto ao primeiro: dê a volta na árvore"); break;
                case Cortando:
                    InventarioJogador.AvisoLocal($"Cortando a árvore: {fundura} de {precisa}" + (entalhes <= 1 ? " (corte dois lados opostos para ela cair)" : ""));
                    break;
            }
        }

        // (18/11/2026) a árvore cai inteira e fica deitada (MundoDeLakewood.Troncos.cs): as toras saem dela depois, cortando o
        // tronco no chão; antes, as toras apareciam no pé na hora. (05/12/2026) Ela se parte no entalhe de abate: o toco fica
        // com a altura dele, e a parte de cima cai para 'anguloDaQueda' (longe de quem derrubou, puxada até 60° para o lado do
        // de abate), tombando na dobradiça (a beira do tronco daquele lado)
        void Derrubar(long chave, PlantaDaFloresta planta, JogadorRede j, float anguloDaQueda, float alturaDoCorte)
        {
            var pe = planta.Posicao;
            var cena = LakewoodNaCena.DasArvores;
            float altura = cena != null ? cena.AlturaDoPinheiro(planta) : 12f;
            float casca = cena != null ? cena.RaioDaCasca(planta, alturaDoCorte, anguloDaQueda * Mathf.Deg2Rad) : -1f;
            if (casca <= 0.01f || casca > ArvoresDoMundo.RaioDoTronco(planta) * 1.5f) casca = ArvoresDoMundo.RaioDoTronco(planta) * 0.8f;   // (10/12/2026: a trava)
            PorOToco(chave, alturaDoCorte);   // (antes das cortadas: o toco já nasce com a altura)
            _arvoresCortadas.Add(chave);
            SoltarMachados(chave, false);   // (os machados cravados nela caem no chão, 05/12/2026)
            var para = Player.FioDoMachado.Direcao(anguloDaQueda);
            Cair(chave, pe, para, altura, ArvoresDoMundo.RaioDoTronco(planta), j, alturaDoCorte, casca * 0.9f);
            j.Inventario?.GanharXp(Habilidades.XpDaArvore, "árvore");
            Zombies.ZombieManager.Barulho(pe + Vector3.up * 2f, j, 30f);
            TombouRpc(chave, pe - para * 3f, j.OwnerClientId);
        }

        /// <summary>Só no anfitrião: o castor roeu a árvore até cair (sem as toras e sem o aviso). Falso se ela já caiu.</summary>
        public bool DerrubarPeloCastor(long chave, Vector3 deOnde)
        {
            if (!IsServer || _arvoresCortadas == null || _arvoresCortadas.Contains(chave)) return false;
            PorOToco(chave, 0f);   // (05/12/2026: sem o toco do machado; o roído é o da toca, FaunaDoMundo.Castores.cs)
            _arvoresCortadas.Add(chave);
            SoltarMachados(chave, false);
            _cortesNasArvores.Remove(chave);
            // (18/11/2026) a roída também fica deitada, e dá para cortar em toras
            if (ArvoresDoMundo.Planta(chave, out var planta))
            {
                float altura = LakewoodNaCena.DasArvores != null ? LakewoodNaCena.DasArvores.AlturaDoPinheiro(planta) : 12f;
                Cair(chave, planta.Posicao, planta.Posicao - deOnde, altura, ArvoresDoMundo.RaioDoTronco(planta), null);
            }
            TombouRpc(chave, deOnde, ulong.MaxValue);
            return true;
        }

        [Rpc(SendTo.Everyone)]
        void TombouRpc(long chave, Vector3 deQuem, ulong quem)
        {
            var cortadas = Copia(_arvoresCortadas);
            if (!cortadas.Contains(chave)) cortadas.Add(chave);
            var cena = LakewoodNaCena.DasArvores;
            cena?.TirarEntalhes(chave);
            // (18/11/2026) a queda é a árvore deitada da lista (LakewoodNaCena.Troncos.cs), que chega pela rede junto
            FlorestaDoMundo.DefinirCortadas(cortadas);
            if (NetworkManager != null && quem == NetworkManager.LocalClientId) InventarioJogador.AvisoLocal("A árvore caiu: corte o tronco no chão em toras");
        }
    }

    /// <summary>
    /// A altura do toco de uma árvore cortada (05/12/2026, Docs/30-O-Machado-na-Madeira.md: a árvore se parte no entalhe de
    /// abate): a chave da árvore e a altura do corte, do pé (m; 0, a roída pelo castor, sem o toco do machado). Vai pela rede
    /// (<see cref="MundoDeLakewood"/>) e no save; sem a altura (os saves de antes), o toco tem <see cref="FlorestaDoMundo.TocoSemAltura"/>.
    /// </summary>
    [System.Serializable]
    public struct TocoDaArvore : INetworkSerializeByMemcpy, System.IEquatable<TocoDaArvore>
    {
        public long chave;
        public float altura;

        public bool Equals(TocoDaArvore o) => chave == o.chave && altura == o.altura;
    }
}
