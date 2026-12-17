using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1) Os lotes de todos (os do asset, na mesma ordem e no mesmo índice, e no fim
    /// os feitos em código: hoje só o lote de prova do Editor) e o registro dos lugares da Parte C. O MontarOsLotes começa pelo
    /// JuntarOsLotes; o registro é montado logo depois dele, no construtor. Fixo depois do construtor (o Teste muda só pela
    /// main thread); seguro para ler em qualquer thread.
    /// </summary>
    public sealed partial class ChaoDeLakewood
    {
        /// <summary>O asset (mesmo índice) e, no fim, os lotes em código.</summary>
        public readonly List<LoteDoMapa> TodosOsLotes = new List<LoteDoMapa>();

        /// <summary>Quantos lotes vêm do asset (os em código começam neste índice).</summary>
        public int LotesDoAsset { get; private set; }

        /// <summary>O registro dos lugares da Parte C (ordem fixa: as Farm N, o sítio, o Teste).</summary>
        public IReadOnlyList<LugarDaParteC> Lugares => _lugares;
        List<LugarDaParteC> _lugares = new List<LugarDaParteC>();

        void JuntarOsLotes()
        {
            TodosOsLotes.Clear();
            if (Mapa.lotes != null) TodosOsLotes.AddRange(Mapa.lotes);
            LotesDoAsset = TodosOsLotes.Count;
            TodosOsLotes.AddRange(LugaresDaParteC.LotesEmCodigo(Mapa));
            if (Application.isPlaying)
                Debug.Log($"[Lotes] TodosOsLotes: {LotesDoAsset} do asset + {TodosOsLotes.Count - LotesDoAsset} em código.");
        }

        void MontarOsLugaresDaParteC()
        {
            var t0 = System.Diagnostics.Stopwatch.StartNew();
            _lugares = LugaresDaParteC.Montar(Mapa, TodosOsLotes, Usina);   // (12/12/2026, a Parte C, lote 3: a Usina pela casa de força)
            if (!Application.isPlaying) return;
            int fazendas = 0, ativos = 0;
            foreach (var l in _lugares)
            {
                if (l.Tipo == TipoDoLugarC.Fazenda && l.Numero > 0) fazendas++;
                if (l.Ativo) ativos++;
            }
            Debug.Log($"[Lugares] O registro: {_lugares.Count} lugares ({fazendas} fazendas, {ativos} ativos) em {t0.Elapsed.TotalMilliseconds:0.0} ms.");
        }

        /// <summary>O lugar ativo que contém o ponto do mapa (a caixa mais a folga), ou null. Primeiro o círculo, depois a caixa.</summary>
        public LugarDaParteC LugarEm(float x, float z, float folga = 0f)
        {
            var p = new Vector2(x, z);
            var lugares = _lugares;
            for (int i = 0; i < lugares.Count; i++)
            {
                var l = lugares[i];
                if (!l.Ativo) continue;
                float r = l.Raio + folga;
                if ((p - l.Centro).sqrMagnitude > r * r) continue;
                if (l.Dentro(p, folga)) return l;
            }
            return null;
        }

        /// <summary>O lugar dono do lote (o índice em TodosOsLotes), ou null.</summary>
        public LugarDaParteC LugarDoLote(int indice)
        {
            if (indice < 0) return null;
            var lugares = _lugares;
            for (int i = 0; i < lugares.Count; i++)
            {
                var lotes = lugares[i].Lotes;
                if (lotes == null) continue;
                for (int k = 0; k < lotes.Length; k++)
                    if (lotes[k] == indice) return lugares[i];
            }
            return null;
        }
    }
}
