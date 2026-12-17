using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D0) A rede e o save do lote 2, no objeto Mundo (nenhum NetworkBehaviour novo): os
    /// relatórios das invasões (os mais novos, no máximo <see cref="RegrasDoLote2.Relatorios"/>) e as bases aliadas (uma por base
    /// aliada ativa do registro, na ordem dele), e os 2 Rpcs da conversa das bases (os corpos são do D7b, pelos métodos
    /// parciais). Só o anfitrião escreve; todos leem.
    /// O save no jeito do lote 1 (SobreviventesDoMundo.ParteC.cs): o RestaurarOLote2 só guarda; o AplicarOLote2 põe na rede no
    /// primeiro quadro com a Parte C ligada (logo depois dos estados dos lugares) e entrega os números da pedreira pelo
    /// <see cref="GanchosDoLote2.AoRestaurar"/>; enquanto não foi aplicado, o CopiarOLote2 grava o que veio do save, sem mexer.
    /// Os números da Pedreira (o dia da invasão, os guardas mortos e o dia deles) vão no LugarSalvo dela, escritos DEPOIS do
    /// CopiarOsLugares (o C2a); o mortos e o diaDoReforco (os zumbis do lugar, do C2a) não são tocados.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        NetworkList<RelatorioDaInvasao> _relatorios;      // no máximo RegrasDoLote2.Relatorios; o mais velho sai
        NetworkList<BaseAliadaNaRede> _basesAliadas;       // uma por base aliada ativa (a ordem do registro)

        // o que veio do save (guardado pelo RestaurarOLote2; cópias, nunca as listas do MundoSalvo)
        List<Salvar.RelatorioSalvo> _relatoriosSalvos;
        List<Salvar.BaseAliadaSalva> _basesSalvas;
        int _diaDaInvasaoSalvo = -1, _guardasMortosSalvos, _diaDosGuardasSalvo = -1;
        bool _lote2Aplicado;
        // no cliente: o tamanho da lista das bases conferido (uma vez por partida)
        bool _basesConferidas;

        // a cópia local dos relatórios (o caderno lê a cada quadro: refeita a cada leitura, sem alocar)
        static readonly List<RelatorioDaInvasao> _copiaDosRelatorios = new List<RelatorioDaInvasao>(RegrasDoLote2.Relatorios);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOLote2AoComecar() => _copiaDosRelatorios.Clear();

        /// <summary>O save do lote 2 já entrou na rede (o D6b e o D7b só escrevem depois disto).</summary>
        internal bool Lote2Aplicado => _lote2Aplicado;

        /// <summary>O registro dos lugares da Parte C (null fora do Lakewood), para os outros módulos.</summary>
        internal static IReadOnlyList<LugarDaParteC> RegistroDosLugares => Registro;

        /// <summary>O lugar BaseAliada ativo do acampamento a (o índice no IMundoDoJogo.Acampamentos), ou null. Qualquer máquina.</summary>
        internal static LugarDaParteC BaseAliadaDoAcampamento(int a) => LugaresDaParteC.BaseAliadaDoAcampamento(Registro, a);

        // SobreviventesDoMundo.CriarAsListasDaParteC (Awake): antes do spawn, nunca depois
        void CriarAsListasDoLote2()
        {
            _relatorios = new NetworkList<RelatorioDaInvasao>();
            _basesAliadas = new NetworkList<BaseAliadaNaRede>();
        }

        // SobreviventesDoMundo.ComecarAPartidaC (o OnNetworkSpawn, nas duas máquinas): zera o estado de partida; no anfitrião,
        // limpa as listas
        void ComecarOLote2()
        {
            _relatoriosSalvos = null;
            _basesSalvas = null;
            _diaDaInvasaoSalvo = -1;
            _guardasMortosSalvos = 0;
            _diaDosGuardasSalvo = -1;
            _lote2Aplicado = false;
            _basesConferidas = false;
            _copiaDosRelatorios.Clear();
            if (IsServer)
            {
                _relatorios?.Clear();
                _basesAliadas?.Clear();
            }
        }

        // ------------------------------------------------------------------ a leitura (qualquer máquina)

        /// <summary>Os relatórios (do mais velho para o mais novo; a cópia local, refeita a cada leitura). Vazia fora da partida.</summary>
        public static IReadOnlyList<RelatorioDaInvasao> Relatorios
        {
            get
            {
                _copiaDosRelatorios.Clear();
                var s = Instancia;
                if (s != null && s.IsSpawned && s._relatorios != null)
                    for (int i = 0; i < s._relatorios.Count; i++) _copiaDosRelatorios.Add(s._relatorios[i]);
                return _copiaDosRelatorios;
            }
        }

        /// <summary>A base aliada do lugar (o índice no registro). Falso se ela não está na lista (a Parte C desligada).</summary>
        public static bool BaseAliada(int lugar, out BaseAliadaNaRede b)
        {
            b = default;
            var s = Instancia;
            if (s == null || !s.IsSpawned || s._basesAliadas == null || lugar < 0 || lugar > byte.MaxValue) return false;
            for (int i = 0; i < s._basesAliadas.Count; i++)
            {
                var x = s._basesAliadas[i];
                if (x.lugar != lugar) continue;
                b = x;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ a escrita (só o anfitrião)

        /// <summary>
        /// Só no anfitrião (o D6b): um relatório novo no fim da lista; passando de <see cref="RegrasDoLote2.Relatorios"/>, o mais
        /// velho sai. Não chama o <see cref="GanchosDoLote2.AoAcabarAInvasao"/> (quem acabou a invasão chama). Antes do save do lote
        /// 2 aplicado (a Parte C ainda desligada), é ignorado: o AplicarOLote2 trocaria a lista.
        /// </summary>
        internal void NovoRelatorio(in RelatorioDaInvasao r)
        {
            if (!IsServer || !IsSpawned || _relatorios == null) return;
            if (!_lote2Aplicado)
            {
                Debug.LogWarning($"[ParteC] O relatório do dia {r.dia} chegou antes do lote 2 aplicado: ignorado.");
                return;
            }
            _relatorios.Add(r);
            while (_relatorios.Count > RegrasDoLote2.Relatorios) _relatorios.RemoveAt(0);
        }

        /// <summary>
        /// Só no anfitrião (o D7b): o estado novo da base (pelo b.lugar); uma base que não estava na lista entra no fim. Antes do
        /// save do lote 2 aplicado, é ignorado (o AplicarOLote2 trocaria a lista).
        /// </summary>
        internal void MudarABase(in BaseAliadaNaRede b)
        {
            if (!IsServer || !IsSpawned || _basesAliadas == null) return;
            if (!_lote2Aplicado)
            {
                Debug.LogWarning($"[ParteC] A base do lugar {b.lugar} mudou antes do lote 2 aplicado: ignorado.");
                return;
            }
            for (int i = 0; i < _basesAliadas.Count; i++)
            {
                if (_basesAliadas[i].lugar != b.lugar) continue;
                if (!_basesAliadas[i].Equals(b)) _basesAliadas[i] = b;
                return;
            }
            _basesAliadas.Add(b);
        }

        // ------------------------------------------------------------------ a conversa das bases (o cliente pede; o D7b responde)

        /// <summary>Qualquer máquina (a conversa da cidadela): entregar o pedido aberto da base do lugar (o índice no registro).</summary>
        public void PedirEntregaNaBase(int lugar)
        {
            if (IsSpawned && lugar >= 0 && lugar <= byte.MaxValue) EntregarNaBaseRpc((byte)lugar);
        }

        /// <summary>Qualquer máquina (o convite): levar para o refúgio a pessoa da base com a semente dada.</summary>
        public void PedirConviteDaBase(int lugar, int semente)
        {
            if (IsSpawned && lugar >= 0 && lugar <= byte.MaxValue) ConvidarDaBaseRpc((byte)lugar, semente);
        }

        [Rpc(SendTo.Server)]
        void EntregarNaBaseRpc(byte lugar, RpcParams parametros = default)
        {
            if (!RegrasDaParteC.Ligada || !_lote2Aplicado) return;
            EntregarNaBase(lugar, parametros.Receive.SenderClientId);
        }

        [Rpc(SendTo.Server)]
        void ConvidarDaBaseRpc(byte lugar, int semente, RpcParams parametros = default)
        {
            if (!RegrasDaParteC.Ligada || !_lote2Aplicado) return;
            ConvidarDaBase(lugar, semente, parametros.Receive.SenderClientId);
        }

        /// <summary>D7b (AcampamentosDoMundo.Base.cs): no anfitrião, quem (o cliente) entrega o pedido da base do lugar.</summary>
        partial void EntregarNaBase(int lugar, ulong quem);
        /// <summary>D7b: no anfitrião, quem (o cliente) convida a pessoa da base do lugar com a semente.</summary>
        partial void ConvidarDaBase(int lugar, int semente, ulong quem);

        // ------------------------------------------------------------------ o save (o Salvamento chama, só no anfitrião)

        // do CopiarAParteC, no fim (DEPOIS do CopiarOsLugares, que cria o LugarSalvo de cada lugar)
        void CopiarOLote2(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try
            {
                var lista = new List<Salvar.RelatorioSalvo>();
                if (_lote2Aplicado && _relatorios != null)
                    for (int i = 0; i < _relatorios.Count; i++) lista.Add(ParaOSave(_relatorios[i]));
                else if (_relatoriosSalvos != null)
                    foreach (var r in _relatoriosSalvos) if (r != null) lista.Add(Copia(r));
                m.relatoriosDasInvasoes = lista;
            }
            catch (System.Exception e) { Debug.LogException(e); }
            try
            {
                var lista = new List<Salvar.BaseAliadaSalva>();
                var reg = Registro;
                if (_lote2Aplicado && _basesAliadas != null && reg != null)
                {
                    for (int i = 0; i < _basesAliadas.Count; i++)
                    {
                        var b = _basesAliadas[i];
                        if (b.lugar >= reg.Count) continue;
                        lista.Add(ParaOSave(b, reg[b.lugar].Nome));
                    }
                }
                else if (_basesSalvas != null)
                    foreach (var b in _basesSalvas) if (b != null) lista.Add(Copia(b));
                m.basesAliadas = lista;
            }
            catch (System.Exception e) { Debug.LogException(e); }
            try
            {
                // os números da Pedreira: do jogo (os getters do D6b e do D9a) depois de aplicado; senão (ou sem o getter), os do save
                int dia = _diaDaInvasaoSalvo, mortos = _guardasMortosSalvos, diaDosGuardas = _diaDosGuardasSalvo;
                if (_lote2Aplicado)
                {
                    if (GanchosDoLote2.DiaDaInvasao != null) dia = GanchosDoLote2.DiaDaInvasao();
                    if (GanchosDoLote2.GuardasDaPedreira != null) (mortos, diaDosGuardas) = GanchosDoLote2.GuardasDaPedreira();
                }
                var p = LugarSalvoDe(m, LugaresDaParteC.NomeDaPedreira);
                if (p != null)
                {
                    p.diaDaInvasao = dia;
                    p.guardasMortos = mortos;
                    p.diaDosGuardas = diaDosGuardas;
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // do RestaurarAParteC, no fim: só guarda (cópias); entra no primeiro quadro com a Parte C ligada
        void RestaurarOLote2(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try
            {
                _relatoriosSalvos = new List<Salvar.RelatorioSalvo>();
                if (m.relatoriosDasInvasoes != null)
                    foreach (var r in m.relatoriosDasInvasoes) if (r != null) _relatoriosSalvos.Add(Copia(r));
                _basesSalvas = new List<Salvar.BaseAliadaSalva>();
                if (m.basesAliadas != null)
                    foreach (var b in m.basesAliadas) if (b != null && !string.IsNullOrEmpty(b.nome)) _basesSalvas.Add(Copia(b));
                var p = LugarSalvoDe(m, LugaresDaParteC.NomeDaPedreira);
                _diaDaInvasaoSalvo = p != null ? p.diaDaInvasao : -1;
                _guardasMortosSalvos = p != null ? p.guardasMortos : 0;
                _diaDosGuardasSalvo = p != null ? p.diaDosGuardas : -1;
                // (se algo já tinha sido aplicado nesta partida, entra de novo com o que veio agora)
                _lote2Aplicado = false;
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // do AplicarAParteCSePreciso (no anfitrião, a cada quadro, depois do save restaurado e dos estados dos lugares)
        void AplicarOLote2()
        {
            if (_lote2Aplicado || !IsServer || !RegrasDaParteC.Ligada || Registro == null || _relatorios == null || _basesAliadas == null) return;
            _lote2Aplicado = true;
            var reg = Registro;
            try
            {
                _relatorios.Clear();
                if (_relatoriosSalvos != null)
                {
                    int de = Mathf.Max(0, _relatoriosSalvos.Count - RegrasDoLote2.Relatorios);
                    for (int i = de; i < _relatoriosSalvos.Count; i++) _relatorios.Add(DoSave(_relatoriosSalvos[i]));
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }
            int doSave = 0;
            try
            {
                _basesAliadas.Clear();
                for (int i = 0; i < reg.Count && i <= byte.MaxValue; i++)
                {
                    var l = reg[i];
                    if (l == null || !l.Ativo || l.Tipo != TipoDoLugarC.BaseAliada) continue;
                    var b = BaseAliadaNaRede.DeFabrica(i);
                    if (_basesSalvas != null)
                        foreach (var s in _basesSalvas)
                        {
                            if (s.nome != l.Nome) continue;
                            b = DoSave(s, i);
                            doSave++;
                            break;
                        }
                    _basesAliadas.Add(b);
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }
            Debug.Log($"[ParteC] O lote 2 do save aplicado: {_relatorios.Count} relatório(s), {_basesAliadas.Count} base(s) aliada(s) ({doSave} do save); "
                + $"a Pedreira: a invasão no dia {_diaDaInvasaoSalvo}, guardas mortos {_guardasMortosSalvos}, voltam no dia {_diaDosGuardasSalvo}.");
            try { GanchosDoLote2.AoRestaurar?.Invoke(_diaDaInvasaoSalvo, _guardasMortosSalvos, _diaDosGuardasSalvo); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // do ConferirOTamanho (no cliente, a cada quadro até conferir): a lista das bases do anfitrião tem de bater com o registro daqui
        void ConferirOTamanhoDoLote2()
        {
            if (_basesConferidas || _basesAliadas == null || _basesAliadas.Count == 0) return;
            var reg = Registro;
            if (reg == null) return;
            _basesConferidas = true;
            int aqui = 0;
            foreach (var l in reg) if (l != null && l.Ativo && l.Tipo == TipoDoLugarC.BaseAliada) aqui++;
            if (_basesAliadas.Count != aqui)
                Debug.LogError($"[ParteC] O anfitrião tem {_basesAliadas.Count} bases aliadas e este jogo tem {aqui}: cada base é achada pelo índice do lugar.");
        }

        /// <summary>O resumo do lote 2 para o F1 (a linha do D0 na aba Lugares).</summary>
        internal string ResumoDoLote2()
        {
            if (!IsSpawned || _relatorios == null || _basesAliadas == null) return "Lote 2: fora da partida.";
            var reg = Registro;
            var sb = new System.Text.StringBuilder();
            sb.Append($"Lote 2: {(_lote2Aplicado || !IsServer ? "" : "(o save ainda não aplicado) ")}{_relatorios.Count} relatório(s)");
            for (int i = 0; i < _basesAliadas.Count; i++)
            {
                var b = _basesAliadas[i];
                string nome = reg != null && b.lugar < reg.Count ? reg[b.lugar].Nome : $"lugar {b.lugar}";
                sb.Append($"; {nome}: {b.pedidos} pedido(s)");
                if (b.TemPedido) sb.Append($", aberto {(Item)b.item} × {b.quantos} (dia {b.diaDoPedido})");
                if (b.recrutou != 0) sb.Append(", recrutou");
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ as conversões (o JsonUtility: os números em int)

        static Salvar.LugarSalvo LugarSalvoDe(Salvar.MundoSalvo m, string nome)
        {
            if (m == null || m.lugaresDaParteC == null) return null;
            foreach (var s in m.lugaresDaParteC) if (s != null && s.nome == nome) return s;
            return null;
        }

        static Salvar.RelatorioSalvo ParaOSave(in RelatorioDaInvasao r) => new Salvar.RelatorioSalvo
        {
            dia = r.dia, hora = r.hora, como = r.como, fim = r.fim, invasores = r.invasores, mortosDeles = r.mortosDeles,
            ferido1 = r.ferido1, ferido2 = r.ferido2, morto = r.morto, heroi = r.heroi, comidaLevada = r.comidaLevada,
            muroPerdido = r.muroPerdido, eraPortao = r.eraPortao, semente = r.semente,
        };

        static RelatorioDaInvasao DoSave(Salvar.RelatorioSalvo s) => new RelatorioDaInvasao
        {
            dia = (ushort)Mathf.Clamp(s.dia, 0, ushort.MaxValue), hora = (byte)Mathf.Clamp(s.hora, 0, 23),
            como = (byte)Mathf.Clamp(s.como, 0, byte.MaxValue), fim = (byte)Mathf.Clamp(s.fim, 0, byte.MaxValue),
            invasores = (byte)Mathf.Clamp(s.invasores, 0, byte.MaxValue), mortosDeles = (byte)Mathf.Clamp(s.mortosDeles, 0, byte.MaxValue),
            ferido1 = (ushort)Mathf.Clamp(s.ferido1, 0, ushort.MaxValue), ferido2 = (ushort)Mathf.Clamp(s.ferido2, 0, ushort.MaxValue),
            morto = (ushort)Mathf.Clamp(s.morto, 0, ushort.MaxValue), heroi = (ushort)Mathf.Clamp(s.heroi, 0, ushort.MaxValue),
            comidaLevada = (byte)Mathf.Clamp(s.comidaLevada, 0, byte.MaxValue), muroPerdido = (byte)Mathf.Clamp(s.muroPerdido, 0, 100),
            eraPortao = (byte)(s.eraPortao != 0 ? 1 : 0), semente = s.semente,
        };

        static Salvar.RelatorioSalvo Copia(Salvar.RelatorioSalvo s) => new Salvar.RelatorioSalvo
        {
            dia = s.dia, hora = s.hora, como = s.como, fim = s.fim, invasores = s.invasores, mortosDeles = s.mortosDeles,
            ferido1 = s.ferido1, ferido2 = s.ferido2, morto = s.morto, heroi = s.heroi, comidaLevada = s.comidaLevada,
            muroPerdido = s.muroPerdido, eraPortao = s.eraPortao, semente = s.semente,
        };

        static Salvar.BaseAliadaSalva ParaOSave(in BaseAliadaNaRede b, string nome) => new Salvar.BaseAliadaSalva
        {
            nome = nome, pedidos = b.pedidos, pedido = b.pedido, item = ((Item)b.item).ToString(), quantos = b.quantos,
            recrutou = b.recrutou, diaDoPedido = b.diaDoPedido,
        };

        static BaseAliadaNaRede DoSave(Salvar.BaseAliadaSalva s, int lugar)
        {
            // o item pelo NOME (um Item novo no meio da lista não troca o pedido de ninguém); um nome que sumiu fecha o pedido
            bool temItem = System.Enum.TryParse(s.item ?? "", out Item item) && System.Enum.IsDefined(typeof(Item), item);
            int pedido = Mathf.Clamp(s.pedido, 0, byte.MaxValue);
            if (pedido != RegrasDoLote2.SemPedido && (!temItem || item == Item.Nada || s.quantos <= 0)) pedido = RegrasDoLote2.SemPedido;
            return new BaseAliadaNaRede
            {
                lugar = (byte)Mathf.Clamp(lugar, 0, byte.MaxValue),
                pedidos = (byte)Mathf.Clamp(s.pedidos, 0, RegrasDoLote2.PedidosNoMaximo),
                pedido = (byte)pedido,
                item = (ushort)(pedido != RegrasDoLote2.SemPedido ? (int)item : 0),
                quantos = (byte)(pedido != RegrasDoLote2.SemPedido ? Mathf.Clamp(s.quantos, 0, byte.MaxValue) : 0),
                recrutou = (byte)(s.recrutou != 0 ? 1 : 0),
                diaDoPedido = (ushort)Mathf.Clamp(s.diaDoPedido, 0, ushort.MaxValue),
            };
        }

        static Salvar.BaseAliadaSalva Copia(Salvar.BaseAliadaSalva s) => new Salvar.BaseAliadaSalva
        {
            nome = s.nome, pedidos = s.pedidos, pedido = s.pedido, item = s.item, quantos = s.quantos, recrutou = s.recrutou,
            diaDoPedido = s.diaDoPedido,
        };
    }
}
