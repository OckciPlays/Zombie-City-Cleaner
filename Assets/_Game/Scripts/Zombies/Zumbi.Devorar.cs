using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// Os Ocos da etapa 5 do plano do Mixamo (29/11/2026):
    ///  - <b>o alerta</b> ("Zombie Transition", Oco_Alerta): o Oco calmo (parado, vagando, procurando ou investigando) que passa
    ///    a perseguir um jogador a mais de 8 m endireita o tronco e se curva, na camada das ações, enquanto as pernas já vão
    ///    atrás (sem atrasar a perseguição);
    ///  - <b>devorar</b> (Oco_Descer_Morder e a mordida no chão): o Oco calmo, sem jogador a 12 m, com o corpo de um NPC a menos
    ///    de 6 m (o que ele mesmo matou, ou um que achou), vai até ele, desce e fica comendo (o estado
    ///    <see cref="Estado.Devorando"/>, que vai pela rede como os outros). Um jogador a 12 m, um barulho (o Investigar) ou o
    ///    chamado de outro Oco o acordam: ele levanta (1,1 s, parado) e vai. No máximo três num corpo.
    ///  - <b>já comendo</b> (29/11/2026, o Pedro: "no D0 agora, da para colocar alguns zumbis na posição de devorando alguns
    ///    npcs"): o Oco que nasce em cima de um corpo que não é NPC (os corpos da noite do colapso, só o desenho:
    ///    <see cref="ComerAqui"/>) já aparece comendo, sem a descida, e acorda do mesmo jeito.
    ///  - <b>a boca no corpo</b>: no "MorderNoChao", a cabeça fica à direita da frente (<see cref="CabecaAoComer"/>); ele para
    ///    e vira de modo que ela chegue ao corpo (<see cref="LugarDeComer"/>, <see cref="GiroParaComer"/>).
    /// Em cada máquina, a animação sai da troca do estado (<see cref="MudancasDoEstado"/>, do Animar): o "Pernas" em 10
    /// (descendo), 12 (comendo) e 11 (levantando) e o "Alerta" da camada das ações. Os estados no controlador são da
    /// MontagemDosZumbis.Mixamo; sem eles, nada muda. Só os Ocos (os especiais e os chefes têm os deles).
    /// </summary>
    public partial class Zumbi
    {
        static readonly int AlertaId = Animator.StringToHash("Alerta"),
            DescendoParaComerId = Animator.StringToHash("DescendoParaComer"), ComendoId = Animator.StringToHash("Comendo"),
            LevantandoDoChaoId = Animator.StringToHash("LevantandoDoChao");
        const int PernasDescendo = 10, PernasLevantandoDoChao = 11, PernasComendo = 12;
        /// <summary>
        /// Os pedaços do "Oco_Descer_Morder" (6,93 s, medido no Blender: Trabalho-Claude/mortes/medir_etapa5.py): a descida (de
        /// pé até de joelhos na mordida) e o levantar (de joelhos até de pé), este no ritmo <see cref="RitmoDoLevantarDoComer"/>.
        /// </summary>
        public const float DescerComerDe = 0.35f, DescerComerAte = 1.05f, LevantarDoComerDe = 4.2f, LevantarDoComerAte = 6.4f, RitmoDoLevantarDoComer = 2f;
        const float TempoDaDescida = DescerComerAte - DescerComerDe;
        const float TempoDoLevantar = (LevantarDoComerAte - LevantarDoComerDe) / RitmoDoLevantarDoComer;
        const float CorpoAte = 6f, AcordaCom = 12f, AlertaDe = 8f;
        const int NoMaximoNumCorpo = 3;
        /// <summary>A cabeça no "MorderNoChao" (medida no Oco_Original, 29/11/2026): 0,44 m à direita e 0,38 m à frente da raiz.</summary>
        public static readonly Vector3 CabecaAoComer = new Vector3(0.44f, 0f, 0.38f);
        static float AnguloDaCabeca => Mathf.Atan2(CabecaAoComer.x, CabecaAoComer.z) * Mathf.Rad2Deg;

        Estado _estadoVisto = Estado.Parado;
        float _devorarDesde = -99f, _levantandoAte = -99f, _proximaBuscaDeCorpo;
        bool _seguraLevantando;
        Sobrevivente _corpoComido;
        // (29/11/2026) o corpo que não é NPC (ComerAqui), para onde ele olha comendo, o raio que o acorda e o "já comendo"
        Vector3 _olharAoComer, _destinoDoComer;
        bool _comeOPonto, _jaComendo;
        float _acordaCom = AcordaCom;

        /// <summary>O giro (graus) da raiz para a boca chegar em <paramref name="corpo"/>, vindo de <paramref name="lado"/> (do corpo para fora), e onde fica a raiz.</summary>
        public static void LugarDeComer(Vector3 corpo, Vector3 lado, out Vector3 raiz, out float giro)
        {
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.0001f) lado = Vector3.back;
            lado.Normalize();
            giro = Mathf.Atan2(-lado.x, -lado.z) * Mathf.Rad2Deg - AnguloDaCabeca;
            raiz = corpo - Quaternion.Euler(0f, giro, 0f) * CabecaAoComer;
        }

        /// <summary>O giro (graus) de quem já está em <paramref name="de"/> para a boca ir na direção de <paramref name="corpo"/>.</summary>
        public static float GiroParaComer(Vector3 de, Vector3 corpo)
        {
            Vector3 d = corpo - de;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - AnguloDaCabeca;
        }

        // para onde olhar comendo (uns metros à frente, no giro de comer)
        static Vector3 OlharDeComer(Vector3 de, Vector3 corpo) => de + Quaternion.Euler(0f, GiroParaComer(de, corpo), 0f) * Vector3.forward * 3f;

        /// <summary>
        /// No anfitrião (29/11/2026, a noite do colapso): o Oco que acabou de nascer já está comendo <paramref name="corpo"/>
        /// (um corpo só de desenho), sem a descida, virado para a boca chegar nele; um jogador a <paramref name="acorda"/> m, um
        /// barulho ou o chamado de outro Oco o acordam, como os outros.
        /// </summary>
        public void ComerAqui(Vector3 corpo, float acorda)
        {
            if (tipo != TipoDeZumbi.Oco || Morto || Petrificado || _pernas >= 3) return;
            _corpoComido = null;
            _comeOPonto = true;
            _acordaCom = acorda;
            _jaComendo = true;
            if (NoNavMesh) agente.ResetPath();
            transform.rotation = Quaternion.Euler(0f, GiroParaComer(transform.position, corpo), 0f);
            _olharAoComer = OlharDeComer(transform.position, corpo);
            Atual = Estado.Devorando;
            OlharPara(_olharAoComer);
        }

        /// <summary>O Pernas do devorar (antes dos outros do Mixamo), ou -1.</summary>
        int PernasDoDevorar(int pernas)
        {
            if (tipo != TipoDeZumbi.Oco || pernas >= 3) return -1;
            if (Atual == Estado.Devorando && animador.HasState(0, ComendoId))
                return Time.time - _devorarDesde < TempoDaDescida ? PernasDescendo : PernasComendo;
            if (Time.time < _levantandoAte && animador.HasState(0, LevantandoDoChaoId)) return PernasLevantandoDoChao;
            return -1;
        }

        /// <summary>A cada quadro, em todas as máquinas (do Animar): o que a troca do estado mostra.</summary>
        void MudancasDoEstado()
        {
            var agora = Atual;
            if (agora == _estadoVisto) return;
            var antes = _estadoVisto;
            _estadoVisto = agora;
            if (tipo != TipoDeZumbi.Oco || Morto) return;
            if (agora == Estado.Devorando)
            {
                // (já comendo: o que nasceu em cima do corpo, ou o que esta máquina viu pela primeira vez assim)
                _devorarDesde = _jaComendo ? Time.time - TempoDaDescida : Time.time;
                if (_jaComendo && animador.isActiveAndEnabled && animador.HasState(0, ComendoId))
                {
                    AplicarPernasNoAnimador();
                    animador.Play(ComendoId, 0, Random.value);
                }
            }
            else if (antes == Estado.Devorando) _levantandoAte = Time.time + TempoDoLevantar;
            else if (agora == Estado.Perseguindo && (antes == Estado.Parado || antes == Estado.Vagando || antes == Estado.Procurando || antes == Estado.Investigando))
                Alertar();
            if (agora == Estado.Devorando || antes == Estado.Devorando) AplicarPernasNoAnimador();
            _jaComendo = false;
        }

        void Alertar()
        {
            if (!animador.isActiveAndEnabled || _pernas >= 3 || Petrificado || !animador.HasState(CamadaAcoes, AlertaId)) return;
            // de longe (perto, ele já vai para o golpe)
            float perto = float.MaxValue;
            foreach (var j in JogadorRede.Todos)
                if (j != null && j.IsSpawned) perto = Mathf.Min(perto, (j.transform.position - transform.position).sqrMagnitude);
            if (perto < AlertaDe * AlertaDe) return;
            animador.CrossFadeInFixedTime(AlertaId, 0.12f, CamadaAcoes);
        }

        /// <summary>No anfitrião, no Pensar do Oco: o devorar e o levantar dele. True: este pensar acabou aqui.</summary>
        bool PensarNoDevorar(float agora, AjustesDeZumbi a)
        {
            if (tipo != TipoDeZumbi.Oco || !NoNavMesh) return false;
            // levantando do corpo: parado até ficar de pé (depois vai para onde o acordaram)
            if (agora < _levantandoAte)
            {
                agente.isStopped = true;
                _seguraLevantando = true;
                return true;
            }
            if (_seguraLevantando)
            {
                _seguraLevantando = false;
                agente.isStopped = false;
            }
            if (Atual == Estado.Devorando)
            {
                if (!_comeOPonto && (_corpoComido == null || !_corpoComido.IsSpawned || !_corpoComido.Morto))
                {
                    _corpoComido = null;
                    Pausar(agora);
                    return true;
                }
                // um jogador a 12 m (o que nasceu comendo, o raio dele) o acorda (o barulho e o chamado dos outros, por fora: o
                // Investigar e o ComecarPerseguicao)
                var quem = JogadorPerto(_comeOPonto ? _acordaCom : AcordaCom);
                if (quem != null)
                {
                    _corpoComido = null;
                    _comeOPonto = false;
                    ComecarPerseguicao(quem, agora);
                    // (parado já agora: o levantar começa no próximo Animar, e ele escorregava uns centímetros até lá)
                    if (NoNavMesh) agente.isStopped = true;
                    _seguraLevantando = true;
                    return true;
                }
                OlharPara(_olharAoComer);
                return true;
            }
            _comeOPonto = false;   // (acordado por fora)
            if (_corpoComido != null)
            {
                // indo até o corpo (vagando): chegou, desce; outra coisa o tirou do caminho, esquece
                if (Atual != Estado.Vagando || !_corpoComido.IsSpawned || !_corpoComido.Morto)
                {
                    _corpoComido = null;
                    return false;
                }
                Vector3 p = _corpoComido.PontoDoCorpo;
                Vector3 d = _destinoDoComer - transform.position;
                d.y = 0f;
                if (d.magnitude < 0.4f || Chegou())
                {
                    agente.ResetPath();
                    _olharAoComer = OlharDeComer(transform.position, p);
                    Atual = Estado.Devorando;
                    OlharPara(_olharAoComer);
                    return true;
                }
                return false;   // (anda e ainda percebe quem chegar)
            }
            // calmo, sem jogador perto: um corpo de NPC a menos de 6 m?
            if ((Atual == Estado.Parado || Atual == Estado.Vagando || Atual == Estado.Procurando) && agora >= _proximaBuscaDeCorpo
                && _pernas < 3 && !Petrificado && !_semComando)
            {
                _proximaBuscaDeCorpo = agora + 1f + Random.value * 0.5f;
                if (JogadorPerto(AcordaCom) != null) return false;
                var corpo = CorpoPerto(CorpoAte);
                if (corpo == null) return false;
                Vector3 p = corpo.PontoDoCorpo;
                Vector3 lado = transform.position - p;
                lado.y = 0f;
                if (lado.sqrMagnitude < 0.01f) lado = -transform.forward;
                // (29/11/2026) a raiz onde a boca chega no corpo (a cabeça fica à direita da frente)
                LugarDeComer(p, lado, out var ali, out _);
                if (!NavMesh.SamplePosition(ali, out var hit, 1.2f, NavMesh.AllAreas)) return false;
                _corpoComido = corpo;
                _destinoDoComer = hit.position;
                Ir(hit.position, a.velocidadeVagando * FatorAndando, 0.1f);
                Atual = Estado.Vagando;
                return true;
            }
            return false;
        }

        /// <summary>O jogador vivo mais perto, até <paramref name="raio"/> m (os NPCs não acordam quem come).</summary>
        IAlvoDeZumbi JogadorPerto(float raio)
        {
            IAlvoDeZumbi melhor = null;
            float menor = raio * raio;
            for (int i = 0; i < _m.QuantosAlvos; i++)
            {
                ref readonly var p = ref _m.AlvoNo(i);
                if (!(p.quem is JogadorRede) || !p.quem.AlvoValido) continue;
                float d = (p.pes - transform.position).sqrMagnitude;
                if (d < menor)
                {
                    menor = d;
                    melhor = p.quem;
                }
            }
            return melhor;
        }

        /// <summary>O corpo de NPC mais perto, até <paramref name="raio"/> m, fora dos acampamentos e com lugar (até três Ocos).</summary>
        Sobrevivente CorpoPerto(float raio)
        {
            Sobrevivente melhor = null;
            float menor = raio * raio;
            foreach (var s in Sobrevivente.Todos)
            {
                if (s == null || !s.IsSpawned || !s.Morto) continue;
                Vector3 p = s.PontoDoCorpo;
                float d = (p - transform.position).sqrMagnitude;
                if (d >= menor || Mathf.Abs(p.y - transform.position.y) > 1.5f || ZombieManager.NaZonaSegura(p)) continue;
                int comendo = 0;
                foreach (var z in _m.Ativos)
                    if (z != null && z != this && z._corpoComido == s) comendo++;
                if (comendo >= NoMaximoNumCorpo) continue;
                menor = d;
                melhor = s;
            }
            return melhor;
        }
    }
}
