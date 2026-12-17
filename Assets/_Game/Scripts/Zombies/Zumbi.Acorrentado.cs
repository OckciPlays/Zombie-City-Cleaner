using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.3) O preso acorrentado: o chefe da arena (o Alongado) na
    /// corrente de 6 m da estaca do meio do fundo do fosso. O agente fica desligado (o Prender de sempre); ele anda pelo
    /// transform, a 1,2 m/s, até o ponto do círculo de 6 m mais perto de quem ele vê a até 20 m (o alvo do chefe: o jogador, o
    /// gladiador), com a altura pelo NavMesh (2 m) ou, sem ele, a da estaca; vira para o alvo; escolhe os golpes do chefe (o
    /// Alongado: o varrer a 7,5 m e o agarrão longo; a borda, 7 m acima, fica fora pela altura), que o ChefeNoQuadro de sempre
    /// roda; ruge a cada 15–30 s com alguém a 25 m. Só a corrente o solta (<see cref="SoltaACorrente"/>): um jogador no fundo do
    /// fosso, 25% da vida em dano de jogador, ou o F1 (a ação 202); o dano e o barulho não. Os ganchos ficam no Zumbi.ParteC.cs
    /// (o PensarPreso, o GirarOPreso, o OuvirOPreso, o SoltarSePreso, o ZerarDoLugar) e no Zumbi.Chefes.cs (o LevarTiroNoChefe).
    /// </summary>
    public partial class Zumbi
    {
        /// <summary>O modo do preso acorrentado (o chefe da arena).</summary>
        public const byte Acorrentado = 4;
        /// <summary>O motivo que solta o acorrentado (o SoltarSePreso recusa os outros).</summary>
        public const string SoltaACorrente = "corrente";

        /// <summary>A estaca (no mundo, no chão do fundo): o meio do círculo da corrente. Posta pelo ZombieManager.Arena.</summary>
        internal Vector3 EstacaDoAcorrentado;
        internal bool TemEstaca;
        /// <summary>Por que a corrente arrebentou (o log e o F1): "jogador no fosso", "dano", "ação 202".</summary>
        internal string PorQueArrebentou;

        const float VeNaCorrenteAte = 20f, RugeComAlguemAte = 25f, JogadorNoFundoAte = 3f, NaCorrenteFolga = 0.3f;
        Vector3 _destinoNaCorrente;
        bool _andandoNaCorrente;
        float _proximoRugido = -1f, _danoDoJogadorNaCorrente;

        // no ZerarDoLugar (o pool)
        void ZerarACorrente()
        {
            TemEstaca = false;
            EstacaDoAcorrentado = Vector3.zero;
            PorQueArrebentou = null;
            _andandoNaCorrente = false;
            _proximoRugido = -1f;
            _danoDoJogadorNaCorrente = 0f;
        }

        /// <summary>No anfitrião: a corrente arrebenta agora (o F1 e o evento). Nada se ele não está acorrentado.</summary>
        internal void ArrebentarACorrente(string porque)
        {
            // (uma vez: o soltar pode esperar o NavMesh uns segundos, e o PensarPreso o refaz com o mesmo motivo)
            if (!Preso || Morto || Copia || ModoPreso != Acorrentado || PorQueArrebentou != null) return;
            PorQueArrebentou = porque;
            Debug.Log($"[Arena] a corrente arrebentou ({porque}).");
            SoltarSePreso(SoltaACorrente);
            ArenaDaPedreira.AoArrebentarACorrente(this, porque);   // (o correnteSolta, a legenda e o evento ao Fim; PedreiraDoMundo.Arena.cs)
        }

        // o PensarPreso do acorrentado (no anfitrião, no lugar da decisão do preso de sempre)
        void PensarAcorrentado(float agora)
        {
            if (PorQueArrebentou != null) return;   // (arrebentou: o soltar espera o NavMesh, o PensarPreso tenta de novo)
            if (!TemEstaca)
            {
                EstacaDoAcorrentado = _pontoDoPreso;
                TemEstaca = true;
            }
            Vector3 estaca = EstacaDoAcorrentado;
            float raio = RegrasDoLote3.CorrenteDoChefe - NaCorrenteFolga;
            // um jogador no fundo do fosso (perto da altura da estaca, dentro do raio do fundo): a corrente arrebenta
            bool alguemPerto = false;
            for (int i = 0; i < _m.QuantosAlvos; i++)
            {
                ref readonly var p = ref _m.AlvoNo(i);
                if (p.quem == null || !p.quem.AlvoValido) continue;
                Vector3 d = p.pes - estaca;
                float plano = new Vector2(d.x, d.z).magnitude;
                if (p.quem is JogadorRede && Mathf.Abs(d.y) < JogadorNoFundoAte && plano <= KitDaPedreira.Arena.RaioDoFundo)
                {
                    ArrebentarACorrente("jogador no fosso");
                    return;
                }
                if (Vector3.Distance(p.pes, transform.position) <= RugeComAlguemAte) alguemPerto = true;
            }
            if (!EhChefe)
            {
                // (um Oco acorrentado: só olha, sem andar)
                _andandoNaCorrente = false;
                return;
            }
            var c = C;
            if (AcaoAtual != AcaoDoChefe.Nenhuma)
            {
                Atual = Estado.Atacando;
                _engajadoAte = agora + 10f;
                _andandoNaCorrente = false;
                return;
            }
            if (agora >= _proximoAlvo)
            {
                _proximoAlvo = agora + 0.4f;
                EscolherAlvoDoChefe(agora, c);
            }
            _andandoNaCorrente = false;
            _presoOlha = false;
            if (AlvoDoChefeValido)
            {
                Vector3 pos = _alvoDoChefe.transform.position;
                Vector3 delta = pos - transform.position;
                float d = new Vector2(delta.x, delta.z).magnitude;
                if (d <= VeNaCorrenteAte)
                {
                    _engajadoAte = agora + 10f;
                    _presoOlha = true;
                    _presoOlhaPara = pos;
                    // o golpe primeiro (o varrer de perto, o agarrão de longe); sem golpe, anda na corrente até o ponto do círculo
                    // mais perto dele
                    if (agora >= _proximaAcao && EscolherAcaoDoChefe(agora, d, delta.y, c)) return;
                    Vector3 rel = pos - estaca;
                    rel.y = 0f;
                    float ate = Mathf.Min(rel.magnitude, raio);
                    _destinoNaCorrente = rel.sqrMagnitude > 1e-4f ? estaca + rel.normalized * ate : transform.position;
                    Vector3 falta = _destinoNaCorrente - transform.position;
                    falta.y = 0f;
                    _andandoNaCorrente = falta.sqrMagnitude > 0.16f && d > 1.5f;
                    Atual = _andandoNaCorrente ? Estado.Perseguindo : Estado.Parado;
                }
            }
            // o rugido (o som de hoje; só no anfitrião, o SomDoChefe é local)
            if (_proximoRugido < 0f) _proximoRugido = agora + Random.Range(15f, 30f);
            else if (agora >= _proximoRugido)
            {
                _proximoRugido = agora + Random.Range(15f, 30f);
                if (alguemPerto) _m.SomDoChefe(this, "Brutamonte_Rugido", 0.9f, 70f);
            }
        }

        // a cada quadro (o GirarOPreso do acorrentado): anda na corrente pelo transform; parado, vira para o alvo
        void AndarAcorrentado(float dt)
        {
            if (AcaoAtual != AcaoDoChefe.Nenhuma)
            {
                Velocidade = 0f;
                return;   // (o ChefeNoQuadro vira e roda o golpe)
            }
            if (!_andandoNaCorrente)
            {
                Velocidade = 0f;
                // (o chefe já vira para o alvo no ChefeNoQuadro; o Oco acorrentado vira devagar, como o preso)
                if (!EhChefe && _presoOlha)
                {
                    Vector3 dir = _presoOlhaPara - transform.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), GiroDoPresoPorSegundo * dt);
                }
                return;
            }
            Vector3 estaca = TemEstaca ? EstacaDoAcorrentado : _pontoDoPreso;
            float raio = RegrasDoLote3.CorrenteDoChefe - NaCorrenteFolga;
            Vector3 p = transform.position;
            Vector3 falta = _destinoNaCorrente - p;
            falta.y = 0f;
            float passo = RegrasDoLote3.PassoDoAcorrentado * dt;
            if (falta.magnitude <= passo)
            {
                p.x = _destinoNaCorrente.x;
                p.z = _destinoNaCorrente.z;
                _andandoNaCorrente = false;
            }
            else p += falta.normalized * passo;
            // nunca além da corrente
            Vector3 rel = p - estaca;
            rel.y = 0f;
            if (rel.magnitude > raio)
            {
                rel = rel.normalized * raio;
                p.x = estaca.x + rel.x;
                p.z = estaca.z + rel.z;
            }
            // a altura: o NavMesh perto (sem subir na lona) ou a da estaca
            p.y = NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - estaca.y) < 1.5f ? hit.position.y : estaca.y;
            transform.position = p;
            Velocidade = RegrasDoLote3.PassoDoAcorrentado;
        }

        // o dano no chefe (o LevarTiroNoChefe, Zumbi.Chefes.cs): 25% da vida em dano de jogador arrebenta a corrente
        void CorrenteNoDano(float tirado, IAlvoDeZumbi autor)
        {
            if (!Preso || Morto || ModoPreso != Acorrentado || !(autor is JogadorRede)) return;
            _danoDoJogadorNaCorrente += tirado;
            if (_danoDoJogadorNaCorrente >= RegrasDoLote3.CorrenteArrebentaComDano * VidaDoCorpo)
                ArrebentarACorrente($"{RegrasDoLote3.CorrenteArrebentaComDano * 100f:0}% da vida em dano de jogador");
        }
    }
}
