using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A conquista da pedreira (12/12/2026, a Parte C, lote 3: o F11b, o projeto 10.5), no anfitrião, nos dois modos. A cada 5 s
    /// (o <see cref="MoradoresDaPedreira"/>) e a cada morte de morador: com a pedreira Hostil, os 8 guardas mortos (os bits do
    /// lote 2) e cada casa com gente "caída" (pelo menos um morto), a pedreira vira Conquistado. O lote 2 já tira os guardas,
    /// apaga o farol e para as invasões (ele ouve o AoMudarOEstado); aqui: a legenda "A pedreira é nossa.", o log e as casas
    /// segurando o fogo (os vivos viram neutros pela linha do Sobrevivente.Faccao.cs). Não volta a Hostil (só a ação 198, teste).
    /// </summary>
    public partial class PedreiraDoMundo
    {
        /// <summary>Qualquer máquina: a pedreira está Conquistado (o Lado dos moradores: neutros).</summary>
        public static bool Conquistada
        {
            get
            {
                var p = Instancia;
                if (p == null) return false;
                int i = p.IndiceDaPedreira();
                return i >= 0 && SobreviventesDoMundo.EstadoDe(i) == EstadoDoLugar.Conquistado;
            }
        }

        /// <summary>No anfitrião: confere a regra e, se ela fecha, conquista (o porquê vai no log).</summary>
        internal void ConferirAConquista(string porque)
        {
            if (!Servidor || !Hostil(out _)) return;
            var m = MoradoresDaPedreira.Instancia;
            var sdm = SobreviventesDoMundo.Instancia;
            if (m == null || sdm == null || !sdm.Lote3Aplicado) return;
            int todos = (1 << RegrasDoLote2.GuardasDaPedreira) - 1;
            if ((_guardasMortos & todos) != todos) return;
            if (!m.TodasAsCasasCaidas(out int caidas, out int comGente)) return;
            Conquistar($"guardas {Bits(_guardasMortos & todos)}/{RegrasDoLote2.GuardasDaPedreira}, casas caídas {caidas}/{comGente}", porque);
        }

        void Conquistar(string regra, string porque)
        {
            int i = IndiceDaPedreira();
            var sdm = SobreviventesDoMundo.Instancia;
            if (i < 0 || sdm == null || !sdm.MudarOEstado(i, EstadoDoLugar.Conquistado)) return;
            if (SobreviventesDoMundo.EstadoDe(i) != EstadoDoLugar.Conquistado) return;
            var m = MoradoresDaPedreira.Instancia;
            int vivos = m != null ? m.NeutralizarAsCasas() : 0;
            var mundo = MundoDeLakewood.Instancia;
            if (mundo != null && mundo.IsSpawned) mundo.LegendaRpc("", MoradoresDaPedreira.TextoDaConquista, 5f);
            Debug.Log($"[Conquista] {regra}: a pedreira é Conquistado; {vivos} vivos viram neutros ({porque}).");
        }

        // ------------------------------------------------------------------ o F1 (as ações 195, 197 e 198)

        /// <summary>No anfitrião (as ações 195 e 197): os 8 guardas mortos (os presentes caem; os outros, pelo bit).</summary>
        internal int MatarOsGuardasNoTeste()
        {
            if (!Servidor) return 0;
            int n = 0;
            for (int i = 0; i < _guardas.Length; i++)
            {
                var s = _guardas[i];
                if (s != null && s.IsSpawned && !s.Morto)
                {
                    s.MatarNoTeste();
                    n++;
                }
            }
            int todos = (1 << RegrasDoLote2.GuardasDaPedreira) - 1;
            int antes = _guardasMortos & todos;
            _guardasMortos |= todos;
            if (_diaDosGuardas < 0) _diaDosGuardas = CicloDoDia.Dia + RegrasDoLote2.ReforcoDaPedreira;
            if (_grupo != null) ContarOsMortos();
            Debug.Log($"[Pedreira] F1: os 8 guardas mortos ({n} presentes caíram, {Bits(todos & ~antes)} pelo bit); voltam no dia {_diaDosGuardas}.");
            return Bits(todos & ~antes);
        }

        /// <summary>No anfitrião (a ação 197): os guardas e um de cada casa; a regra decide.</summary>
        internal string ConquistarNoTeste()
        {
            if (!Servidor) return "Só no anfitrião.";
            if (!Pedreira(out _, out var estado)) return "Sem a pedreira no registro.";
            if (estado != EstadoDoLugar.Hostil) return $"A pedreira está {estado} (a conquista só sai de Hostil).";
            var m = MoradoresDaPedreira.Instancia;
            if (m == null) return "Sem o gerente dos moradores (a partida começou?).";
            MatarOsGuardasNoTeste();
            int mortos = 0;
            for (int h = 0; h < MoradoresDaPedreira.Casas; h++) mortos += m.MatarNoTeste(h, true);
            ConferirAConquista("a ação 197 do F1");
            Pedreira(out _, out estado);
            return estado == EstadoDoLugar.Conquistado
                ? $"Conquistada: os guardas e {mortos} morador(es) (um por casa) mortos agora."
                : $"Ainda {estado}: a regra não fechou (o log diz; o save do lote 3 já entrou?).";
        }

        /// <summary>No anfitrião (a ação 198, só para o teste): a pedreira volta a Hostil.</summary>
        internal string DesconquistarNoTeste()
        {
            if (!Servidor) return "Só no anfitrião.";
            int i = IndiceDaPedreira();
            var sdm = SobreviventesDoMundo.Instancia;
            if (i < 0 || sdm == null) return "Sem a pedreira no registro.";
            var antes = SobreviventesDoMundo.EstadoDe(i);
            if (!sdm.MudarOEstado(i, EstadoDoLugar.Hostil)) return "O estado não mudou (a lista dos lugares ainda vazia?).";
            Debug.Log($"[Conquista] TESTE: a pedreira voltou de {antes} a Hostil (a ação 198 do F1; no jogo, nunca volta).");
            // (16/12/2026, o conserto do Play, rodada 2: o T198) conquistada, o teto era só dos moradores (14); hostil de novo, os
            // guardas que vão voltar contam antes, e os moradores que passam do teto saem (antes: 8 guardas + 7 moradores = 15)
            var m = MoradoresDaPedreira.Instancia;
            int tirados = m != null ? m.TirarOsQuePassamDoTeto("a ação 198") : 0;
            return $"TESTE: a pedreira voltou a Hostil (era {antes}){(tirados > 0 ? $"; {tirados} morador(es) saíram pelo teto" : "")}.";
        }
    }
}
