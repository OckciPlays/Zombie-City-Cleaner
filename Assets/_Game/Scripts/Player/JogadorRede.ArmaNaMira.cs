using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A arma de fogo do corpo apontada para a mira (06/12/2026, a pedido do Pedro: "mirar com a arma para os lados (o tiro vai na
    /// direção da mira, mas a arma não fica na direção da mira, fica em outro sentido)").
    /// <para>
    /// O corpo gira inteiro com a câmera, e o tiro sai da cabeça (<see cref="CameraTerceiraPessoa.Mira"/>), mas a arma fica nos
    /// braços, e eles vêm do peito: a camada "Braços" do Animator mexe do osso chest para cima, e a de baixo (a locomoção) mexe a
    /// coluna embaixo dele. As animações do Mixamo de andar de lado e na diagonal torcem a coluna para o lado do passo, e o peito,
    /// os braços e a arma iam junto: andando de lado (A ou D) com a mira, o cano ficava ~50° fora dela; na diagonal, ~25°; a pistola
    /// de costas, ~26° (medido no Play: Trabalho-Claude/arma_na_mira/antes). E, olhando para cima ou para baixo, o peito só dobra
    /// metade do olhar (o LateUpdate): a 40° para cima, a arma subia só uns 20°.
    /// </para>
    /// <para>
    /// Agora, depois da animação, do olhar e da proteção, o peito gira o que falta para o cano apontar para o ponto mirado, com
    /// a arma de fogo na mão, mirando (o direito) ou logo depois de um tiro; a cabeça fica onde estava. Fora disso (a arma baixa,
    /// a recarga, o carro, caído, sentado no chão, o pneu), nada muda. Em todas as máquinas: o dono, pelo ponto que a mira da
    /// terceira pessoa pega; os outros, pelo olhar que chega pela rede (o Pitch e o giro do corpo).
    /// </para>
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>O quanto o peito gira, no máximo, para pôr a arma na mira (graus).</summary>
        const float ArmaNaMiraMaxima = 75f;
        /// <summary>O tempo de entrar e de sair da correção (s).</summary>
        const float ArmaNaMiraTempo = 0.12f;
        /// <summary>Depois de um tiro sem mirar (do quadril), a arma fica na mira por este tempo (s).</summary>
        const float ArmaNaMiraDepoisDoTiro = 0.5f;
        /// <summary>O ponto mirado nunca mais perto que isto do olho (m): de perto, a arma dobraria demais para convergir.</summary>
        const float ArmaNaMiraPerto = 2.5f;
        /// <summary>Para os outros (sem saber até onde a mira vai): o ponto a esta distância do olho, na direção do olhar.</summary>
        const float ArmaNaMiraLonge = 25f;

        static readonly int RecarregarId = Animator.StringToHash("Recarregar");
        static readonly int CorrerComArmaId = Animator.StringToHash("Correr_Arma");

        float _armaNaMira;
        Transform _bocaDaSaida;
        RuntimeAnimatorController _controladorDosBracos;
        int _camadaDosBracos = -1;

        /// <summary>Para os testes: o quanto a correção está valendo agora (0 a 1).</summary>
        public float ArmaNaMiraAgora => _armaNaMira;

        // no LateUpdate, por último: o peito gira até o cano (o -Y da boca da arma do corpo, medido nas 5 armas) apontar para o ponto
        // mirado. Duas passadas (girando o peito, a boca anda um pouco), e o peso entra aos poucos
        void ArmaNaMira()
        {
            bool querer = QuerArmaNaMira(out var boca);
            _armaNaMira = Mathf.MoveTowards(_armaNaMira, querer ? 1f : 0f, Time.deltaTime / ArmaNaMiraTempo);
            // a arma guardada ou trocada no meio da saída: a última boca (presa à mão, mesmo escondida) termina a saída aos poucos
            if (boca == null && !querer && _armaNaMira > 0.001f && !CortarArmaNaMira()) boca = _bocaDaSaida;
            if (_armaNaMira <= 0.001f) _bocaDaSaida = null;
            if (boca == null) { if (!querer) _armaNaMira = 0f; return; }
            // (08/12/2026) o repouso do rifle do Pedro abaixa a arma de propósito: o peito não a traz para a mira enquanto ele
            // vale (depois de um tiro do quadril, a arma volta ao repouso sem o tronco torcer para segurá-la na mira)
            // (08/12/2026, o Pedro: "atirei sem mirar com a smg de sucata, o personagem fez uma animação de ir para trás com o
            // tórax e a cabeça") O mesmo com todas as armas: as poses de quadril do Pedro (o Segurar) seguram o cano uns 25° para
            // baixo, e nos 0,5 s depois de um tiro sem mirar o peito inclinava para trás até pôr o cano baixo na mira (26° e a
            // cabeça 14 cm para trás nas duas submetralhadoras, 41° e 21 cm na pistola; medido em
            // Trabalho-Claude/mao_fechada/armas_novas/jogo10). Sem o direito, o peito corrige só o que o Atirar vale; voltando ao
            // Segurar, a arma desce para a pose de quadril e o tronco fica onde a animação o põe
            float segurar = Mirando.Value ? 0f : PesoDoSegurar();
            float peso = _armaNaMira * (1f - Mathf.Clamp01(Mathf.Max(_repousoDoRifle, segurar)));
            if (peso <= 0.001f || ossoPeito == null) return;
            Vector3 alvo = PontoDaArmaNaMira();
            Quaternion peitoAntes = ossoPeito.rotation;
            Quaternion cabeca = ossoCabeca != null ? ossoCabeca.rotation : Quaternion.identity;
            float total = 0f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 cano = -boca.up;
                Vector3 para = alvo - boca.position;
                if (para.sqrMagnitude < 0.04f) break;
                Quaternion falta = Quaternion.FromToRotation(cano, para.normalized);
                falta.ToAngleAxis(out float graus, out Vector3 eixo);
                if (graus > 180f) graus -= 360f;
                if (Mathf.Abs(graus) < 0.05f || float.IsNaN(eixo.x) || float.IsInfinity(eixo.x)) break;
                graus = Mathf.Clamp(graus, -ArmaNaMiraMaxima - total, ArmaNaMiraMaxima - total);
                total += graus;
                ossoPeito.rotation = Quaternion.AngleAxis(graus, eixo) * ossoPeito.rotation;
            }
            if (peso < 0.999f) ossoPeito.rotation = Quaternion.Slerp(peitoAntes, ossoPeito.rotation, peso);
            if (ossoCabeca != null) ossoCabeca.rotation = cabeca;   // (a cabeça olha para onde já olhava)
        }

        // (08/12/2026) a boca vem sempre que a arma está na mão, mesmo sem querer a correção: é com ela que a correção sai aos
        // poucos. Antes, sem querer, a boca vinha vazia e a saída nunca rodava: 0,5 s depois de um tiro do quadril (ou ao soltar
        // o direito) o peito voltava de uma vez, num quadro só (a arma pulava 9 cm e a mão esquerda 19 cm, medido no Play:
        // Trabalho-Claude/braco_andando/tiro_quadril)
        bool QuerArmaNaMira(out Transform boca)
        {
            boca = null;
            if (Inventario == null || bocasCorpo == null || _naMaoEscondida || animadorCorpo == null) return false;
            var item = Inventario.NaMao;
            if (!Itens.EhArma(item) || Inventario.CarregandoPneu) return false;
            int a = (int)Itens.Arma(item);
            if (a < 0 || a >= bocasCorpo.Length || bocasCorpo[a] == null || !bocasCorpo[a].gameObject.activeInHierarchy) return false;
            // no carro, sentado, morto ou caído o corpo inteiro muda de pose num quadro: a correção sai junto, de uma vez
            if (Passageiro != null && Passageiro.NoCarro) return false;
            if (SentadoNoChao.Value || Morto || (Vida != null && Vida.Caido.Value)) return false;
            boca = bocasCorpo[a];
            _bocaDaSaida = boca;
            if (!Mirando.Value && Time.time - UltimoAtaque > ArmaNaMiraDepoisDoTiro) return false;
            if (Recarregando() || NoCorrerComArma()) return false;
            return true;
        }

        // os casos em que a correção sai de uma vez (o corpo inteiro muda de pose no mesmo quadro)
        bool CortarArmaNaMira() => (Passageiro != null && Passageiro.NoCarro) || SentadoNoChao.Value || Morto
                                   || (Vida != null && Vida.Caido.Value) || _bocaDaSaida == null;

        // a camada dos braços está na recarga (a mão vai ao carregador: a arma não fica na mira)
        bool Recarregando()
        {
            if (!animadorCorpo.isActiveAndEnabled || animadorCorpo.runtimeAnimatorController == null) return false;
            if (_controladorDosBracos != animadorCorpo.runtimeAnimatorController)
            {
                _controladorDosBracos = animadorCorpo.runtimeAnimatorController;
                _camadaDosBracos = animadorCorpo.GetLayerIndex("Braços");
            }
            if (_camadaDosBracos < 0) return false;
            if (animadorCorpo.GetCurrentAnimatorStateInfo(_camadaDosBracos).shortNameHash == RecarregarId) return true;
            return animadorCorpo.IsInTransition(_camadaDosBracos)
                   && animadorCorpo.GetNextAnimatorStateInfo(_camadaDosBracos).shortNameHash == RecarregarId;
        }

        // (08/12/2026) a camada dos braços está na corrida com a submetralhadora (a arma em pé junto ao peito e a mão esquerda
        // solta: a pegada, a pose das armas e a arma na mira não se somam). Chamada sempre depois do Recarregando(), que acha
        // a camada dos braços do controlador de agora.
        bool NoCorrerComArma() => NaCorridaDosBracos(true);

        // (08/12/2026) a camada dos braços está no Correr_Arma (e, com 'entrando', também a caminho dele); acha a camada do
        // controlador de agora
        bool NaCorridaDosBracos(bool entrando)
        {
            Recarregando();
            if (!animadorCorpo.isActiveAndEnabled || animadorCorpo.runtimeAnimatorController == null
                || _controladorDosBracos != animadorCorpo.runtimeAnimatorController || _camadaDosBracos < 0) return false;
            if (animadorCorpo.GetCurrentAnimatorStateInfo(_camadaDosBracos).shortNameHash == CorrerComArmaId) return true;
            return entrando && animadorCorpo.IsInTransition(_camadaDosBracos)
                   && animadorCorpo.GetNextAnimatorStateInfo(_camadaDosBracos).shortNameHash == CorrerComArmaId;
        }

        // (08/12/2026) o gatilho do tiro no corpo: saindo da corrida com a submetralhadora (o Correr_Arma, sem transição no
        // meio), o "FireCorrendo" (Correr_Arma → Atirar em 0,12 s: a mão esquerda solta vem até a arma sem pular); de resto o
        // "Fire" (o AnyState → Atirar, de 0,04 s). Num controlador sem a corrida, sempre o "Fire"
        void GatilhoDoTiro()
        {
            if (_temCorrendoComArma && NaCorridaDosBracos(false))
            {
                if (!animadorCorpo.IsInTransition(_camadaDosBracos)) { animadorCorpo.SetTrigger(FireCorrendoId); return; }
                // já a caminho do Atirar pela transição de 0,12 s (a rajada): o "Fire" agora seria pego pelo AnyState, de
                // 0,04 s, e cortaria a vinda da mão; os tiros seguintes já saem de dentro do Atirar
                if (animadorCorpo.GetNextAnimatorStateInfo(_camadaDosBracos).shortNameHash == AtirarId) return;
            }
            animadorCorpo.SetTrigger(FireId);
        }

        // o ponto para onde a arma aponta: no dono, na terceira pessoa, o que a mira pega (o mesmo do tiro); nos outros, o olhar
        // que chega pela rede, a uma distância fixa
        Vector3 PontoDaArmaNaMira()
        {
            var terceira = IsOwner ? TerceiraPessoa : null;
            if (terceira != null && terceira.Ativa && terceira.Mira != null)
                return terceira.Mira.position + terceira.Mira.forward * Mathf.Max(ArmaNaMiraPerto, terceira.DistanciaDaMira);
            Vector3 olho = ossoCabeca != null ? ossoCabeca.position : transform.position + Vector3.up * 1.6f;
            Vector3 direcao = Quaternion.Euler(Pitch.Value, transform.eulerAngles.y, 0f) * Vector3.forward;
            return olho + direcao * ArmaNaMiraLonge;
        }
    }
}
