using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C2c junto do C2b) As caixas que abrem nas peças dos lugares (o baú da guarita do lugar
    /// de teste): cada <see cref="PontoDeCaixa"/> da <see cref="PecaDoLugar"/> que entra na cena ganha uma
    /// <see cref="CaixaNaMira"/>, filha da peça (sai com ela). Sem MonoBehaviour: a inscrição é feita a cada Play, logo depois
    /// de o gancho zerar (o SubsystemRegistration vem antes do BeforeSceneLoad). Só entra com o C2b (a CaixaNaMira).
    /// </summary>
    static class CaixasDasPecas
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            LugaresNaCena.AoMontarAPeca -= AoMontarAPeca;
            LugaresNaCena.AoMontarAPeca += AoMontarAPeca;
        }

        static void AoMontarAPeca(LugarDaParteC l, GameObject go, PecaDoLugar p)
        {
            try
            {
                if (go == null || p == null || p.Caixas.Count == 0) return;
                CaixaNaMira.TirarDe(go.transform);
                CaixoteDeArmas.TirarDe(go.transform);   // (12/12/2026, a Parte C, lote 3: o F10b)
                foreach (var pt in p.Caixas)
                {
                    CaixaNaMira.Por(go.transform, pt.Lugar, pt.Giro, pt.Forma, pt.Unidade);
                    // (F10b) o caixote de armas não está na malha da peça: o modelo dele (o caixote verde comprido com as alças) vem daqui
                    if (pt.Forma == SaqueDoLugar.CaixoteDeArmas) CaixoteDeArmas.Por(go.transform, pt.Lugar, pt.Giro);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Caixa] As caixas da peça {p?.Nome} ({l?.Nome}) deram erro: {e}");
            }
        }
    }
}
