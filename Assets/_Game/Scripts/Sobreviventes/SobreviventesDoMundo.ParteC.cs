using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1) As duas listas de rede da Parte C, no objeto Mundo (nenhum NetworkBehaviour
    /// novo): o estado de cada lugar do registro (um byte por lugar, o índice = LugarDaParteC.Indice) e as chaves das caixas
    /// reviradas pelos jogadores. Criadas no Awake (antes do spawn), limpas no começo de cada partida no anfitrião; só o
    /// anfitrião escreve, todos leem.
    /// O save em duas metades (a lição do bug 1 da Parte B): o RestaurarAParteC só guarda; as caixas são aplicadas no primeiro
    /// quadro com a Parte B ligada; os lugares (os estados e, pelos métodos parciais do C2a, os mortos e o reforço), no primeiro
    /// quadro com a Parte C ligada. Enquanto uma metade não foi aplicada, o CopiarAParteC grava o que veio do save, sem mexer.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        NetworkList<byte> _estadosDosLugares;   // o índice = LugarDaParteC.Indice
        NetworkList<int> _caixasReviradas;      // as chaves abertas por jogadores (SaqueDoLugar.ChaveDaCaixa)

        // o que veio do save (guardado pelo RestaurarAParteC; cópias, nunca as listas do MundoSalvo)
        List<Salvar.LugarSalvo> _salvoDosLugares;
        List<int> _caixasSalvas;
        int _versaoSalva;
        bool _caixasAplicadas, _lugaresAplicados;
        // a Parte C nesta máquina: o porquê da última vez (o log da troca) e o tamanho da lista conferido no cliente
        string _porQueDaParteC;
        bool _tamanhoConferido, _tamanhoErrado;

        /// <summary>As caixas do save já entraram (o C2b não marca nada antes).</summary>
        internal bool CaixasAplicadas => _caixasAplicadas;
        /// <summary>Os lugares do save já entraram (a lista dos estados está cheia).</summary>
        internal bool LugaresAplicados => _lugaresAplicados;
        /// <summary>Quantas caixas reviradas (para o F1).</summary>
        internal int QuantasCaixasReviradas => _caixasReviradas != null ? _caixasReviradas.Count : 0;

        static IReadOnlyList<LugarDaParteC> Registro
        {
            get
            {
                var l = World.LakewoodNaCena.Instancia;
                return l != null && l.ChaoNoMapa != null ? l.ChaoNoMapa.Lugares : null;
            }
        }

        // SobreviventesDoMundo.Awake: antes do spawn (o NGO junta as variáveis de rede ao spawnar), nunca depois
        void CriarAsListasDaParteC()
        {
            _estadosDosLugares = new NetworkList<byte>();
            _caixasReviradas = new NetworkList<int>();
            CriarAsListasDoLote2();   // (11/12/2026, a Parte C, lote 2: SobreviventesDoMundo.Lote2.cs)
            CriarAsListasDoLote3();   // (12/12/2026, a Parte C, lote 3: SobreviventesDoMundo.Lote3.cs)
        }

        // SobreviventesDoMundo.OnNetworkSpawn, nas DUAS máquinas: zera o estado de partida (a cena do Lakewood não recarrega
        // entre as partidas); no anfitrião, limpa as listas; depois o gancho de cada módulo
        void ComecarAPartidaC()
        {
            _salvoDosLugares = null;
            _caixasSalvas = null;
            _versaoSalva = 0;
            _caixasAplicadas = false;
            _lugaresAplicados = false;
            _porQueDaParteC = null;
            _tamanhoConferido = false;
            _tamanhoErrado = false;
            if (IsServer)
            {
                _estadosDosLugares?.Clear();
                _caixasReviradas?.Clear();
            }
            ComecarOLote2();   // (11/12/2026, a Parte C, lote 2: o estado de partida e, no anfitrião, as 2 listas)
            ComecarOLote3();   // (12/12/2026, a Parte C, lote 3: o estado de partida e, no anfitrião, a rede do lote 3)
            try { GanchosDaParteC.AoComecarAPartida?.Invoke(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // do Update (todas as máquinas, antes do "if (!Pronto) return"): o log da troca, o tamanho no cliente e as duas metades
        // do save no anfitrião
        void AplicarAParteCSePreciso()
        {
            if (!IsSpawned) return;
            var lw = World.MundoDeLakewood.Instancia;
            if (lw != null && lw.Pronto)
            {
                // (11/12/2026, a revisão do C1) o Motivo ("" ligada; senão um texto fixo) não aloca a cada quadro; o PorQue
                // montava a frase "desligada (...)" em todos os quadros do Dia 0, da fuga e da campanha antes do ataque
                string motivo = RegrasDaParteC.Motivo;
                if (motivo != _porQueDaParteC)
                {
                    _porQueDaParteC = motivo;
                    Debug.Log(motivo.Length == 0 ? "[ParteC] Ligada." : $"[ParteC] Desligada: {motivo}.");
                }
            }
            if (!IsServer)
            {
                ConferirOTamanho();
                ConferirOTamanhoDoLote2();   // (11/12/2026, a Parte C, lote 2: as bases aliadas)
                return;
            }
            // (quem veio de um save espera o Salvamento restaurar: o Restaurar roda no primeiro quadro com o Lakewood pronto)
            if (!Salvar.Salvamento.JaRestaurou) return;
            if (!_caixasAplicadas && RegrasDaParteB.Ligada)
            {
                try { AplicarAsCaixas(); }
                catch (System.Exception e) { Debug.LogException(e); }
                _caixasAplicadas = true;
            }
            if (!_lugaresAplicados && RegrasDaParteC.Ligada && Registro != null)
            {
                try { AplicarOsLugaresDoSave(); }
                catch (System.Exception e) { Debug.LogException(e); }
                _lugaresAplicados = true;
            }
            // (11/12/2026, a Parte C, lote 2) os relatórios, as bases aliadas e os números da pedreira, no mesmo quadro dos lugares
            try { AplicarOLote2(); }
            catch (System.Exception e) { Debug.LogException(e); }
            // (12/12/2026, a Parte C, lote 3) o save do lote 3 (as casas da cidade do clã, a arena), no mesmo quadro
            try { AplicarOLote3(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        void AplicarAsCaixas()
        {
            _caixasReviradas.Clear();
            var vistas = new HashSet<int>();
            if (_caixasSalvas != null)
                foreach (int k in _caixasSalvas)
                    if (vistas.Add(k)) _caixasReviradas.Add(k);
            Debug.Log($"[ParteC] As caixas do save aplicadas: {_caixasReviradas.Count}.");
        }

        void AplicarOsLugaresDoSave()
        {
            var reg = Registro;
            _estadosDosLugares.Clear();
            foreach (var l in reg) _estadosDosLugares.Add((byte)l.EstadoInicial);
            int aplicados = 0;
            if (_salvoDosLugares != null)
                foreach (var s in _salvoDosLugares)
                {
                    try
                    {
                        if (s == null || string.IsNullOrEmpty(s.nome)) continue;
                        int i = IndiceDoLugar(s.nome);
                        if (i < 0)
                        {
                            Debug.Log($"[ParteC] O lugar \"{s.nome}\" do save não existe mais: ignorado.");
                            continue;
                        }
                        if (!SalvaOEstado(reg[i])) continue;   // (a revisão do C1: o Teste e os desligados ficam no estado inicial)
                        if (s.estado < 0 || s.estado > (int)EstadoDoLugar.Ligada) continue;
                        _estadosDosLugares[i] = (byte)s.estado;
                        aplicados++;
                    }
                    catch (System.Exception e) { Debug.LogException(e); }
                }
            // os mortos e o reforço (C2a: SobreviventesDoMundo.Lugares.cs), pelo nome
            try { AplicarOsLugares(_salvoDosLugares ?? new List<Salvar.LugarSalvo>()); }
            catch (System.Exception e) { Debug.LogException(e); }
            Debug.Log($"[ParteC] Os lugares do save aplicados: {aplicados} (versão {_versaoSalva}).");
        }

        // no cliente: a lista do anfitrião tem de ter o tamanho do registro daqui (um asset diferente com a mesma versão 44)
        void ConferirOTamanho()
        {
            if (_tamanhoConferido || _estadosDosLugares == null || _estadosDosLugares.Count == 0) return;
            var reg = Registro;
            if (reg == null) return;
            _tamanhoConferido = true;
            if (_estadosDosLugares.Count == reg.Count) return;
            _tamanhoErrado = true;
            Debug.LogError($"[ParteC] O anfitrião tem {_estadosDosLugares.Count} lugares e este jogo tem {reg.Count}: os estados ficam Fechado.");
        }

        /// <summary>O índice do lugar pelo nome (a chave do save), ou -1.</summary>
        internal static int IndiceDoLugar(string nome)
        {
            var reg = Registro;
            if (reg == null || string.IsNullOrEmpty(nome)) return -1;
            for (int i = 0; i < reg.Count; i++)
                if (reg[i].Nome == nome) return i;
            return -1;
        }

        /// <summary>O estado do lugar (qualquer máquina); Fechado fora da lista (a Parte C ainda desligada, ou o tamanho errado).</summary>
        public static EstadoDoLugar EstadoDe(int lugar)
        {
            var s = Instancia;
            if (s == null || s._estadosDosLugares == null || s._tamanhoErrado || !s.IsSpawned) return EstadoDoLugar.Fechado;
            if (lugar < 0 || lugar >= s._estadosDosLugares.Count) return EstadoDoLugar.Fechado;
            return (EstadoDoLugar)s._estadosDosLugares[lugar];
        }

        /// <summary>Só no anfitrião: o estado novo do lugar (o log e o gancho). Falso se a lista ainda não foi enchida.</summary>
        internal bool MudarOEstado(int lugar, EstadoDoLugar novo)
        {
            if (!IsServer || !IsSpawned || _estadosDosLugares == null) return false;
            if (lugar < 0 || lugar >= _estadosDosLugares.Count) return false;
            var antes = (EstadoDoLugar)_estadosDosLugares[lugar];
            if (antes == novo) return true;
            _estadosDosLugares[lugar] = (byte)novo;
            var reg = Registro;
            var l = reg != null && lugar < reg.Count ? reg[lugar] : null;
            Debug.Log($"[Lugares] {(l != null ? l.Nome : $"o lugar {lugar}")}: {antes} → {novo}{(l != null && l.Numero > 0 ? $" ({l.NaFrase})" : "")}.");
            try { GanchosDaParteC.AoMudarOEstado?.Invoke(lugar, antes, novo); }
            catch (System.Exception e) { Debug.LogException(e); }
            return true;
        }

        /// <summary>A caixa já foi revirada por um jogador (qualquer máquina).</summary>
        public static bool CaixaRevirada(int chave)
        {
            var s = Instancia;
            return s != null && s.IsSpawned && s._caixasReviradas != null && s._caixasReviradas.Contains(chave);
        }

        /// <summary>Só no anfitrião: marca a caixa como revirada. Falso se já estava (ou fora do anfitrião).</summary>
        internal bool MarcarCaixa(int chave)
        {
            if (!IsServer || !IsSpawned || _caixasReviradas == null) return false;
            if (_caixasReviradas.Contains(chave)) return false;
            _caixasReviradas.Add(chave);
            return true;
        }

        // ------------------------------------------------------------------ o save (o Salvamento chama, só no anfitrião)

        /// <summary>
        /// Grava a Parte C no save, em duas metades (cada uma num try): o que já foi aplicado sai do jogo; o que não foi, sai
        /// igual ao que veio do save. A versão só vai a 1 com as duas metades aplicadas.
        /// </summary>
        public void CopiarAParteC(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try
            {
                var caixas = new List<int>();
                if (_caixasAplicadas && _caixasReviradas != null)
                    foreach (int k in _caixasReviradas) caixas.Add(k);
                else if (_caixasSalvas != null) caixas.AddRange(_caixasSalvas);
                m.caixasReviradas = caixas;
            }
            catch (System.Exception e) { Debug.LogException(e); }
            try
            {
                var lugares = new List<Salvar.LugarSalvo>();
                var reg = Registro;
                if (_lugaresAplicados && reg != null && _estadosDosLugares != null)
                {
                    for (int i = 0; i < reg.Count && i < _estadosDosLugares.Count; i++)
                        if (SalvaOEstado(reg[i]))   // (a revisão do C1: sem o Teste e sem os desligados)
                            lugares.Add(new Salvar.LugarSalvo { nome = reg[i].Nome, estado = _estadosDosLugares[i] });
                    m.lugaresDaParteC = lugares;
                    CopiarOsLugares(m);   // C2a: os mortos e o reforço, pelo nome
                }
                else
                {
                    if (_salvoDosLugares != null)
                        foreach (var s in _salvoDosLugares) if (s != null) lugares.Add(Copia(s));
                    m.lugaresDaParteC = lugares;
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }
            m.versaoDaParteC = _caixasAplicadas && _lugaresAplicados ? 1 : _versaoSalva;
            CopiarOLote2(m);   // (11/12/2026, a Parte C, lote 2: depois do CopiarOsLugares, que cria o LugarSalvo da Pedreira)
            CopiarOLote3(m);   // (12/12/2026, a Parte C, lote 3: o MundoSalvo.lote3)
        }

        /// <summary>Só guarda o que veio do save (cópias): as duas metades entram no primeiro quadro em que valem.</summary>
        public void RestaurarAParteC(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try
            {
                _salvoDosLugares = new List<Salvar.LugarSalvo>();
                if (m.lugaresDaParteC != null)
                    foreach (var s in m.lugaresDaParteC) if (s != null) _salvoDosLugares.Add(Copia(s));
                _caixasSalvas = m.caixasReviradas != null ? new List<int>(m.caixasReviradas) : new List<int>();
                _versaoSalva = m.versaoDaParteC;
                // (se algo já tinha sido aplicado nesta partida, entra de novo com o que veio agora)
                _caixasAplicadas = false;
                _lugaresAplicados = false;
            }
            catch (System.Exception e) { Debug.LogException(e); }
            RestaurarOLote2(m);   // (11/12/2026, a Parte C, lote 2: só guarda; entra no AplicarOLote2)
            RestaurarOLote3(m);   // (12/12/2026, a Parte C, lote 3: só guarda; entra no AplicarOLote3)
        }

        /// <summary>
        /// (11/12/2026, a revisão do C1) Se o estado do lugar vai para o save e volta dele: só os ativos e fora do Teste. O Teste
        /// é de uma partida só (o 5.8); as Farms 2–8 ficam desligadas até o C5 (o AsSeteProntas) e, se o save guardasse o
        /// Fechado delas, um save do lote 1 as deixaria fechadas para sempre depois do C5 (sem a entrada, nascem Hostis).
        /// O C2a (o CopiarOsLugares e o AplicarOsLugares) segue a mesma regra: só acha no save os lugares que estão aqui.
        /// </summary>
        internal static bool SalvaOEstado(LugarDaParteC l) => l != null && l.Ativo && l.Tipo != TipoDoLugarC.Teste;

        static Salvar.LugarSalvo Copia(Salvar.LugarSalvo s) => new Salvar.LugarSalvo
        {
            nome = s.nome, estado = s.estado, mortos = s.mortos, diaDoReforco = s.diaDoReforco, diaDaInvasao = s.diaDaInvasao,
            guardasMortos = s.guardasMortos, diaDosGuardas = s.diaDosGuardas,   // (11/12/2026, a Parte C, lote 2)
        };

        /// <summary>
        /// O F1 (a ação 3): grava a Parte C num MundoSalvo novo, passa pelo JSON (a ida e a volta do JsonUtility) e compara o
        /// que voltou com o que foi e com o estado de agora. Devolve o resumo (vazio de diferenças: "iguais").
        /// </summary>
        internal string ConferirAIdaEAVolta()
        {
            var ida = new Salvar.MundoSalvo();
            CopiarAParteC(ida);
            var volta = JsonUtility.FromJson<Salvar.MundoSalvo>(JsonUtility.ToJson(ida));
            var erros = new List<string>();
            if (volta == null) return "o JSON não voltou";
            if (volta.versaoDaParteC != ida.versaoDaParteC) erros.Add($"a versão {ida.versaoDaParteC} voltou {volta.versaoDaParteC}");
            int nl = ida.lugaresDaParteC?.Count ?? 0, nv = volta.lugaresDaParteC?.Count ?? 0;
            if (nl != nv) erros.Add($"{nl} lugares foram e {nv} voltaram");
            else
                for (int i = 0; i < nl; i++)
                {
                    var a = ida.lugaresDaParteC[i];
                    var b = volta.lugaresDaParteC[i];
                    if (a.nome != b.nome || a.estado != b.estado || a.mortos != b.mortos || a.diaDoReforco != b.diaDoReforco || a.diaDaInvasao != b.diaDaInvasao)
                        erros.Add($"o lugar {a.nome} voltou diferente");
                }
            int ci = ida.caixasReviradas?.Count ?? 0, cv = volta.caixasReviradas?.Count ?? 0;
            if (ci != cv) erros.Add($"{ci} caixas foram e {cv} voltaram");
            else
                for (int i = 0; i < ci; i++)
                    if (ida.caixasReviradas[i] != volta.caixasReviradas[i]) erros.Add($"a caixa {ida.caixasReviradas[i]} voltou diferente");
            // o que voltou bate com o jogo agora (só com a metade aplicada)
            if (_lugaresAplicados && volta.lugaresDaParteC != null)
                foreach (var s in volta.lugaresDaParteC)
                {
                    int i = IndiceDoLugar(s.nome);
                    if (i < 0 || EstadoDe(i) != (EstadoDoLugar)s.estado) erros.Add($"o lugar {s.nome} não bate com o jogo");
                }
            if (_caixasAplicadas && volta.caixasReviradas != null)
                foreach (int k in volta.caixasReviradas)
                    if (!CaixaRevirada(k)) erros.Add($"a caixa {k} não bate com o jogo");
            string resumo = $"{nv} lugares, {cv} caixas, versão {volta.versaoDaParteC}; metades aplicadas: caixas {(_caixasAplicadas ? "sim" : "não")}, lugares {(_lugaresAplicados ? "sim" : "não")}";
            return erros.Count == 0 ? $"a ida e a volta iguais ({resumo})" : $"DIFERENTES: {string.Join("; ", erros)} ({resumo})";
        }

        partial void CopiarOsLugares(Salvar.MundoSalvo m);             // C2a (SobreviventesDoMundo.Lugares.cs)
        partial void AplicarOsLugares(List<Salvar.LugarSalvo> salvos);  // C2a (SobreviventesDoMundo.Lugares.cs)
    }
}
