using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C2a) O save dos zumbis dos lugares: os mortos (um bit por vaga; os bits 32+
    /// marcam as vagas que voltaram como errantes no reforço) e o dia do reforço, pelo nome do lugar. Só os lugares que o
    /// estado também salva (o <see cref="SalvaOEstado"/>: ativos e fora do Teste). A memória fica no ZombieManager.Lugares.
    /// </summary>
    public partial class SobreviventesDoMundo
    {
        // o CopiarAParteC já pôs um LugarSalvo por lugar (o nome e o estado): aqui entram os mortos e o reforço
        partial void CopiarOsLugares(Salvar.MundoSalvo m)
        {
            var zm = ZombieManager.Instancia;
            var reg = Registro;
            if (m == null || m.lugaresDaParteC == null || zm == null || reg == null) return;
            foreach (var s in m.lugaresDaParteC)
            {
                if (s == null) continue;
                int i = IndiceDoLugar(s.nome);
                if (i < 0 || !SalvaOEstado(reg[i])) continue;
                if (!zm.MemoriaDoLugar(i, out long mortos, out int dia)) continue;   // (sem memória: os 0 e -1 de fábrica)
                s.mortos = mortos;
                s.diaDoReforco = dia;
            }
        }

        // no primeiro quadro com a Parte C ligada (o AplicarOsLugaresDoSave), depois dos estados
        partial void AplicarOsLugares(List<Salvar.LugarSalvo> salvos)
        {
            var reg = Registro;
            if (salvos == null || reg == null) return;
            var zm = ZombieManager.Instancia;
            if (zm == null)
            {
                Debug.LogWarning("[Zumbis do lugar] Sem o ZombieManager: os mortos e o reforço do save ficaram de fora.");
                return;
            }
            int n = 0;
            foreach (var s in salvos)
            {
                if (s == null || string.IsNullOrEmpty(s.nome)) continue;
                int i = IndiceDoLugar(s.nome);
                if (i < 0 || !SalvaOEstado(reg[i])) continue;
                if (s.mortos == 0 && s.diaDoReforco < 0) continue;
                zm.LembrarOLugar(i, s.mortos, s.diaDoReforco);
                n++;
            }
            Debug.Log($"[Zumbis do lugar] Os mortos e o reforço do save: {n} lugares.");
        }
    }
}
