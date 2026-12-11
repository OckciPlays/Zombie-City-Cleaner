using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A escolha do golpe do machado em 3ª pessoa (06/12/2026, Docs/30, a etapa 5; D:\teste blender\Machado_3P\INTEGRACAO.md §3):
    /// pela mira, no clique, antes de anunciar. A tora deitada no chão na mira: o Vertical; uma árvore em pé na mira: o Lateral;
    /// o resto (zumbis, nada, parede): o Diagonal. "Na mira" é até onde o golpe alcança, com uma folga
    /// (<see cref="MargemDaEscolha"/>): mais longe, o Lateral ou o Vertical bateriam no ar. Andando, no carro ou na água, o
    /// Diagonal só do peito para cima. Nos golpes da madeira, o jogador para, e anda até 15 cm para a casca ficar onde o fio
    /// crava (<see cref="FioDoMachado"/>); (08/12/2026, a v2) antes, gira o corpo até a madeira, que o Lateral e o Vertical
    /// novos acertam na frente.
    /// </summary>
    public partial class ArmaJogador
    {
        /// <summary>O golpe do machado em curso (JogadorRede.GolpeLateral, Vertical ou Diagonal; 0: o de antes).</summary>
        byte _golpeDoMachado;
        /// <summary>A folga além do alcance do golpe, para escolher a madeira (m).</summary>
        const float MargemDaEscolha = 0.4f;
        /// <summary>A tora mais alta do que isso, acima dos pés, não é "no chão": o Diagonal (m).</summary>
        const float ToraNoChao = 0.75f;
        readonly RaycastHit[] _naEscolha = new RaycastHit[16];
        // (06/12/2026, a rodada 7 das árvores do teste) a madeira que a escolha viu e onde: o ajuste leva o corpo até 15 cm para
        // a frente, e a linha da mira (que não se mexe) pode passar por cima da tora no acerto; sem nada na frente, o golpe
        // bate nela (Golpear)
        Collider _madeiraDaEscolha;
        Vector3 _pontoDaEscolha;

        /// <summary>Começa o golpe novo do machado (devolve false sem os clipes novos: o soco de sempre).</summary>
        bool ComecarOGolpeDoMachado(DadosDaBranca b)
        {
            _golpeDoMachado = 0;
            _madeiraDaEscolha = null;
            if (NaMao != Item.Machado || rede == null || b == null || !rede.TemOsGolpesDoMachado) return false;
            byte golpe = EscolherGolpeDoMachado(b, out var ajuste, out float giro);
            _golpeDoMachado = golpe;
            rede.AnunciarMachadada(golpe, MiraDoGolpe());
            if (movimento == null || (golpe & JogadorRede.GolpeAndando) != 0) return true;
            int tipo = golpe & 0x7F;
            if (tipo == JogadorRede.GolpeLateral || tipo == JogadorRede.GolpeVertical)
            {
                movimento.TravarNoGolpe(FioDoMachado.FimDaTravaNaMadeira, FioDoMachado.FimDaTravaNaMadeira);
                movimento.AjustarNoGolpe(ajuste, FioDoMachado.FimDaPreparacao);
                // (08/12/2026, a v2: o Lateral e o Vertical acertam na frente, e a mira cai à direita) o corpo gira até a madeira
                if (giro != 0f) movimento.GirarNoGolpe(giro, FioDoMachado.FimDaPreparacao);
            }
            else movimento.TravarNoGolpe(FioDoMachado.FimDaTravaNoDiagonal, 0f);
            return true;
        }

        byte EscolherGolpeDoMachado(DadosDaBranca b, out Vector3 ajuste, out float giro)
        {
            ajuste = Vector3.zero;
            giro = 0f;
            _madeiraDaEscolha = null;
            const byte Andando = JogadorRede.GolpeDiagonal | JogadorRede.GolpeAndando;
            if (MeuVeiculo != null || NaAgua) return Andando;
            bool andando = _corpo != null && new Vector2(_corpo.velocity.x, _corpo.velocity.z).sqrMagnitude > 0.6f * 0.6f;
            var cam = rede.Olho;
            if (cam == null) return andando ? Andando : JogadorRede.GolpeDiagonal;
            Vector3 origem = OrigemDaMira(cam);
            int n = Physics.SphereCastNonAlloc(origem, b.raio, cam.forward, _naEscolha, b.alcance + MargemDaEscolha, MascaraDoTiro, QueryTriggerInteraction.Ignore);
            System.Array.Sort(_naEscolha, 0, n, PorDistancia);
            for (int i = 0; i < n; i++)
            {
                var hit = _naEscolha[i];
                var c = hit.collider;
                if (c == null || c == _corpo) continue;
                Vector3 ponto = hit.distance <= 0f ? c.ClosestPoint(origem) : hit.point;
                var deitado = c.GetComponent<TroncoDeitado>();
                if (deitado != null)
                {
                    if (ponto.y - transform.position.y > ToraNoChao) break;   // (ainda alta: o Diagonal)
                    if (EixoDaTora(c, out var a, out var d)) ajuste = FioDoMachado.AjusteNaTora(transform, a, d, ponto, out giro);
                    _madeiraDaEscolha = c;
                    _pontoDaEscolha = ponto;
                    return JogadorRede.GolpeVertical;
                }
                if (TroncoEmPe(c, ponto, out var pe, out float raio))
                {
                    ajuste = FioDoMachado.AjusteNoLateral(transform, pe, raio, out giro);
                    _madeiraDaEscolha = c;
                    _pontoDaEscolha = ponto;
                    return JogadorRede.GolpeLateral;
                }
                break;   // o primeiro que não é madeira (um zumbi, a parede): o Diagonal
            }
            return andando ? Andando : JogadorRede.GolpeDiagonal;
        }

        // a árvore em pé (a mesma consulta do GolpeNaArvore): o pé e o raio da casca na altura do fio do Lateral
        bool TroncoEmPe(Collider c, Vector3 ponto, out Vector3 pe, out float raio)
        {
            raio = 0.15f;
            pe = default;
            long chave;
            var lakewood = LakewoodNaCena.DasArvores;
            var mundo = MundoDaPartida.Instancia;
            if (mundo == null && lakewood != null && MundoDeLakewood.DasArvores != null)
            {
                if (!lakewood.TroncoEm(c, ponto, out chave, out pe)) return false;
                if (ArvoresDoMundo.Planta(chave, out var planta))
                {
                    float naAltura = transform.position.y + FioDoMachado.AlturaNaArvore - pe.y;
                    pe += lakewood.CentroDaCasca(planta, naAltura);   // (10/12/2026: o centro do tronco nessa altura, sem mudar o y)
                    float r = lakewood.RaioDaCasca(planta, naAltura, FioDoMachado.Angulo(pe, transform.position) * Mathf.Deg2Rad);
                    if (r <= 0.01f || r > ArvoresDoMundo.RaioDoTronco(planta) * 1.5f) r = ArvoresDoMundo.RaioDoTronco(planta) * 0.8f;   // (10/12/2026: a trava)
                    if (r > 0.01f) raio = r;
                }
                return true;
            }
            var floresta = FlorestaDoMundo.Instancia;
            return floresta != null && mundo != null && floresta.TroncoEm(c, ponto, out chave, out pe);
        }

        // o eixo da tora deitada, no mundo (a cápsula dela: LakewoodNaCena.Troncos.cs)
        static bool EixoDaTora(Collider c, out Vector3 a, out Vector3 b)
        {
            a = b = default;
            if (!(c is CapsuleCollider cap)) return false;
            var t = cap.transform;
            Vector3 eixo = cap.direction == 0 ? Vector3.right : cap.direction == 1 ? Vector3.up : Vector3.forward;
            float meio = Mathf.Max(0f, cap.height * 0.5f - cap.radius);
            a = t.TransformPoint(cap.center - eixo * meio);
            b = t.TransformPoint(cap.center + eixo * meio);
            return true;
        }
    }
}
