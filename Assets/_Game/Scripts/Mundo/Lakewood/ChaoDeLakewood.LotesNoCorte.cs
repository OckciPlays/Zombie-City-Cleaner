using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F11a, o projeto 9.2) Os lotes da cidade do clã (os 8 do <see cref="LotesDaCidadeDoCla"/>,
    /// no Degrau da cidade da cava da pedreira): o patamar deles é o degrau do corte em que caem (o alvo plano do
    /// <see cref="AlvoDoCorte"/>), lido do pátio da cava, que o <see cref="MontarOsPatios"/> já pôs no _patios quando o
    /// <see cref="MontarOsLotes"/> roda. Assim o lote NASCE com a altura do degrau, antes do plano da obra e da trilha. Os outros
    /// lotes não mudam. O <see cref="ConferirOsLotesNosPatios"/> (o C4) pula a cidade do clã pelo nome (o F0). As consultas
    /// públicas (a ação 191) são seguras em várias threads (o _patios é fixo depois do construtor).
    /// </summary>
    public sealed partial class ChaoDeLakewood
    {
        /// <summary>O quanto o degrau de um canto do lote pode diferir do do meio sem que o lote atravesse a parede de 4 m (m).</summary>
        public const float FolgaDoDegrauDoLote = 0.05f;
        /// <summary>O talude dos lotes no corte (m): o patamar é o próprio degrau, plano.</summary>
        public const float TaludeNoCorte = 0.5f;

        // o erro "sem a cava" sai uma vez por chão (são 8 lotes)
        bool _semACavaAvisado;

        // a altura do degrau do corte em que o lote da cidade do clã cai (falso para os outros lotes, e sem a cava)
        bool AlturaNoCorte(LoteDoMapa l, out float h)
        {
            h = 0f;
            if (l == null || l.cidade != LugaresDaParteC.NomeDaCidadeDoCla) return false;
            if (!CavaNoChao(out var cava))
            {
                if (!_semACavaAvisado) Debug.LogError("[Cidade] ERRO: sem a cava da pedreira; os lotes da cidade do clã ficam no relevo.");
                _semACavaAvisado = true;
                return false;
            }
            h = DegrauDoLote(cava, l, out float pior);
            // os 4 cantos têm de cair no mesmo degrau (senão o lote atravessa a parede de 4 m)
            if (pior > FolgaDoDegrauDoLote)
                Debug.LogError($"[Cidade] ERRO: o lote {l.nome} (semente 0x{l.semente:X}) atravessa um degrau da cava ({pior:0.00} m entre um canto e o meio).");
            return true;
        }

        // o pátio da cava (o Corte "Cava da pedreira" do lote 2; o PatioEm não serve: ele podia dar o "Degrau da cidade")
        bool CavaNoChao(out PatioDoLugar cava)
        {
            foreach (var p in _patios)
                if (p.Tipo == TipoDoPatioDoLugar.Corte && p.Nome == NomeDaCava)
                {
                    cava = p;
                    return true;
                }
            cava = default;
            return false;
        }

        // o alvo do corte no meio do lote e a maior diferença dele para o dos 4 cantos
        static float DegrauDoLote(in PatioDoLugar cava, LoteDoMapa l, out float pior)
        {
            float h = AlvoDoCorte(cava, cava.NoPatio(l.meio));
            pior = 0f;
            foreach (var c in l.Cantos()) pior = Mathf.Max(pior, Mathf.Abs(AlvoDoCorte(cava, cava.NoPatio(c)) - h));
            return h;
        }

        /// <summary>
        /// (a ação 191) O degrau da cava sob um lote da cidade do clã (o alvo do corte no meio dele) e a maior diferença dos 4
        /// cantos para ele; falso fora da cidade do clã ou sem a cava. Não loga.
        /// </summary>
        public bool DegrauDaCidade(LoteDoMapa l, out float degrau, out float pior)
        {
            degrau = pior = 0f;
            if (l == null || l.cidade != LugaresDaParteC.NomeDaCidadeDoCla || !CavaNoChao(out var cava)) return false;
            degrau = DegrauDoLote(cava, l, out pior);
            return true;
        }
    }
}
