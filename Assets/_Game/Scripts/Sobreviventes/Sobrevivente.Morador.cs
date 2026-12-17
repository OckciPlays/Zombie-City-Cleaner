using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O morador de uma casa da cidade do clã na pedreira (12/12/2026, a Parte C, lote 3: o F11b, o projeto 10.1 a 10.4), no
    /// anfitrião. Quem nasce e sai é o <see cref="MoradoresDaPedreira"/> (PedreiraDoMundo.Moradores.cs); aqui fica o que ele faz:
    ///  - a agenda pela hora (<see cref="PensarComoMorador"/>, chamado na corrente do Pensar, uma linha antes do FicarNoPosto, e
    ///    só fora do combate): dorme na cama de noite, cozinha de manhã, conserta de dia, come ao meio-dia, metade vigia a rua
    ///    da janela da frente à tarde e senta à noite (conversando, com outro da casa a menos de 3 m). O ponto é o lado livre de
    ///    um móvel da obra da casa; sem o móvel, o do mesmo tipo de cômodo; sem nenhum, o meio da casa;
    ///  - o morador de fora (o posto 0, de dia, no quintal da frente), parado e sem o agente, longe do NavMesh: a pose de
    ///    consertar pelo <see cref="AtividadeDoMoradorParado"/> (o ramo do PensarParado não punha a atividade);
    ///  - o sono e o ouvido (<see cref="AlcanceDoMorador"/>, no Olhar): dormindo, a vista é de 2,5 m (e o ouvido, metade); dentro de
    ///    casa, o ouvido é de 4 m (o mesmo cômodo). E o que ele percebeu com a própria vista e o próprio ouvido fica marcado (o jogador e a hora):
    ///    é por isso que a casa entra em combate, e a do lado não (o tiro ouvido a 70 m pelo OuvirTiro não conta: só o da casa).
    /// Os moradores não abrem nem fecham portas: andam só dentro (o de fora nasce fora).
    /// </summary>
    public partial class Sobrevivente
    {
        /// <summary>No anfitrião: a casa da cidade do clã (0 a 7; −1: não é morador), o posto nela (0 a 2) e se nasceu fora (o quintal).</summary>
        internal int casaDoMorador = -1, postoNaCasa;
        internal bool moradorDeFora;
        /// <summary>No anfitrião: o último jogador que ele mesmo viu ou ouviu (o Olhar, com o fogo segurado) e quando (Time.time).</summary>
        internal JogadorRede percebeuOJogador;
        internal float percebeuEm = -99f;

        /// <summary>O que tapa a vista e o tiro deles (o cenário, os carros, as portas): o mesmo do Olhar, para o MoradoresDaPedreira.</summary>
        internal const int MascaraDoCenarioDoMorador = MascaraDoCenario;

        // o ponto da agenda de agora (refeito quando a faixa da hora muda, e a cada 30 s: a obra pode ter saído e voltado)
        int _faixaDoMorador = -1;
        bool _temPontoDoMorador;
        Vector3 _pontoDoMorador;
        float _giroDoMorador, _refazerOPontoDoMorador;
        AtividadeDoNpc _poseDoMorador;
        // (16/12/2026, o conserto do Play, rodada 2: o D.06) preso a caminho do ponto: o que faltava (pelo caminho) na última
        // conferência e quando ela foi
        float _maisPertoDoPonto = float.MaxValue;
        float _parouOMoradorEm = -1f;
        bool _ficouOndeEsta;   // (travado e visto perto do ponto: o lugar de agora vale até a faixa mudar)

        /// <summary>(a rodada 2 do D.06) De quanto em quanto tempo (s) o caminho que falta é conferido, e quanto (m) ele precisa ter encurtado; sem isso, o morador vai direto para o ponto (sem ninguém ver).</summary>
        internal const float MoradorPresoPor = 2f, MoradorAndaAoMenos = 0.5f;

        /// <summary>
        /// Em qualquer máquina (pela identidade, que vai pela rede): ele mora numa casa da cidade do clã (o grupo 7100 a 7107). O
        /// AtividadeNoAnimador pergunta (a pose dele aparece em todas as máquinas, como a dos da mata e do refúgio).
        /// </summary>
        public bool MoradorDaCidadeDoCla
        {
            get
            {
                int g = Identidade.Value.grupo;
                return g >= MoradoresDaPedreira.GrupoDaPrimeiraCasa && g < MoradoresDaPedreira.GrupoDaPrimeiraCasa + MoradoresDaPedreira.Casas;
            }
        }

        // ------------------------------------------------------------------ a agenda (no anfitrião, do Pensar)

        /// <summary>
        /// Na corrente do Pensar (Sobrevivente.Cabeca.cs), antes do FicarNoPosto: falso para quem não é morador e em combate (o
        /// Combater vem antes na corrente); verdadeiro com o morador cuidando da agenda dele.
        /// </summary>
        bool PensarComoMorador(float agora)
        {
            if (casaDoMorador < 0 || grupo == null || grupo.estado == EstadoDoGrupo.Combate) return false;
            var m = MoradoresDaPedreira.Instancia;
            if (m == null) return false;
            int faixa = MoradoresDaPedreira.FaixaDaHora(CicloDoDia.Hora);
            if (faixa != _faixaDoMorador || (agora >= _refazerOPontoDoMorador && !_ficouOndeEsta))
            {
                _ficouOndeEsta = false;
                _faixaDoMorador = faixa;
                _refazerOPontoDoMorador = agora + 30f;
                _temPontoDoMorador = m.PontoDaAgenda(casaDoMorador, postoNaCasa, moradorDeFora, faixa, out _pontoDoMorador, out _giroDoMorador, out _poseDoMorador);
                // (16/12/2026, o conserto do Play, TD1-6) o ponto guardado na casa foi achado num NavMesh de antes (a âncora andou): de
                // novo na malha de agora, perto e na mesma altura; fora dela, o agente ficava sem caminho e o morador parado em Nada
                if (_temPontoDoMorador && UnityEngine.AI.NavMesh.SamplePosition(_pontoDoMorador, out var naMalha, 1.2f, UnityEngine.AI.NavMesh.AllAreas)
                    && Mathf.Abs(naMalha.position.y - _pontoDoMorador.y) <= 0.4f)
                    _pontoDoMorador = naMalha.position;
                _maisPertoDoPonto = float.MaxValue;
                _parouOMoradorEm = agora;
            }
            if (!_temPontoDoMorador)
            {
                _refazerOPontoDoMorador = Mathf.Min(_refazerOPontoDoMorador, agora + 3f);
                return false;   // (sem a obra montada: o posto de hoje, o FicarNoPosto)
            }
            _temProtecao = false;
            if (_mirando.Value) _mirando.Value = false;
            var pose = _poseDoMorador;
            if (pose == AtividadeDoNpc.Sentado && OutroDaCasaPerto(3f)) pose = AtividadeDoNpc.Conversando;
            FicarNoPostoDaBase(_pontoDoMorador, _giroDoMorador, pose, 0.8f);
            DestravarOMorador(agora, pose);
            return true;
        }

        // (16/12/2026, o conserto do Play, rodada 2: o D.06) a escada de dentro do sobrado tem ~0,4 m de NavMesh na largura: dois
        // moradores se cruzando nela travam um no outro (0,04 a 0,17 m/s); o quarto de cima atrás de uma porta fechada vira uma
        // ilha (o PathPartial acaba na escada, embaixo do ponto: o FicarNoPostoDaBase mede só no plano e dava a pose ali); e o
        // caminho perdido com a malha refeita não era pedido de novo; e quem chega perto de outro parado ao lado do ponto fica
        // rodando em volta dele (1,4 m/s, sem chegar). A cada 2 s, o caminho que falta (pelos cantos do caminho do agente: a
        // escada se afasta do ponto antes de descer, e a linha reta não encurtava) tem de ter encurtado 0,5 m; senão (ou parado em
        // outro andar), sem ninguém ver ele nem o ponto, ele vai direto (como nasce: fora da vista); com alguém vendo, fica onde
        // está se já está perto e no andar do ponto, e senão pede o caminho de novo.
        void DestravarOMorador(float agora, AtividadeDoNpc pose)
        {
            float dy = Mathf.Abs(_pontoDoMorador.y - transform.position.y);
            bool outroAndar = dy > 1.2f;
            if (outroAndar && _querAtividade == pose) _querAtividade = AtividadeDoNpc.Nada;   // (não come nem conserta na escada)
            // (chegou: o FicarNoPostoDaBase parou o agente, sem caminho, a até 2,5 m no plano, no mesmo andar; a pose Nada da janela
            // não serve para saber)
            var noPlano = _pontoDoMorador - transform.position;
            noPlano.y = 0f;
            bool chegou = !outroAndar && noPlano.sqrMagnitude <= 2.5f * 2.5f && !agente.pathPending && !agente.hasPath;
            if (chegou || _parouOMoradorEm < 0f)
            {
                _maisPertoDoPonto = float.MaxValue;
                _parouOMoradorEm = agora;
                return;
            }
            if (agora - _parouOMoradorEm < MoradorPresoPor) return;
            _parouOMoradorEm = agora;
            float falta = FaltaDoMorador();
            bool andou = falta < _maisPertoDoPonto - MoradorAndaAoMenos;
            _maisPertoDoPonto = Mathf.Min(_maisPertoDoPonto, falta);
            if (andou) return;
            bool visto = MoradoresDaPedreira.AlguemVe(transform.position + Vector3.up * 1.2f, 999f)
                || MoradoresDaPedreira.AlguemVe(_pontoDoMorador + Vector3.up * 1.2f, 999f);
            string caminho = agente.hasPath ? agente.pathStatus.ToString() : "sem caminho";
            if (!visto && UnityEngine.AI.NavMesh.SamplePosition(_pontoDoMorador, out var la, 1f, UnityEngine.AI.NavMesh.AllAreas)
                && Mathf.Abs(la.position.y - _pontoDoMorador.y) <= 0.5f && agente.Warp(la.position))
            {
                _maisPertoDoPonto = float.MaxValue;
                Debug.Log($"[Morador] casa {casaDoMorador + 1}, posto {postoNaCasa}: preso a caminho ({caminho}{(outroAndar ? $", {dy:0.0} m de outro andar" : "")}); foi para o ponto sem ninguém ver.");
                return;
            }
            // visto, travado perto do ponto e no andar dele (rodando em volta de outro da casa, parado ao lado do mesmo móvel): fica
            // onde está, virado para o móvel, até a próxima faixa da agenda
            if (!outroAndar && noPlano.sqrMagnitude <= 2.5f * 2.5f
                && UnityEngine.AI.NavMesh.SamplePosition(transform.position, out var aqui, 0.5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                _pontoDoMorador = aqui.position;
                _ficouOndeEsta = true;
                _maisPertoDoPonto = float.MaxValue;
                Debug.Log($"[Morador] casa {casaDoMorador + 1}, posto {postoNaCasa}: preso a {noPlano.magnitude:0.0} m do ponto ({caminho}), visto; ficou onde está.");
                return;
            }
            if (agente.isOnNavMesh) agente.SetDestination(_pontoDoMorador);
        }

        // o que falta até o ponto: pelos cantos do caminho do agente (e do fim dele ao ponto, se o caminho não chega); sem caminho,
        // em linha reta. (Só a cada 2 s: o agente.path faz uma cópia.)
        float FaltaDoMorador()
        {
            if (agente.isOnNavMesh && agente.hasPath && !agente.pathPending)
            {
                var cantos = agente.path.corners;
                if (cantos.Length > 0)
                {
                    float s = Vector3.Distance(transform.position, cantos[0]);
                    for (int i = 1; i < cantos.Length; i++) s += Vector3.Distance(cantos[i - 1], cantos[i]);
                    return s + Vector3.Distance(cantos[cantos.Length - 1], _pontoDoMorador);
                }
            }
            return Vector3.Distance(_pontoDoMorador, transform.position);
        }

        // outro morador vivo da mesma casa a menos de 'raio' metros (a conversa das 18h às 22h)
        bool OutroDaCasaPerto(float raio)
        {
            if (grupo == null) return false;
            foreach (var s in grupo.membros)
                if (s != null && s != this && !s.Morto && (s.transform.position - transform.position).sqrMagnitude < raio * raio) return true;
            return false;
        }

        /// <summary>No anfitrião (o MoradoresDaPedreira, ao trocar a hora pelo F1): o ponto da agenda é refeito no próximo Pensar.</summary>
        internal void RefazerAAgenda() => _faixaDoMorador = -1;

        // ------------------------------------------------------------------ os ganchos no Sobrevivente.Cabeca.cs

        /// <summary>
        /// No Olhar, para cada jogador, logo depois do ouvido dos passos: dormindo, a vista é de 2,5 m (o "encostado" de 3 m
        /// também); dentro de casa, o ouvido é de 4 m. E, com o fogo do grupo segurado, marca se ele mesmo viu ou ouviu o
        /// jogador (a mesma regra do Olhar: o ouvido de qualquer lado; a vista com o ângulo de 75° e a linha livre).
        /// </summary>
        partial void AlcanceDoMorador(JogadorRede j, float d, ref float alcance, ref float ouvido);

        partial void AlcanceDoMorador(JogadorRede j, float d, ref float alcance, ref float ouvido)
        {
            if (casaDoMorador < 0 || j == null) return;
            // (dormindo, o ouvido também cai pela metade: quem entra devagar passa a 3 m da cama; andando, a 4 m, acorda)
            if (Atividade == AtividadeDoNpc.Dormindo)
            {
                alcance = Mathf.Min(alcance, RegrasDoLote3.VistaDormindo);
                ouvido *= 0.5f;
            }
            if (!moradorDeFora) ouvido = Mathf.Min(ouvido, RegrasDoLote3.OuvidoEmCasa);
            // (em combate, ou com o fogo já solto, o Olhar de hoje decide sozinho)
            if (grupo == null || Time.time >= grupo.segurarFogoAte) return;
            bool percebeu = d <= ouvido;
            if (!percebeu && d <= alcance)
            {
                var peito = PeitoDoJogador(j);
                percebeu = (d <= 3f || Vector3.Angle(transform.forward, peito - Olho) <= 75f) && VeOJogador(Olho, j, peito);
            }
            if (!percebeu) return;
            percebeuOJogador = j;
            percebeuEm = Time.time;
        }

        /// <summary>
        /// No ramo do agente desligado do Pensar (longe do NavMesh), depois do PensarParado: o morador fica na pose da agenda (o de
        /// fora, consertando no quintal); em combate, de pé. O PensarParado vê, vira e atira, mas não punha a atividade.
        /// </summary>
        partial void AtividadeDoMoradorParado();

        partial void AtividadeDoMoradorParado()
        {
            if (casaDoMorador < 0) return;
            bool combate = grupo != null && grupo.estado == EstadoDoGrupo.Combate && grupo.inimigo != null && grupo.inimigo.AlvoValido;
            _querAtividade = combate || (_zumbi != null && ZumbiAmeaca(_zumbi))
                ? AtividadeDoNpc.Nada
                : MoradoresDaPedreira.PoseDa(MoradoresDaPedreira.FaixaDaHora(CicloDoDia.Hora), postoNaCasa, moradorDeFora);
            AplicarAAtividade();
        }

        // ------------------------------------------------------------------ o F1

        /// <summary>No anfitrião (as ações 194, 195 e 197 do F1): morre agora, sem quem atirou (sem XP, sem o grupo contra ninguém).</summary>
        internal void MatarNoTeste()
        {
            if (!IsServer || !IsSpawned || _morto.Value) return;
            Ferir(vida + 1000f, transform.position + transform.forward, null, false);
        }

        /// <summary>A linha do morador no log da ação 192: o posto, onde, a pose, a situação.</summary>
        internal string ResumoDoMorador()
        {
            var p = transform.position;
            string onde = moradorDeFora ? "fora (o quintal)" : "dentro";
            string agente = this.agente != null && this.agente.enabled ? "" : ", sem o agente";
            return $"posto {postoNaCasa}: {onde}, em ({p.x:0.0}; {p.y:0.0}; {p.z:0.0}), {Atividade}, {Situacao}{agente}";
        }
    }
}
