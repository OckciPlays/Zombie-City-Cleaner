using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Uma porta que abre de uma casa do mundo (o Plano_Portas.md da pasta de arte): a folha (a origem na dobradiça, a folha
    /// ao longo do +X), com a colisão na camada das portas (<see cref="PortasDoMundo.Camada"/>: para o jogador e o tiro, fora
    /// do NavMesh) e, no anfitrião, o obstáculo do NavMesh quando fechada (o zumbi não passa). O E pede ao anfitrião
    /// (<see cref="PortasDoMundo.PedirPorta"/>): abrir, fechar, destrancar por dentro ou, trancada, tremer.
    /// </summary>
    public class PortaDaCasa : Interagivel
    {
        public PortasDaConstrucao construcao;
        public int indice;
        public ulong chave;
        public PortaDaObra dados;

        Quaternion _base;
        float _sinal, _giro, _alvo, _tremer;
        NavMeshObstacle _obstaculo;

        /// <summary>Fechada ou abrindo para fechar (o alvo da animação).</summary>
        public bool Aberta => _alvo > 1f;
        /// <summary>O meio da folha fechada (onde o som sai e de onde o anfitrião mede a distância), no mundo.</summary>
        public Vector3 Meio => transform.parent.TransformPoint(dados.dobradica + new Vector3(dados.fechada.x, 0f, dados.fechada.y) * (dados.largura / 2) + Vector3.up * 1f);

        /// <summary>Monta a folha no lugar ('giro' do começo, sem animação).</summary>
        public void Preparar(float giro, bool comObstaculo)
        {
            var f = new Vector3(dados.fechada.x, 0f, dados.fechada.y);
            var a = new Vector3(dados.abre.x, 0f, dados.abre.y);
            // o +X local é a folha fechada; o giro leva a ponta para o lado de 'abre' (na Unity, o giro em y positivo leva o
            // +X para o -Z)
            if (Vector3.Dot(Vector3.Cross(Vector3.up, a), f) > 0f) { _base = Quaternion.LookRotation(a); _sinal = -1f; }
            else { _base = Quaternion.LookRotation(-a); _sinal = 1f; }
            _giro = _alvo = giro;
            if (comObstaculo)
            {
                _obstaculo = gameObject.AddComponent<NavMeshObstacle>();
                _obstaculo.shape = NavMeshObstacleShape.Box;
                _obstaculo.center = new Vector3(dados.largura / 2, dados.altura / 2, 0f);
                _obstaculo.size = new Vector3(dados.largura + 0.1f, dados.altura, 0.5f);
                _obstaculo.carving = true;
                _obstaculo.carveOnlyStationary = true;
                _obstaculo.enabled = giro < 1f;
            }
            Pousar();
            enabled = false;
        }

        /// <summary>
        /// Aberta ou fechada (o estado da rede): aberta, no giro do começo enquanto ninguém mexeu nela ('doComeco': as de
        /// dentro bem abertas, as de fora entreabertas) e depois a 90°; 'ja': sem a animação (a casa acabou de aparecer).
        /// </summary>
        public void Definir(bool aberta, bool doComeco, bool ja = false)
        {
            // (as do hospital abrem até o giro delas: a corta-fogo encosta na parede, a 172°)
            float aberto = dados.abertaEm > 1f ? dados.abertaEm : Mathf.Min(dados.maximo, 90f);
            float alvo = !aberta ? 0f : doComeco && dados.giro > 1f ? dados.giro : aberto;
            if (Mathf.Approximately(alvo, _alvo) && !ja) return;
            _alvo = alvo;
            if (ja) _giro = alvo;
            // o obstáculo some na hora de abrir e volta quando ela termina de fechar
            if (_obstaculo != null && aberta) _obstaculo.enabled = false;
            enabled = true;
            if (ja) Update();
        }

        /// <summary>A tremida da trancada: a folha bate um pouco na tranca, para os dois lados.</summary>
        public void Tremer()
        {
            _tremer = DuracaoDaTremida;
            enabled = true;
        }

        public const float DuracaoDaTremida = 0.45f;
        const float Velocidade = 260f;   // graus por segundo

        void Update()
        {
            _giro = Mathf.MoveTowards(_giro, _alvo, Velocidade * Time.deltaTime);
            if (_tremer > 0f) _tremer = Mathf.Max(0f, _tremer - Time.deltaTime);
            Pousar();
            if (Mathf.Approximately(_giro, _alvo) && _tremer <= 0f)
            {
                if (_obstaculo != null) _obstaculo.enabled = _alvo < 1f;
                enabled = false;
            }
        }

        void Pousar()
        {
            float g = _giro;
            if (_tremer > 0f)
            {
                // uns 1,5° indo e voltando, 3 vezes, diminuindo (para o lado de abrir: a tranca segura)
                float t = 1f - _tremer / DuracaoDaTremida;
                g += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)) * 1.6f * (1f - t);
            }
            transform.localRotation = _base * Quaternion.Euler(0f, _sinal * g, 0f);
        }

        // ------------------------------------------------------------ a mira

        /// <summary>O jogador está do lado para onde a folha abre (o de dentro da casa, nas de fora).</summary>
        public bool DoLadoQueAbre(Vector3 ponto)
        {
            var q = transform.parent.InverseTransformPoint(ponto);
            return (q.x - dados.dobradica.x) * dados.abre.x + (q.z - dados.dobradica.z) * dados.abre.y > 0f;
        }

        /// <summary>
        /// O jogador está do lado de dentro de uma porta de fora (destranca sem ferramenta): o lado para onde ela abre nas
        /// casas, o outro nas saídas do hospital (que abrem para fora).
        /// </summary>
        public bool PorDentro(Vector3 ponto) => dados.PorDentro(transform.parent.InverseTransformPoint(ponto));

        public override string Dica(ArmaJogador quem)
        {
            var mundo = PortasDoMundo.Instancia;
            if (mundo == null) return null;
            // a barricada de tábuas (11/11/2026, a etapa 5b): não abre, dos dois lados (do lado dela, a mira acha as tábuas)
            string barricada = PortasDoMundo.DicaDaBarricada(chave, quem, false);
            if (barricada != null) return barricada;
            string pregar = PortasDoMundo.DicaDePregar(chave, quem);
            if (Aberta) return "[E] Fechar a porta" + pregar;
            if (mundo.Trancada(this))
            {
                if (PorDentro(quem.transform.position)) return "[E] Destrancar e abrir a porta" + pregar;
                if (mundo.SabidaTrancada(chave)) return mundo.DicaDaTrancada(this, quem) + (mundo.TempoDeArrombar(this, quem) > 0f ? "" : pregar);
            }
            return "[E] Abrir a porta" + pregar;
        }

        public override void Usar(ArmaJogador quem) => PortasDoMundo.Instancia?.PedirPorta(this);

        // segurar o E: arrombar (a trancada sabida, com a ferramenta) ou pregar a barricada de tábuas (11/11/2026, a etapa 5b;
        // aí o toque no E continua abrindo e fechando)
        public override float Segurar(ArmaJogador quem) => PortasDoMundo.Instancia != null ? PortasDoMundo.Instancia.TempoDoSegurar(this, quem) : 0f;

        public override void Segurado(ArmaJogador quem) => PortasDoMundo.Instancia?.Segurado(this, quem);

        public override string Segurando(ArmaJogador quem) => PortasDoMundo.Instancia?.TextoDoSegurar(this, quem);

        public override bool ToqueUsa(ArmaJogador quem) => PortasDoMundo.Instancia != null && PortasDoMundo.Instancia.ToqueUsa(this, quem);

        // ------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        /// <summary>Abrir, fechar, destrancar ou arrombar e, embaixo, barricar (<see cref="PortasDoMundo.OpcoesDoVao"/>).</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var m = PortasDoMundo.Instancia;
            if (m == null) return;
            m.OpcoesDoVao(this, chave, false, Aberta, m.Trancada(this), PorDentro(quem.transform.position), m.TempoDeArrombar(this, quem), quem, lista);
        }

        public override void UsarOpcao(ArmaJogador quem, int id)
        {
            if (id == PortasDoMundo.OpcaoAbrir) Usar(quem);
        }

        public override void SeguradoOpcao(ArmaJogador quem, int id)
        {
            var m = PortasDoMundo.Instancia;
            if (m == null) return;
            if (id == PortasDoMundo.OpcaoArrombar && m.TempoDeArrombar(this, quem) > 0f) m.PedirArrombar(this, quem);
            else if (id == PortasDoMundo.OpcaoPregar && PortasDoMundo.PodePregar(chave, quem)) m.PedirPregar(chave);
        }

        public override string SegurandoOpcao(ArmaJogador quem, int id) =>
            id == PortasDoMundo.OpcaoPregar ? "Pregando as tábuas" : PortasDoMundo.Instancia?.TextoDoArrombar(this, quem);

        void OnDestroy() => PortasDoMundo.Instancia?.Esquecer(this);
    }
}
