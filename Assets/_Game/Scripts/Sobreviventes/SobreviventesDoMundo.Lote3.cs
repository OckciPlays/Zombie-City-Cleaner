using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.5 e 5.6) A rede e o save do lote 3, no objeto Mundo (nenhum
    /// NetworkBehaviour novo): uma NetworkVariable com o <see cref="Lote3NaRede"/> (as casas vivas da cidade do clã na onda 1; a
    /// arena e o gerador na onda 2), o Rpc do galão no gerador (o corpo é do F13, pelo método parcial) e o Lote3Salvo do save.
    /// O save no jeito do lote 2: o RestaurarOLote3 só guarda; o AplicarOLote3 entrega pelo <see cref="GanchosDoLote3.AoRestaurar"/>
    /// no primeiro quadro com a Parte C ligada (depois dos estados dos lugares e do lote 2); enquanto não foi aplicado, o
    /// CopiarOLote3 grava o que veio do save, sem mexer. A rede não é salva (a arena volta Calma; o gerador, parado).
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        NetworkVariable<Lote3NaRede> _lote3;
        // o que veio do save (guardado pelo RestaurarOLote3; uma cópia, nunca o objeto do MundoSalvo)
        Salvar.Lote3Salvo _lote3Salvo;
        bool _lote3Aplicado;

        /// <summary>O save do lote 3 já foi entregue aos módulos (o F11b e o F12 só escrevem o save depois disto).</summary>
        internal bool Lote3Aplicado => _lote3Aplicado;

        /// <summary>O estado do lote 3 na rede (qualquer máquina; o padrão fora da partida).</summary>
        public static Lote3NaRede Lote3
        {
            get
            {
                var s = Instancia;
                return s != null && s.IsSpawned && s._lote3 != null ? s._lote3.Value : default;
            }
        }

        /// <summary>O tempo da rede agora (o ServerTime; 0 fora da partida), o relógio do faseDesde e do geradorAte.</summary>
        public static double TempoDaRede
        {
            get
            {
                var s = Instancia;
                return s != null && s.IsSpawned && s.NetworkManager != null ? s.NetworkManager.ServerTime.Time : 0d;
            }
        }

        /// <summary>O gerador da usina roda agora (o geradorAte ainda não passou).</summary>
        public static bool GeradorLigado => GeradorLigadoEm(Lote3);

        static bool GeradorLigadoEm(in Lote3NaRede x) => x.geradorAte > 0d && x.geradorAte > TempoDaRede;

        // SobreviventesDoMundo.CriarAsListasDaParteC (Awake): antes do spawn, nunca depois
        void CriarAsListasDoLote3()
        {
            _lote3 = new NetworkVariable<Lote3NaRede>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
            _lote3.OnValueChanged += AoMudarOLote3;
        }

        // SobreviventesDoMundo.ComecarAPartidaC (o OnNetworkSpawn, nas duas máquinas): zera o estado de partida; no anfitrião,
        // a rede volta ao padrão (a arena Calma, o gerador parado, nenhuma casa acesa até o F11b escrever)
        void ComecarOLote3()
        {
            _lote3Salvo = null;
            _lote3Aplicado = false;
            if (IsServer && _lote3 != null && !_lote3.Value.Equals(default(Lote3NaRede))) _lote3.Value = default;
        }

        // cada máquina (o anfitrião também, ao escrever): os ganchos da arena e do gerador quando o campo deles muda
        void AoMudarOLote3(Lote3NaRede antes, Lote3NaRede depois)
        {
            if (antes.faseDaArena != depois.faseDaArena)
            {
                try { GanchosDoLote3.AoMudarAArena?.Invoke(antes.Fase, depois.Fase); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
            if (!antes.geradorAte.Equals(depois.geradorAte))
            {
                try { GanchosDoLote3.AoMudarOGerador?.Invoke(GeradorLigadoEm(depois)); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>
        /// Só no anfitrião: o estado novo do lote 3 a partir do de agora (o F11b as casas vivas; o F12 a arena; o F13 o gerador).
        /// Escreve só se mudou.
        /// </summary>
        internal void MudarOLote3(System.Func<Lote3NaRede, Lote3NaRede> f)
        {
            if (!IsServer || !IsSpawned || _lote3 == null || f == null) return;
            var agora = _lote3.Value;
            var novo = f(agora);
            if (!novo.Equals(agora)) _lote3.Value = novo;
        }

        // ------------------------------------------------------------------ o galão no gerador (o cliente pede; o F13 responde)

        /// <summary>Qualquer máquina (a mira do gerador da usina): pôr o galão no gerador.</summary>
        public void PedirGalaoNoGerador()
        {
            if (IsSpawned) PorGalaoRpc();
        }

        [Rpc(SendTo.Server)]
        void PorGalaoRpc(RpcParams parametros = default)
        {
            if (!RegrasDaParteC.Ligada) return;
            PorGalaoNoGerador(parametros.Receive.SenderClientId);
        }

        /// <summary>F13 (onda 2, num partial do SobreviventesDoMundo): no anfitrião, quem (o cliente) pôs o galão no gerador.</summary>
        partial void PorGalaoNoGerador(ulong quem);

        // ------------------------------------------------------------------ o save (o Salvamento chama, só no anfitrião)

        // do CopiarAParteC, no fim (depois do CopiarOLote2)
        void CopiarOLote3(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try
            {
                var s = _lote3Salvo != null ? Copia(_lote3Salvo) : new Salvar.Lote3Salvo();
                if (_lote3Aplicado)
                {
                    if (GanchosDoLote3.Copiar != null)
                    {
                        var x = GanchosDoLote3.Copiar();
                        if (x != null) s = Copia(x);
                    }
                    GanchosDoLote3.Preencher?.Invoke(s);
                }
                m.lote3 = s;
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // do RestaurarAParteC, no fim: só guarda (uma cópia); entra no primeiro quadro com a Parte C ligada
        void RestaurarOLote3(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            try
            {
                _lote3Salvo = m.lote3 != null ? Copia(m.lote3) : new Salvar.Lote3Salvo();
                // (se algo já tinha sido aplicado nesta partida, entra de novo com o que veio agora)
                _lote3Aplicado = false;
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        // do AplicarAParteCSePreciso (no anfitrião, a cada quadro, depois do save restaurado, dos estados dos lugares e do lote 2)
        void AplicarOLote3()
        {
            if (_lote3Aplicado || !IsServer || !RegrasDaParteC.Ligada || Registro == null || !_lugaresAplicados || _lote3 == null) return;
            _lote3Aplicado = true;
            var s = _lote3Salvo != null ? Copia(_lote3Salvo) : new Salvar.Lote3Salvo();
            int mortos = 0;
            for (int b = 0; b < 32; b++) if ((s.mortosDasCasas & (1 << b)) != 0) mortos++;
            int marcadas = 0;
            if (s.diaDasCasas != null) foreach (int d in s.diaDasCasas) if (d > 0) marcadas++;
            Debug.Log($"[Lote3] save: {(_lote3Salvo != null ? "do save" : "de fábrica")}; {mortos} morador(es) morto(s) (0x{s.mortosDasCasas:X}), "
                + $"{marcadas} casa(s) com o dia de encher; troféu da arena {(s.trofeuDaArena ? "já caiu" : "ainda não")}, {s.lutas} luta(s), a última na noite {s.noiteDaUltimaLuta}.");
            try { GanchosDoLote3.AoRestaurar?.Invoke(s); }
            catch (System.Exception e) { Debug.LogException(e); }
        }

        /// <summary>O resumo do lote 3 para o F1 (a linha do F0 na aba Lugares).</summary>
        internal string ResumoDoLote3()
        {
            if (!IsSpawned || _lote3 == null) return "Lote 3: fora da partida.";
            var x = _lote3.Value;
            int casas = 0;
            for (int h = 0; h < LotesDaCidadeDoCla.Casas; h++) if (x.CasaViva(h)) casas++;
            string gerador = GeradorLigadoEm(x) ? $"rodando ({x.geradorAte - TempoDaRede:0} s)" : "parado";
            return $"Lote 3: {(_lote3Aplicado || !IsServer ? "" : "(o save ainda não aplicado) ")}a arena {x.Fase} (luta {x.luta}); "
                + $"casas com gente {casas}/{LotesDaCidadeDoCla.Casas}; o gerador {gerador}";
        }

        static Salvar.Lote3Salvo Copia(Salvar.Lote3Salvo s) => new Salvar.Lote3Salvo
        {
            mortosDasCasas = s.mortosDasCasas,
            diaDasCasas = s.diaDasCasas != null ? (int[])s.diaDasCasas.Clone() : new int[0],
            trofeuDaArena = s.trofeuDaArena,
            noiteDaUltimaLuta = s.noiteDaUltimaLuta,
            lutas = s.lutas,
            estoqueDaFeira = s.estoqueDaFeira != null ? (int[])s.estoqueDaFeira.Clone() : new int[0],   // (o F11c)
            diaDaFeira = s.diaDaFeira,
        };
    }
}
