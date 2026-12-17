using Unity.Netcode;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A proteção do jogador na rede (18/11/2026, a etapa 4, a pedido: "encostar perto de uma casa, a gente aperta o botão
    /// Ctrl e pegamos uma proteção ... podemos atirar sem mirar, apenas com a arma para fora e podemos mirar colocando apenas
    /// a região da cabeça e parte da arma para fora"). O dono decide (<see cref="ProtecaoDoJogador"/>); aqui, o que os outros
    /// precisam: encostado ou não (e se a proteção é baixa), a inclinação do tronco espiando pela quina (os ossos da coluna e
    /// do peito girados depois da animação, como os dos sobreviventes) e, no anfitrião (onde os NPCs atiram), o corpo que leva
    /// o tiro: a cápsula de quem não é o dono acompanha o agachado (antes ficava em pé, 1,8 m, para os outros jogadores) e, na
    /// proteção, uma esfera na cabeça (a cabeça que sai pela quina leva tiro; a cápsula fica atrás da parede).
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>Encostado numa proteção: 0 não, 1 a alta, 2 a baixa (do dono).</summary>
        public readonly NetworkVariable<byte> NaProtecao = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        /// <summary>O tronco inclinado para espiar pela quina, de -100 (esquerda) a 100 (direita) (do dono).</summary>
        public readonly NetworkVariable<sbyte> Inclinacao = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>A camada da cabeça que leva tiro na proteção (só o tiro dos NPCs a vê; não colide com nada).</summary>
        public const int CamadaDaCabeca = 16;

        const float InclinacaoMaxima = 34f;
        const float AlturaEmPe = 1.8f, AlturaAgachado = 1.4f, AlturaNaBaixa = 1.2f;

        float _inclinaSuave;
        Transform _ossoColuna;
        SphereCollider _cabecaAcertavel;
        static bool _camadaPronta;
        // (16/12/2026, o conserto do Play, D3 do TC2) o Editor entra no Play sem recarregar o domínio: o estático ficava true do Play
        // anterior, mas a matriz de colisão volta à do projeto (a cabeça batia no carro em que o jogador está sentado e o capotava)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void EsquecerACamadaDaCabeca() => _camadaPronta = false;

        /// <summary>Em todas as máquinas (do LateUpdate, depois do olhar): a coluna e o peito inclinados.</summary>
        void PoseDaProtecao()
        {
            float alvo = Inclinacao.Value / 100f;
            _inclinaSuave = Mathf.MoveTowards(_inclinaSuave, alvo, Time.deltaTime / 0.2f);
            if (Mathf.Abs(_inclinaSuave) > 0.001f && ossoPeito != null)
            {
                if (_ossoColuna == null || !_ossoColuna.IsChildOf(transform))
                {
                    _ossoColuna = null;
                    foreach (var t in GetComponentsInChildren<Transform>(true))
                        if (t.name == "spine" && ossoPeito.IsChildOf(t)) { _ossoColuna = t; break; }
                }
                // (para a direita, o giro negativo em volta da frente)
                float graus = -_inclinaSuave * InclinacaoMaxima;
                var frente = transform.forward;
                if (_ossoColuna != null) _ossoColuna.rotation = Quaternion.AngleAxis(graus * 0.45f, frente) * _ossoColuna.rotation;
                ossoPeito.rotation = Quaternion.AngleAxis(graus * (_ossoColuna != null ? 0.55f : 1f), frente) * ossoPeito.rotation;
            }
            CabecaAcertavel();
        }

        /// <summary>
        /// No anfitrião, a cada quadro: a cápsula dos outros jogadores acompanha o agachado (o dono cuida da dele no
        /// MovimentoPrimeiraPessoa); o tiro dos NPCs pega o que está atrás da proteção baixa como deve.
        /// </summary>
        void CorpoParaOTiro()
        {
            if (!IsServer || IsOwner || _corpoFisico == null) return;
            float altura = SentadoNoChao.Value ? 1.0f : Agachado.Value ? (NaProtecao.Value == 2 ? AlturaNaBaixa : AlturaAgachado) : AlturaEmPe;
            if (Mathf.Abs(_corpoFisico.height - altura) < 0.01f) return;
            _corpoFisico.height = altura;
            _corpoFisico.center = new Vector3(_corpoFisico.center.x, altura * 0.5f, _corpoFisico.center.z);
        }

        // no anfitrião, na proteção: a esfera da cabeça (segue o osso, depois da inclinação)
        void CabecaAcertavel()
        {
            if (!IsServer) return;
            CorpoNoCarro();   // (28/11/2026, a etapa 3 do ataque dos rebeldes)
            bool querer = NaProtecao.Value != 0 && ossoCabeca != null && !Morto;
            if (_cabecaAcertavel == null)
            {
                if (!querer) return;
                if (!_camadaPronta)
                {
                    for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(CamadaDaCabeca, i, true);
                    _camadaPronta = true;
                }
                var go = new GameObject("Cabeça que leva tiro") { layer = CamadaDaCabeca };
                go.transform.SetParent(transform, false);
                _cabecaAcertavel = go.AddComponent<SphereCollider>();
                _cabecaAcertavel.radius = 0.14f;
            }
            if (_cabecaAcertavel.enabled != querer) _cabecaAcertavel.enabled = querer;
            if (querer) _cabecaAcertavel.transform.position = ossoCabeca.position + Vector3.up * 0.06f;
        }

        bool Morto => Vida != null && Vida.Vida.Value <= 0f;

        CapsuleCollider _corpoNoCarro;

        /// <summary>O carro em que ele está sentado (ou entrando e saindo), ou null.</summary>
        public Vehicles.Carro CarroEmQueEsta => Passageiro != null && Passageiro.NoCarro ? Passageiro.Carro : null;

        /// <summary>
        /// No anfitrião (28/11/2026, a etapa 3 do Docs/26: os rebeldes atirando em quem está no carro): sentado num carro, a
        /// cápsula dele fica desligada (empurraria o carro), e o tiro dos NPCs não tinha o que pegar. Uma cápsula na camada
        /// da cabeça (só o tiro dos NPCs a vê, e ela não colide com nada) segue o corpo sentado, do quadril à cabeça.
        /// </summary>
        void CorpoNoCarro()
        {
            bool querer = CarroEmQueEsta != null && ossoCabeca != null && ossoPeito != null && !Morto;
            if (_corpoNoCarro == null)
            {
                if (!querer) return;
                if (!_camadaPronta)
                {
                    for (int i = 0; i < 32; i++) Physics.IgnoreLayerCollision(CamadaDaCabeca, i, true);
                    _camadaPronta = true;
                }
                var go = new GameObject("Corpo que leva tiro no carro") { layer = CamadaDaCabeca };
                go.transform.SetParent(transform, false);
                _corpoNoCarro = go.AddComponent<CapsuleCollider>();
                _corpoNoCarro.radius = 0.2f;
                _corpoNoCarro.direction = 1;   // ao longo do Y (o tronco)
            }
            if (_corpoNoCarro.enabled != querer) _corpoNoCarro.enabled = querer;
            if (!querer) return;
            // do meio do quadril (uns 45 cm abaixo do peito) até o alto da cabeça
            Vector3 topo = ossoCabeca.position + Vector3.up * 0.12f;
            Vector3 baixo = ossoPeito.position - (topo - ossoPeito.position).normalized * 0.42f;
            var eixo = topo - baixo;
            float comprimento = eixo.magnitude;
            var t = _corpoNoCarro.transform;
            t.SetPositionAndRotation((topo + baixo) * 0.5f, comprimento > 0.01f ? Quaternion.FromToRotation(Vector3.up, eixo / comprimento) : Quaternion.identity);
            t.localScale = Vector3.one;
            _corpoNoCarro.center = Vector3.zero;
            _corpoNoCarro.height = comprimento + _corpoNoCarro.radius * 2f;
        }

        /// <summary>
        /// No anfitrião (a visão e a mira dos NPCs): o ponto do corpo que se vê de 'de' (o peito, mais baixo agachado; atrás da
        /// proteção, a cabeça, se só ela está à vista). 'visto': algum dos dois está. (28/11/2026) Dentro de um carro, o peito
        /// sentado, visto pela janela (o carro dele não tapa pelo vidro; o <paramref name="proprio"/>, o de quem olha, nada).
        /// </summary>
        public Vector3 PontoParaOTiro(Vector3 de, int mascara, out bool visto, Vehicles.Carro proprio = null)
        {
            var carro = CarroEmQueEsta;
            if (carro != null || proprio != null)
            {
                var noBanco = carro != null && ossoPeito != null ? ossoPeito.position : transform.position + Vector3.up * (Agachado.Value ? 0.95f : 1.3f);
                visto = Vehicles.Carro.LinhaLivre(de, noBanco, mascara, proprio, carro);
                if (visto || carro == null || ossoCabeca == null) return noBanco;
                var cabecaNoBanco = ossoCabeca.position + Vector3.up * 0.06f;
                visto = Vehicles.Carro.LinhaLivre(de, cabecaNoBanco, mascara, proprio, carro);
                return visto ? cabecaNoBanco : noBanco;
            }
            var peito = transform.position + Vector3.up * (Agachado.Value ? 0.95f : 1.3f);
            if (!Physics.Linecast(de, peito, mascara, QueryTriggerInteraction.Ignore))
            {
                visto = true;
                return peito;
            }
            var cabeca = ossoCabeca != null ? ossoCabeca.position + Vector3.up * 0.06f : transform.position + Vector3.up * (Agachado.Value ? 1.2f : 1.62f);
            // (não acima da cápsula: agachado atrás da baixa, ela desce mais que a cabeça da animação)
            if (_corpoFisico != null) cabeca.y = Mathf.Min(cabeca.y, transform.position.y + _corpoFisico.height - 0.08f);
            visto = !Physics.Linecast(de, cabeca, mascara, QueryTriggerInteraction.Ignore);
            return visto ? cabeca : peito;
        }
    }
}
