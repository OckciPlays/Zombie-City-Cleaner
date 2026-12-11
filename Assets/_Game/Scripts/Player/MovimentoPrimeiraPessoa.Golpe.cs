using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// As travas do golpe do machado (06/12/2026, Docs/30; D:\teste blender\Machado_3P\INTEGRACAO.md §3): no Lateral e no Vertical
    /// o jogador fica parado e sem girar até o quadro 19; no Diagonal parado, sem andar até o acerto. Por tempo (nunca ficam
    /// presas se o golpe parar no meio) e separadas do <see cref="FiltroDoPasso"/> e do <see cref="CorpoParado"/> (o machado
    /// preso, a proteção e o sentar usam esses). E o ajuste de até 15 cm até a madeira nos quadros 0 a 8, somado ao passo
    /// (respeita as colisões; o NetworkTransform leva aos outros).
    /// </summary>
    public partial class MovimentoPrimeiraPessoa
    {
        float _semAndarAte = -1f, _semGirarAte = -1f, _ajusteAte = -1f;
        Vector3 _ajusteResta;

        /// <summary>Trava o andar e o giro do corpo por tantos segundos a partir de agora (0: não trava aquele).</summary>
        public void TravarNoGolpe(float semAndar, float semGirar)
        {
            float agora = Time.time;
            if (semAndar > 0f) _semAndarAte = Mathf.Max(_semAndarAte, agora + semAndar);
            if (semGirar > 0f) _semGirarAte = Mathf.Max(_semGirarAte, agora + semGirar);
        }

        /// <summary>Anda 'delta' (no chão) aos poucos em 'duracao' segundos, junto com o passo.</summary>
        public void AjustarNoGolpe(Vector3 delta, float duracao)
        {
            delta.y = 0f;
            _ajusteResta = delta;
            _ajusteAte = Time.time + Mathf.Max(0.05f, duracao);
        }

        // (08/12/2026, a v2 do machado) o giro do corpo até a madeira na preparação (o que falta, até quando) e o quanto a
        // cabeça ainda está desgirada por ele (volta devagar quando a trava do giro acaba)
        float _giroResta, _giroAte = -1f, _giroDoGolpe;

        /// <summary>
        /// (08/12/2026, a v2 do machado: o Lateral e o Vertical acertam na frente, e a mira de 3ª pessoa cai à direita) Gira o
        /// corpo 'graus' (em volta do y, positivo para a direita) aos poucos em 'duracao' segundos. A câmera não gira: a cabeça
        /// gira ao contrário (o mesmo do sentar). Quando a trava do giro do golpe acaba, o corpo volta devagar para onde a
        /// câmera olha. Use junto com o <see cref="TravarNoGolpe"/> (sem a trava, ele volta logo).
        /// </summary>
        public void GirarNoGolpe(float graus, float duracao)
        {
            if (!float.IsFinite(graus)) return;
            _giroResta = graus;
            _giroAte = Time.time + Mathf.Max(0.05f, duracao);
        }

        // o passo do giro do golpe neste quadro (graus)
        float PassoDoGiro(float dt)
        {
            if (Mathf.Abs(_giroResta) < 1e-3f)
            {
                _giroResta = 0f;
                return 0f;
            }
            float falta = _giroAte - Time.time;
            // (o que sobrou de um golpe interrompido não gira depois)
            if (falta < -0.2f)
            {
                _giroResta = 0f;
                return 0f;
            }
            if (falta <= dt)
            {
                float tudo = _giroResta;
                _giroResta = 0f;
                return tudo;
            }
            float passo = _giroResta * (dt / falta);
            _giroResta -= passo;
            return passo;
        }

        // (a revisão) o giro do golpe fica entre 0 e o giro da cabeça: o que o mouse já desfez sai dele (senão, no fim da trava,
        // o corpo pulava para o outro lado antes de voltar)
        void PrenderOGiroDoGolpe()
        {
            _giroDoGolpe = _giroDoGolpe * _giroDaCabeca > 0f
                ? Mathf.Sign(_giroDoGolpe) * Mathf.Min(Mathf.Abs(_giroDoGolpe), Mathf.Abs(_giroDaCabeca)) : 0f;
        }

        // a volta da cabeça desgirada pelo golpe, neste quadro (graus; em ~0,25 s, e o fim de uma vez)
        float VoltaDoGiro(float dt)
        {
            float volta = _giroDoGolpe * (1f - Mathf.Exp(-12f * dt));
            return Mathf.Abs(_giroDoGolpe - volta) < 0.5f ? _giroDoGolpe : volta;
        }

        bool SemAndarNoGolpe => Time.time < _semAndarAte;
        bool SemGirarNoGolpe => Time.time < _semGirarAte;

        Vector3 PassoDoAjuste(float dt)
        {
            if (_ajusteResta.sqrMagnitude < 1e-8f) return Vector3.zero;
            float falta = _ajusteAte - Time.time;
            // (o que sobrou de um golpe interrompido, o carro ou a água, não anda depois)
            if (falta < -0.2f)
            {
                _ajusteResta = Vector3.zero;
                return Vector3.zero;
            }
            if (falta <= dt)
            {
                var tudo = _ajusteResta;
                _ajusteResta = Vector3.zero;
                return tudo;
            }
            var passo = _ajusteResta * (dt / falta);
            _ajusteResta -= passo;
            return passo;
        }
    }
}
