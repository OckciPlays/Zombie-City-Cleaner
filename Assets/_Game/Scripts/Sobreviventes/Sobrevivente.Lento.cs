using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O cérebro lento e os ganchos dos outros módulos (11/12/2026, a Parte C, lote 2: o D6a; a seção 7.10 do projeto).
    /// <para>
    /// O cérebro lento (no anfitrião): quem está numa atividade (sentado, comendo, dormindo, consertando...) pensa a cada 0,3 a
    /// 0,5 s, e não a cada quadro. Pensa a cada quadro de novo com o grupo em combate, um zumbi a menos de 25 m visto há menos de
    /// 1 s (o Olhar), fugindo, partindo, sentado num carro ou sendo o Capitão ou o Gus; o tiro acorda na hora (o Ferir zera o
    /// prazo). O giro do corpo, a pose e a mira pulam junto (uns 3 vezes menos por segundo): aceitável parado (anotado, o M10).
    /// Os contadores de trabalho do refúgio não moram no Pensar (o RefugioDoMundo conta pelas horas do jogo), então o trabalho
    /// não atrasa (conferido; o A.15 mede).
    /// </para>
    /// <para>
    /// Os ganchos (os outros módulos implementam): o D7a diz se ele está numa cidadela (<see cref="EstaNaCidadela"/>, em todas as
    /// máquinas: o AtividadeNoAnimador roda em todas) e pensa por ele lá (<see cref="PensarNaCidadelaParcial"/>, no anfitrião;
    /// feito = false segue a corrente); o D7b trata o tiro do jogador num morador da cidadela amiga (<see cref="FerirNaCidadela"/>,
    /// no anfitrião; tratado = true não deixa a cidadela hostil).
    /// </para>
    /// <para>As ações 104 (os sentados do teste) e 106 (o contador do cérebro) do F1 também ficam aqui.</para>
    /// </summary>
    public partial class Sobrevivente
    {
        // ------------------------------------------------------------------ os ganchos (D7a, D7b)

        /// <summary>D7a: ele é de uma cidadela (em todas as máquinas; barato: o AtividadeNoAnimador chama a cada quadro).</summary>
        partial void EstaNaCidadela(ref bool sim);
        /// <summary>D7a, no anfitrião: o que ele faz na cidadela; feito = false segue a corrente do Pensar (o FicarNoPosto).</summary>
        partial void PensarNaCidadelaParcial(float agora, ref bool feito);
        /// <summary>D7b, no anfitrião: o tiro de um jogador num morador; tratado = true não deixa o acampamento hostil.</summary>
        partial void FerirNaCidadela(JogadorRede autor, bool morreu, ref bool tratado);

        /// <summary>Ele é de uma cidadela (o D7a diz; sem o D7a, nunca).</summary>
        public bool NaCidadela
        {
            get
            {
                bool s = false;
                EstaNaCidadela(ref s);
                return s;
            }
        }

        bool PensarNaCidadela(float agora)
        {
            bool f = false;
            PensarNaCidadelaParcial(agora, ref f);
            return f;
        }

        // ------------------------------------------------------------------ o cérebro lento (anfitrião)

        float _proximoPensarLento, _zumbiPertoEm = -99f;

        /// <summary>No anfitrião: os quadros em que um NPC chegou ao Pensar e os que ele pulou (a ação 106).</summary>
        internal static int QuadrosDoCerebro, PensouDevagar;
        /// <summary>A linha e o log do cérebro (a ação 106 liga e desliga).</summary>
        internal static bool ContadorDoCerebro;
        // a janela de 10 s do log: os quadros e os pulos dela, e o último resultado (para a linha do F1)
        static int _quadrosNaJanela, _devagarNaJanela, _npcsNaJanela;
        static float _fimDaJanela;
        internal static float PensaramPorSegundo, DevagarPorSegundo;

        static void ZerarOCerebro()
        {
            QuadrosDoCerebro = PensouDevagar = 0;
            _quadrosNaJanela = _devagarNaJanela = _npcsNaJanela = 0;
            _fimDaJanela = 0f;
            PensaramPorSegundo = DevagarPorSegundo = 0f;
            ContadorDoCerebro = false;
            _sentadosDoTeste.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOCerebroAoComecar() => ZerarOCerebro();

        /// <summary>(anfitrião, do Update, antes do Pensar) true = este quadro não pensa.</summary>
        bool PensarDevagar()
        {
            float agora = Time.time;
            QuadrosDoCerebro++;
            _quadrosNaJanela++;
            if (ContadorDoCerebro) JanelaDoCerebro(agora);
            if (Atividade == AtividadeDoNpc.Nada || NoBanco || _fugindo || Partindo || Imortal) return false;
            if (grupo != null && grupo.estado == EstadoDoGrupo.Combate) return false;
            if (_zumbiPertoEm > agora - 1f) return false;   // o último Olhar viu zumbi a menos de 25 m
            if (agora >= _proximoPensarLento)
            {
                _proximoPensarLento = agora + Random.Range(RegrasDoLote2.PensarLentoDe, RegrasDoLote2.PensarLentoAte);
                return false;
            }
            PensouDevagar++;
            _devagarNaJanela++;
            return true;
        }

        /// <summary>No anfitrião (a ação 106): liga ou desliga o contador; a janela de 10 s recomeça. Devolve se ficou ligado.</summary>
        internal static bool AlternarOContador()
        {
            ContadorDoCerebro = !ContadorDoCerebro;
            _fimDaJanela = 0f;
            _quadrosNaJanela = _devagarNaJanela = 0;
            PensaramPorSegundo = DevagarPorSegundo = 0f;
            return ContadorDoCerebro;
        }

        // a cada 10 s (com o contador ligado): o log e os números da linha do F1
        static void JanelaDoCerebro(float agora)
        {
            if (_fimDaJanela <= 0f)
            {
                _fimDaJanela = agora + 10f;
                _quadrosNaJanela = 1;
                _devagarNaJanela = 0;
                return;
            }
            if (agora < _fimDaJanela) return;
            float janela = 10f + (agora - _fimDaJanela);
            _npcsNaJanela = 0;
            foreach (var s in Todos) if (s != null && s.IsSpawned && !s.Morto) _npcsNaJanela++;
            PensaramPorSegundo = (_quadrosNaJanela - _devagarNaJanela) / janela;
            DevagarPorSegundo = _devagarNaJanela / janela;
            float fracao = _quadrosNaJanela > 0 ? (float)_devagarNaJanela / _quadrosNaJanela : 0f;
            Debug.Log($"[Cérebro] 10 s: {_npcsNaJanela} NPCs, {fracao * 100f:0}% dos quadros pensados devagar "
                      + $"(pensaram {PensaramPorSegundo:0.0}/s, devagar {DevagarPorSegundo:0.0}/s).");
            _fimDaJanela = agora + 10f;
            _quadrosNaJanela = 0;
            _devagarNaJanela = 0;
        }

        // ------------------------------------------------------------------ os sentados do teste (a ação 104 do F1)

        static readonly System.Collections.Generic.List<Sobrevivente> _sentadosDoTeste = new System.Collections.Generic.List<Sobrevivente>();
        /// <summary>No anfitrião: um dos sentados da ação 104 (sentado, parado, olhando para onde nasceu).</summary>
        bool _sentadoDoTeste;

        /// <summary>Quantos sentados do teste estão vivos (o F1).</summary>
        internal static int SentadosDoTeste
        {
            get
            {
                int n = 0;
                foreach (var s in _sentadosDoTeste) if (s != null && s.IsSpawned && !s.Morto) n++;
                return n;
            }
        }

        // no anfitrião, do Pensar: sentado no chão, sem andar
        void SentarNoTeste(float agora)
        {
            _temProtecao = false;
            Parar();
            _querAtividade = AtividadeDoNpc.Sentado;
            var giro = Quaternion.Euler(0f, giroDoPosto, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, giro, 120f * Time.deltaTime);
        }

        /// <summary>
        /// No anfitrião (a ação 104): n NPCs sentados em fileiras de 5, de 4 a 12 m à frente de quem pediu, olhando para ele. Eles
        /// são do lado Nosso (o grupo aliado, como o refúgio), com o papel de recrutado (a pose de sentado) e sem ficha (sem
        /// conversa). Devolve o aviso.
        /// </summary>
        internal static string PorSentadosDoTeste(Vector3 onde, Vector3 frente, int n)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || !sdm.IsSpawned || !sdm.IsServer || sdm.prefab == null) return "Sem o mundo dos sobreviventes.";
            n = Mathf.Clamp(n <= 0 ? 20 : n, 1, 40);
            frente.y = 0f;
            frente = frente.sqrMagnitude > 0.01f ? frente.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, frente);
            var g = new GrupoDeSobreviventes { cidade = -1, aliado = true, refugio = true, quantos = n };
            int postos = 0;
            for (int i = 0; i < n; i++)
            {
                int fila = i / 5, coluna = i % 5;
                var p = onde + frente * (4f + fila * 2f) + lado * ((coluna - 2) * 1.6f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                p = hit.position;
                var olhar = onde - p;
                olhar.y = 0f;
                var rot = Quaternion.LookRotation(olhar.sqrMagnitude > 0.01f ? olhar : -frente);
                var go = Object.Instantiate(sdm.prefab, p, rot);
                var sob = go.GetComponent<Sobrevivente>();
                var no = go.GetComponent<Unity.Netcode.NetworkObject>();
                if (sob == null || no == null)
                {
                    Object.Destroy(go);
                    continue;
                }
                var arma = SobreviventesDoMundo.ArmaDoCivil(Combat.TipoDeArma.Pistola);
                sob.Preparar(new IdentidadeDoSobrevivente
                {
                    semente = Random.Range(1, int.MaxValue), arma = arma, roupa = 3, grupo = 0,
                    papel = PapelDoSobrevivente.Recrutado, indice = (byte)i, branca = Loot.Item.Nada,
                });
                sob.grupo = g;
                sob._sentadoDoTeste = true;
                sob.posto = p;
                sob.giroDoPosto = rot.eulerAngles.y;
                SobreviventesDoMundo.Encher(sob, arma);
                no.Spawn(true);
                if (sob.agente != null && sob.agente.isOnNavMesh) sob.agente.Warp(p);
                g.membros.Add(sob);
                _sentadosDoTeste.Add(sob);
                postos++;
            }
            Debug.Log($"[Cérebro] F1: {postos} de {n} NPCs sentados à frente do jogador.");
            return postos > 0 ? $"{postos} NPCs sentados à frente (106 liga o contador)" : "Nenhum lugar no NavMesh à frente (chegue num lugar aberto).";
        }

        /// <summary>No anfitrião (a ação 105): tira os sentados do teste. Devolve quantos saíram.</summary>
        internal static int TirarOsSentadosDoTeste()
        {
            int n = 0;
            foreach (var s in _sentadosDoTeste)
            {
                if (s == null) continue;
                var no = s.GetComponent<Unity.Netcode.NetworkObject>();
                if (no != null && no.IsSpawned)
                {
                    no.Despawn(true);
                    n++;
                }
            }
            _sentadosDoTeste.Clear();
            return n;
        }
    }
}
