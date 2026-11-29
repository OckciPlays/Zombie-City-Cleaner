using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// O Brutamonte com as animações do mutante do Mixamo (29/11/2026, a etapa 2 do plano do Mixamo; os clipes gravados no
    /// esqueleto dele pela MontagemDosZumbis.Mixamo.cs, os tempos medidos no Blender: Trabalho-Claude/mixamo_bruto):
    ///  - <b>o rugido</b> ("Mutant Roaring"): travando e preparando, o começo dele (o peito abrindo) no lugar do parado, sem
    ///    mudar o tempo do preparo;
    ///  - <b>o giro de 90°</b> ("Mutant Right Turn 90" e o espelho dele, para a esquerda): com o ponto mais de 60° de lado, o
    ///    preparo é o giro (o trecho do clipe em que ele vira, no dobro do ritmo, nos 0,6 s do preparo), virando de verdade no
    ///    ritmo do clipe;
    ///  - <b>o salto</b> ("Mutant Jump Attack"): com o ponto de 5 a 12 m, metade das vezes (os ajustes), no lugar do avanço.
    ///    Ele agacha, voa em linha reta até o ponto (o clipe no lugar; o código anda o corpo, fora do NavMesh no ar; pousa
    ///    0,65 m antes, e as mãos batem no ponto) e cai com o golpe no chão mais forte da fúria (×1,35). Depois, cansado. Uma
    ///    parede ou um teto na altura do voo: o avanço;
    ///  - <b>o tapa</b> ("Mutant Swiping"): procurando ou cansado, quem encosta nele na frente (2,2 m) leva o tapa da mão
    ///    esquerda (o dano e o empurrão). Ele é cego, mas sente; depois, anda para onde sentiu;
    ///  - <b>os músculos</b> ("Mutant Flexing Muscles"): depois de um golpe que derrubou um jogador, ele se exibe 2 s, com o
    ///    olho aberto.
    /// Na rede, só a fase (4 bits, <see cref="FaseDoBruto"/>); cada máquina toca a animação e a batida do salto no chão pela
    /// fase e pelo tempo dela. Sem os estados no controlador (os zumbis montados antes), ele faz o de antes.
    /// </summary>
    public partial class Zumbi
    {
        static readonly int BrutoSaltoId = Animator.StringToHash("BrutoSalto"), BrutoTapaId = Animator.StringToHash("BrutoTapa"),
            BrutoRugirId = Animator.StringToHash("BrutoRugir"), BrutoMusculosId = Animator.StringToHash("BrutoMusculos"),
            BrutoVirar90Id = Animator.StringToHash("BrutoVirar90"), BrutoVirar90EId = Animator.StringToHash("BrutoVirar90E");

        // os tempos dos clipes (s, a 30 quadros por segundo; medidos no Blender, Trabalho-Claude/mixamo_bruto/medidas.json). Mudando
        // um clipe, meça de novo
        /// <summary>O salto: o clipe inteiro, quando os pés saem do chão, quando pousam e quando as mãos batem no chão.</summary>
        const float TempoDoSalto = 3.7f, SaltoDecola = 0.6f, SaltoPousa = 1.53f, SaltoBate = 1.7f;
        /// <summary>O tapa: o clipe inteiro e quando a mão esquerda passa na frente (a 21 m/s, a 0,7 m do corpo).</summary>
        const float TempoDoTapa = 2.67f, TapaAcerta = 1.3f;
        /// <summary>Os músculos: de onde o clipe começa (a pose forte, de 1,5 a 3,5 s) e quanto tempo ele se exibe.</summary>
        const float InicioDosMusculos = 1.5f, TempoDosMusculos = 2f;
        /// <summary>O giro de 90°: de onde o clipe começa (ele vira de 0,4 a 1,6 s) e o ritmo (no dobro, nos 0,6 s do preparo).</summary>
        const float InicioDoGiro = 0.4f, RitmoDoGiro = 2f;
        /// <summary>Com o ponto mais de lado que isto (graus), o preparo é o giro.</summary>
        const float GiroQueVira = 60f;
        /// <summary>A força da batida do salto no chão (a do terceiro golpe da fúria).</summary>
        const float ForcaDoSalto = 1.35f;
        /// <summary>Na batida do salto, as mãos ficam a isto na frente do corpo (m, medido no Blender, na escala dele): o pouso fica isto antes do ponto.</summary>
        const float MaosNaFrenteDoSalto = 0.65f;
        /// <summary>O raio do corpo no caminho do voo (m): um tronco ou um poste mais perto que isto da linha corta o salto.</summary>
        const float LarguraDoVoo = 0.6f;

        Vector3 _saltoDe, _saltoPara;
        bool _batidaDoSalto, _batidaDoSaltoMostrada, _tapaDado;
        float _giroDoPreparo, _proximoTapa;
        FaseDoBruto _depoisDosMusculos = FaseDoBruto.Cansado;
        IAlvoDeZumbi _tapaEm;
        // os jogadores acertados desde a última ação (para os músculos: algum caiu)
        readonly List<JogadorRede> _acertados = new List<JogadorRede>(4);

        void ZerarOMixamoDoBruto()
        {
            _batidaDoSalto = _batidaDoSaltoMostrada = _tapaDado = false;
            _tapaEm = null;
            _proximoTapa = 0f;
            _acertados.Clear();
            if (agente != null) agente.updatePosition = true;
        }

        /// <summary>O estado do mutante da fase (0: a fase não tem, ou o controlador não tem o estado).</summary>
        int EstadoDoMixamoDaFase(FaseDoBruto f)
        {
            int id = f switch
            {
                FaseDoBruto.Travando or FaseDoBruto.Preparando => BrutoRugirId,
                FaseDoBruto.GirandoD => BrutoVirar90Id,
                FaseDoBruto.GirandoE => BrutoVirar90EId,
                FaseDoBruto.Saltando => BrutoSaltoId,
                FaseDoBruto.Tapa => BrutoTapaId,
                FaseDoBruto.Musculos => BrutoMusculosId,
                _ => 0,
            };
            if (id == 0 || animador == null || animador.runtimeAnimatorController == null) return 0;
            if (!animador.isActiveAndEnabled) return id;   // (desligado: entra quando ligar, se tiver o estado: GarantirAcaoDoBruto)
            return animador.HasState(0, id) ? id : 0;
        }

        /// <summary>O ponto do clipe (s) em que a fase está (para entrar no meio dela: a cópia que chegou atrasada).</summary>
        float PontoDoMixamoNaFase(FaseDoBruto f, float naFase) => f switch
        {
            FaseDoBruto.Preparando => TempoDeTravar + naFase,
            FaseDoBruto.GirandoD or FaseDoBruto.GirandoE => InicioDoGiro + naFase * RitmoDoGiro,
            FaseDoBruto.Musculos => InicioDosMusculos + naFase,
            _ => naFase,
        };

        /// <summary>Em todas as máquinas, ao entrar na fase: a animação do mutante dela (e o som).</summary>
        void ComecarAFaseDoMixamo(FaseDoBruto nova, bool comEfeito)
        {
            switch (nova)
            {
                case FaseDoBruto.Travando:
                    Tocar(BrutoRugirId, 0.2f, 0f);   // (preparando, o mesmo rugido segue)
                    break;
                case FaseDoBruto.GirandoD:
                    Tocar(BrutoVirar90Id, 0.15f, InicioDoGiro);
                    break;
                case FaseDoBruto.GirandoE:
                    Tocar(BrutoVirar90EId, 0.15f, InicioDoGiro);
                    break;
                case FaseDoBruto.Saltando:
                    _batidaDoSalto = false;
                    _batidaDoSaltoMostrada = false;
                    Tocar(BrutoSaltoId, 0.12f, 0f);
                    if (comEfeito) _m?.RugidoDoBrutamonte(this, 0.9f);
                    break;
                case FaseDoBruto.Tapa:
                    _tapaDado = false;
                    Tocar(BrutoTapaId, 0.1f, 0f);
                    break;
                case FaseDoBruto.Musculos:
                    Tocar(BrutoMusculosId, 0.25f, InicioDosMusculos);
                    if (comEfeito) _m?.RugidoDoBrutamonte(this, 1.15f);
                    break;
            }
        }

        // ------------------------------------------------------------------ o preparo girando (no anfitrião)

        /// <summary>Depois de travar: o preparo de sempre, ou o giro de 90° com o ponto mais de 60° de lado.</summary>
        FaseDoBruto FaseDoPreparo(AjustesDoBrutamonte b)
        {
            Vector3 d = _pontoDoAvanco - transform.position;
            d.y = 0f;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            if (d.sqrMagnitude < 0.25f || frente.sqrMagnitude < 0.01f) return FaseDoBruto.Preparando;
            float angulo = Vector3.SignedAngle(frente, d, Vector3.up);
            if (Mathf.Abs(angulo) <= GiroQueVira) return FaseDoBruto.Preparando;
            var fase = angulo > 0f ? FaseDoBruto.GirandoD : FaseDoBruto.GirandoE;
            if (EstadoDoMixamoDaFase(fase) == 0) return FaseDoBruto.Preparando;
            _giroDoPreparo = Mathf.Abs(angulo) / Mathf.Max(0.2f, b.preparo);   // (vira o ângulo inteiro no tempo do preparo)
            return fase;
        }

        // ------------------------------------------------------------------ o salto (no anfitrião)

        /// <summary>No lugar do avanço: com o ponto de <c>saltoMinimo</c> a <c>saltoMaximo</c> m, na <c>chanceDoSalto</c>.</summary>
        bool TentarSaltar()
        {
            var b = A.brutamonte;
            Vector3 d = _pontoDoAvanco - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist < b.saltoMinimo || dist > b.saltoMaximo || Random.value >= b.chanceDoSalto) return false;
            return ComecarSalto(_pontoDoAvanco);
        }

        /// <summary>
        /// F1 > "Salto do Brutamonte" (no anfitrião): o salto agora em quem pediu (até <c>saltoMaximo</c> m na direção dele).
        /// False: não deu (brotando, sem o estado no controlador, uma parede no caminho).
        /// </summary>
        internal bool SaltarAgora(Vector3 alvo)
        {
            if (tipo != TipoDeZumbi.Brutamonte || Morto || FaseBruto == FaseDoBruto.Emergindo || FaseBruto == FaseDoBruto.Saltando) return false;
            var b = A.brutamonte;
            Vector3 d = alvo - transform.position;
            d.y = 0f;
            Vector3 rumo = d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
            return ComecarSalto(transform.position + rumo * Mathf.Clamp(d.magnitude, 2f, b.saltoMaximo));
        }

        bool ComecarSalto(Vector3 para)
        {
            if (!NoNavMesh || EstadoDoMixamoDaFase(FaseDoBruto.Saltando) == 0) return false;
            if (!NavMesh.SamplePosition(para, out var chao, 2f, agente.areaMask)) return false;
            Vector3 de = transform.position;
            // o pouso um pouco antes do ponto: as mãos batem no chão na frente do corpo, onde o alvo estava (sem isso, ele
            // caía em cima de quem ficou parado)
            Vector3 ida = chao.position - de;
            ida.y = 0f;
            if (ida.magnitude > MaosNaFrenteDoSalto + 1f
                && NavMesh.SamplePosition(chao.position - ida.normalized * MaosNaFrenteDoSalto, out var antes, 1f, agente.areaMask))
                chao = antes;
            // o caminho do voo: nada do cenário na altura do corpo (uma parede, um teto, um tronco: a largura dele, não um
            // fio); o carro e o muro baixo ele pula
            Vector3 cima = Vector3.up * 2.2f, voo = chao.position - de;
            if (voo.sqrMagnitude > 0.01f
                && Physics.SphereCast(de + cima, LarguraDoVoo, voo.normalized, out _, voo.magnitude, 1, QueryTriggerInteraction.Ignore))
                return false;
            _saltoDe = de;
            _saltoPara = chao.position;
            Vector3 rumo = _saltoPara - de;
            rumo.y = 0f;
            if (rumo.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(rumo);
            _engajadoAte = Time.time + 20f;
            MudarFaseBruto(FaseDoBruto.Saltando, true);
            PararAgente();
            return true;
        }

        /// <summary>
        /// A cada quadro do salto: agachado até decolar; no ar, o corpo vai do ponto de saída ao de chegada (fora do NavMesh:
        /// ele pula um carro); pousando, o agente volta ao chão; na batida das mãos, o golpe no chão; no fim, cansado.
        /// </summary>
        void Saltar(float naFase, AjustesDoBrutamonte b)
        {
            PararAgente();
            Velocidade = 0f;
            if (naFase < SaltoDecola) return;
            if (naFase < SaltoPousa)
            {
                if (agente.enabled && agente.updatePosition) agente.updatePosition = false;
                float t = Mathf.SmoothStep(0f, 1f, (naFase - SaltoDecola) / (SaltoPousa - SaltoDecola));
                transform.position = Vector3.Lerp(_saltoDe, _saltoPara, t);
                return;
            }
            if (agente != null && !agente.updatePosition)
            {
                transform.position = _saltoPara;
                AgenteDeVoltaAoChao();
            }
            if (!_batidaDoSalto && naFase >= SaltoBate)
            {
                _batidaDoSalto = true;
                GolpeNoChao(ForcaDoSalto, b);
                _m.BaqueDoBrutamonte(this);
            }
            if (naFase >= TempoDoSalto) DepoisDoGolpe(FaseDoBruto.Cansado);
        }

        /// <summary>O agente de volta, onde o corpo está (o voo do salto o deixa para trás; um carro pode tê-lo parado no ar).</summary>
        void AgenteDeVoltaAoChao()
        {
            if (agente == null || agente.updatePosition) return;
            if (agente.enabled && NavMesh.SamplePosition(transform.position, out var h, 3f, agente.areaMask)) agente.Warp(h.position);
            agente.updatePosition = true;
        }

        /// <summary>Em todas as máquinas, depois da animação: a poeira, o estrondo e o tremor da batida do salto no chão.</summary>
        void EfeitosDoMixamoDoBruto()
        {
            if (FaseBruto != FaseDoBruto.Saltando || _batidaDoSaltoMostrada) return;
            float naFase = Time.time - _faseBrutoDesde;
            if (naFase < SaltoBate) return;
            _batidaDoSaltoMostrada = true;
            if (naFase - SaltoBate < 0.3f) _m?.EfeitoDoGolpeNoChao(this, PontoDoGolpe(), ForcaDoSalto);
        }

        // ------------------------------------------------------------------ o tapa (no anfitrião)

        /// <summary>Procurando ou cansado: alguém encostou nele na frente. Cego, ele sente: o tapa.</summary>
        bool SentiuDePerto(float agora, AjustesDoBrutamonte b)
        {
            if (agora < _proximoTapa || agora < _distraidoAte || EstadoDoMixamoDaFase(FaseDoBruto.Tapa) == 0) return false;
            Vector3 frente = transform.forward;
            frente.y = 0f;
            float alcance2 = b.alcanceDoTapa * b.alcanceDoTapa;
            for (int i = 0; i < _m.QuantosAlvos; i++)
            {
                ref readonly var p = ref _m.AlvoNo(i);
                if (p.quem == null || !p.quem.AlvoValido) continue;
                Vector3 d = p.pes - transform.position;
                if (Mathf.Abs(d.y) > 1.6f) continue;
                Vector3 plano = new Vector3(d.x, 0f, d.z);
                if (plano.sqrMagnitude > alcance2) continue;
                if (plano.sqrMagnitude > 0.04f && frente.sqrMagnitude > 0.01f && Vector3.Angle(frente, plano) > 75f) continue;
                _tapaEm = p.quem;
                _engajadoAte = agora + 20f;
                MudarFaseBruto(FaseDoBruto.Tapa, true);
                PararAgente();
                return true;
            }
            return false;
        }

        /// <summary>A cada quadro do tapa: vira para quem sentiu; na passada da mão, o golpe e o empurrão; no fim, procura.</summary>
        void DarTapa(float naFase, float dt, AjustesDoBrutamonte b)
        {
            PararAgente();
            if (naFase < TapaAcerta && _tapaEm != null && _tapaEm.AlvoValido) VirarPara(_tapaEm.transform.position, 200f, dt);
            if (!_tapaDado && naFase >= TapaAcerta)
            {
                _tapaDado = true;
                Vector3 frente = transform.forward;
                frente.y = 0f;
                frente = frente.sqrMagnitude > 0.01f ? frente.normalized : Vector3.forward;
                float alcance = b.alcanceDoTapa + 0.6f;
                for (int i = 0; i < _m.QuantosAlvos; i++)
                {
                    ref readonly var p = ref _m.AlvoNo(i);
                    if (p.quem == null || !p.quem.AlvoValido) continue;
                    Vector3 d = p.pes - transform.position;
                    if (Mathf.Abs(d.y) > 1.6f) continue;
                    Vector3 plano = new Vector3(d.x, 0f, d.z);
                    if (plano.sqrMagnitude > alcance * alcance) continue;
                    if (plano.sqrMagnitude > 0.04f && Vector3.Angle(frente, plano) > 80f) continue;
                    var quem = p.quem;
                    GolpearEContar(quem, b.danoDoTapa, transform.position + Vector3.up);
                    // o empurrão: para longe dele e um pouco para cima (o jogador; os NPCs só levam o golpe)
                    if (quem is JogadorRede j && j.AlvoValido)
                        j.EmpurraoDoBicho((plano.sqrMagnitude > 0.04f ? plano.normalized : frente) * b.empurraoDoTapa + Vector3.up * 3f, 0.7f);
                }
                _m.BaqueDoBrutamonte(this);
            }
            if (naFase >= TempoDoTapa)
            {
                _proximoTapa = Time.time + 1.5f;
                if (_tapaEm != null && _tapaEm.AlvoValido)
                {
                    _ultimoVistoPeloOlho = _tapaEm.transform.position;
                    _temUltimoVisto = true;
                }
                _tapaEm = null;
                DepoisDoGolpe(FaseDoBruto.Procurando);
            }
        }

        // ------------------------------------------------------------------ os músculos (no anfitrião)

        /// <summary>Um golpe dele (o avanço, o golpe no chão, o tapa): o jogador acertado entra na conta dos músculos.</summary>
        void GolpearEContar(IAlvoDeZumbi quem, float dano, Vector3 de)
        {
            if (quem == null) return;
            if (quem is JogadorRede j && j.AlvoValido && !_acertados.Contains(j)) _acertados.Add(j);
            _m.Golpear(quem, dano, de);
        }

        /// <summary>No fim de uma ação: algum jogador acertado nela caiu? Os músculos (2 s) antes da fase seguinte.</summary>
        void DepoisDoGolpe(FaseDoBruto proxima)
        {
            bool derrubou = false;
            foreach (var j in _acertados)
                if (j != null && !j.AlvoValido) { derrubou = true; break; }
            _acertados.Clear();
            if (derrubou && EstadoDoMixamoDaFase(FaseDoBruto.Musculos) != 0)
            {
                _depoisDosMusculos = proxima;
                MudarFaseBruto(FaseDoBruto.Musculos, true);
                PararAgente();
                return;
            }
            MudarFaseBruto(proxima, true);
        }
    }
}
