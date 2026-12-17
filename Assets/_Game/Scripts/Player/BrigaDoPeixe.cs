using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A briga com o peixe no círculo (27/11/2026, a pesca nova, a etapa 3, a pedido: "seria mais interessante se fosse
    /// parecido com o do stardew valley, onde cada peixe possui um padrão de pesca ... um circulo pequeno com a barra do peixe
    /// livre nesse circulo, podendo ir para todo o lugar ... um ícone da boia, que representaria a nossa boia e precisamos
    /// encaixar até que recolheria o peixe"). Só a conta, sem tela (a tela é o <see cref="UI.CirculoDaPesca"/>):
    /// <list type="bullet">
    /// <item><b>O peixe</b> anda num disco de raio 1 pelo jeito dele (<see cref="JeitoDoPeixe"/>): o passeio (um rumo que vira
    /// aos poucos, as paradas e a curva de volta perto da beira) e, desde a noite de 27/11/2026 (o Docs/25-Os-Peixes.md, a
    /// pedido: "os peixes deveria ir mais rápidos ... Deixar os peixes tem mais mobilidade"), os jeitos de cada um
    /// (<see cref="JeitoDaBriga"/>): o zigue-zague, o vai e volta, o arranco, o bote, a finta, o salto, o mergulho, o peso, a
    /// fúria, o fantasma e a borda. Nos rios e nos riachos, a correnteza leva a boia (e um pouco o peixe). Ele cansa: perde
    /// parte da velocidade até a metade do tempo-limite.</item>
    /// <item><b>A boia</b> vai pelo olhar (o mouse ou o analógico direito: a câmera fica parada na briga), com um pouco de peso,
    /// como na água, e não sai do disco.</item>
    /// <item><b>A barra de captura</b> começa em 30%: enche com a boia em cima do peixe (os dois ícones se tocando) e esvazia
    /// longe dele; com o peixe no ar, no fundo ou sumido, ela fica parada. Cheia, pegou; vazia, escapou. No tempo-limite do
    /// peixe, escapou.</item>
    /// </list>
    /// A ficha da briga é a do peixe ajustada pelo tamanho dele e pela isca (<see cref="JeitoDoPeixe.Ajustado"/>).
    /// </summary>
    public sealed class BrigaDoPeixe
    {
        /// <summary>O raio do ícone da boia (do raio do círculo).</summary>
        public const float RaioDaBoia = 0.11f;
        /// <summary>A barra no começo.</summary>
        public const float Comeco = 0.3f;
        /// <summary>Quanto do disco a boia anda por grau de olhar (o mouse com a sensibilidade do jogo).</summary>
        public const float DiscoPorGrau = 1f / 22f;
        /// <summary>O peso da boia: quão rápido ela chega onde o olhar mandou (1/s).</summary>
        const float PesoDaBoia = 11f;
        /// <summary>Quanto dura um salto (s) e quanto o fantasma leva para sumir e para voltar (s).</summary>
        const float DuracaoDoSalto = 0.6f, SomeDoFantasma = 0.25f;
        /// <summary>A fúria: na barra a partir daqui, mais rápido, com mais arrancos e mais nervoso.</summary>
        const float FuriaNaBarra = 0.6f, MaisNaFuria = 1.25f;

        readonly JeitoDoPeixe _j;
        Vector2 _peixe, _boia, _alvo;
        readonly Vector2 _correnteza;
        float _rumo, _giro, _proximaVirada, _velocidade;
        float _arrancoAte = -1f, _paradaAte = -1f, _forcaDoArranco = 1f;
        // os jeitos
        float _proximoZigue, _zigueParaAte = -1f, _ladoDoZigue = 1f, _proximaVolta, _proximaFinta;
        bool _boteArmado, _furia;
        float _saltoDesde = -10f, _mergulhoAte = -1f, _fantasmaDesde = -10f, _fantasmaFica;
        Vector2 _saltoDe, _saltoPara, _fantasmaPara;
        bool _fantasmaTrocou;

        /// <summary>O peixe e a boia no disco (raio 1, o centro no meio; y para cima na tela).</summary>
        public Vector2 Peixe => _peixe;
        public Vector2 Boia => _boia;
        /// <summary>Para onde o peixe nada agora (graus, 0 para a direita, contra o relógio).</summary>
        public float Rumo => _rumo * Mathf.Rad2Deg;
        /// <summary>A barra de captura (0 a 1).</summary>
        public float Captura { get; private set; } = Comeco;
        /// <summary>O tempo da briga (s).</summary>
        public float Tempo { get; private set; }
        /// <summary>A boia está em cima do peixe (a barra enchendo).</summary>
        public bool NoPeixe { get; private set; }
        /// <summary>O arranco de agora (0 sem, 1 no meio de um arranco): para a vara e a boia no lago.</summary>
        public float Arranco { get; private set; }
        /// <summary>O quanto o peixe está longe da boia (0 em cima, 1 do outro lado do disco).</summary>
        public float Longe => Mathf.Clamp01((Vector2.Distance(_peixe, _boia) - (RaioDaBoia + _j.tamanho)) / 1.5f);
        /// <summary>O quanto ele se vê (1 inteiro; no mergulho, escuro; o fantasma some de todo).</summary>
        public float Visivel { get; private set; } = 1f;
        /// <summary>O salto: 0 na água; no ar, o arco (até 1 no alto).</summary>
        public float NoAr { get; private set; }
        /// <summary>Na fúria (os lendários, da metade da barra em diante).</summary>
        public bool Furia => _furia;
        /// <summary>No fundo (o mergulho).</summary>
        public bool Mergulhado => Tempo < _mergulhoAte;
        /// <summary>No ar, no fundo ou sumido: a barra não anda.</summary>
        public bool Inalcancavel => NoAr > 0f || Mergulhado || Visivel < 0.5f;
        /// <summary>A correnteza (raios por segundo; zero no lago).</summary>
        public Vector2 Correnteza => _correnteza;
        public bool Pegou => Captura >= 1f;
        public bool Escapou => Captura <= 0f || Tempo >= _j.limite;
        public bool Acabou => Pegou || Escapou;
        /// <summary>A ficha da briga (a do peixe, ajustada pelo tamanho e pela isca).</summary>
        public JeitoDoPeixe Jeito => _j;
        /// <summary>A cor rara do peixe (28/11/2026, a etapa 5: o albino e o escuro; o círculo pinta ele assim).</summary>
        public PeixeNaMochila.CorRara CorRara { get; set; }
        /// <summary>A cor do peixe no círculo: a da espécie, ou a da cor rara.</summary>
        public Color Cor => PeixeNaMochila.Tingir(_j.cor, CorRara);

        /// <summary>
        /// A briga com o peixe da ficha: 'peso01' é o tamanho dele (0 o menor da espécie, 1 o maior), 'nivelDaIsca' o nível da
        /// isca que ele mordeu (0, sem conta) e 'correnteza' a deriva da água (raios por segundo; zero no lago).
        /// </summary>
        public BrigaDoPeixe(JeitoDoPeixe jeito, float peso01 = 0.5f, int nivelDaIsca = 0, Vector2 correnteza = default, int nivelDaVara = 0)
        {
            _j = jeito.Ajustado(peso01, nivelDaIsca, nivelDaVara);
            _correnteza = correnteza;
            // o peixe começa num canto, e a boia no meio
            float a = Random.Range(0f, Mathf.PI * 2f);
            _peixe = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.45f;
            _rumo = a + Random.Range(-1.2f, 1.2f);
            _boia = _alvo = Vector2.zero;
            _velocidade = _j.velocidade;
            _proximaVolta = Random.Range(0.8f, 1.6f);
        }

        /// <summary>
        /// Um passo: 'olhar' é o olhar deste quadro em graus (x para a direita, y para cima), que move a boia; 'dt' em s.
        /// </summary>
        public void Passo(Vector2 olhar, float dt)
        {
            if (Acabou || dt <= 0f) return;
            Tempo += dt;
            if (!_furia && _j.Tem(JeitoDaBriga.Furia) && Captura >= FuriaNaBarra) _furia = true;
            Peixe_(dt);
            // a boia: o olhar leva o alvo, a correnteza e o peso do peixe empurram; ela vai atrás com peso, sem sair do disco
            Vector2 empurrao = _correnteza;
            if (_j.forcaDoPeso > 0f && !Inalcancavel)
            {
                Vector2 d = _boia - _peixe;
                float dist = d.magnitude, perto = RaioDaBoia + _j.tamanho + 0.15f;
                if (dist < perto)
                {
                    Vector2 longe = dist > 0.001f ? d / dist : new Vector2(Mathf.Cos(_rumo), Mathf.Sin(_rumo));
                    empurrao += longe * (_j.forcaDoPeso * (0.7f + 0.6f * Arranco) * (_furia ? MaisNaFuria : 1f));
                }
            }
            _alvo = DentroDoDisco(_alvo + olhar * DiscoPorGrau + empurrao * dt, 1f - RaioDaBoia);
            _boia = DentroDoDisco(Vector2.Lerp(_boia, _alvo, 1f - Mathf.Exp(-PesoDaBoia * dt)), 1f - RaioDaBoia);
            NoPeixe = !Inalcancavel && Vector2.Distance(_boia, _peixe) < RaioDaBoia + _j.tamanho * 0.85f;
            if (!Inalcancavel) Captura = Mathf.Clamp01(Captura + (NoPeixe ? _j.enche : -_j.esvazia) * dt);
        }

        // o peixe: os jeitos em andamento (o salto, o fantasma, o mergulho), os que começam agora e o nado
        void Peixe_(float dt)
        {
            float agora = Tempo, beira = 1f - _j.tamanho;
            float mais = _furia ? MaisNaFuria : 1f;

            // o salto: vai de onde estava até onde cai, num arco; no ar, nada mais
            if (agora - _saltoDesde < DuracaoDoSalto)
            {
                float k = (agora - _saltoDesde) / DuracaoDoSalto;
                _peixe = Vector2.Lerp(_saltoDe, _saltoPara, k);
                NoAr = Mathf.Max(0.001f, Mathf.Sin(k * Mathf.PI));
                return;
            }
            if (NoAr > 0f) { NoAr = 0f; _peixe = _saltoPara; }

            // o fantasma: some, troca de lugar e volta
            float f = agora - _fantasmaDesde;
            if (f < SomeDoFantasma * 2f + _fantasmaFica)
            {
                if (f < SomeDoFantasma) Visivel = 1f - f / SomeDoFantasma;
                else if (f < SomeDoFantasma + _fantasmaFica)
                {
                    Visivel = 0f;
                    if (!_fantasmaTrocou) { _peixe = _fantasmaPara; _fantasmaTrocou = true; }
                    return;
                }
                else Visivel = (f - SomeDoFantasma - _fantasmaFica) / SomeDoFantasma;
            }
            else Visivel = Mathf.MoveTowards(Visivel, Mergulhado ? 0.3f : 1f, 3f * dt);

            // o que começa agora (um de cada vez): o salto, o mergulho, o sumiço
            if (!Mergulhado && f >= SomeDoFantasma * 2f + _fantasmaFica && agora >= _paradaAte)
            {
                if (_j.saltos > 0f && Random.value < _j.saltos * mais * dt)
                {
                    float rumo = _rumo + Random.Range(-0.6f, 0.6f);
                    _saltoDesde = agora;
                    _saltoDe = _peixe;
                    _saltoPara = DentroDoDisco(_peixe + new Vector2(Mathf.Cos(rumo), Mathf.Sin(rumo)) * Random.Range(0.35f, 0.6f), beira);
                    _rumo = rumo;
                    NoAr = 0.001f;
                    return;
                }
                if (_j.mergulhos > 0f && Random.value < _j.mergulhos * mais * dt)
                    _mergulhoAte = agora + Random.Range(_j.mergulhoMin, _j.mergulhoMax);
                else if (_j.fantasmas > 0f && Random.value < _j.fantasmas * mais * dt)
                {
                    _fantasmaDesde = agora;
                    _fantasmaFica = Random.Range(0.3f, 0.6f);
                    _fantasmaTrocou = false;
                    _fantasmaPara = _peixe;
                    for (int i = 0; i < 8; i++)
                    {
                        var p = Random.insideUnitCircle * beira;
                        if ((p - _peixe).sqrMagnitude >= 0.25f) { _fantasmaPara = p; break; }
                    }
                }
            }

            // o vaivém do rumo
            if (agora >= _proximaVirada)
            {
                _giro = Random.Range(-1f, 1f) * _j.giro * mais * Mathf.Deg2Rad;
                if (_j.Tem(JeitoDaBriga.VaiEVolta)) _giro *= 0.25f;
                _proximaVirada = agora + Random.Range(0.5f, 1.5f);
            }
            // o zigue-zague: viradas fortes, de um lado e do outro, em rajadas
            if (_j.Tem(JeitoDaBriga.ZigueZague) && agora >= _proximoZigue && agora >= _zigueParaAte)
            {
                _ladoDoZigue = -_ladoDoZigue;
                _rumo += _ladoDoZigue * Random.Range(0.9f, 1.4f);
                _proximoZigue = agora + Random.Range(0.22f, 0.4f) / mais;
                if (Random.value < 0.15f) _zigueParaAte = agora + Random.Range(0.6f, 1.2f);
            }
            // o vai e volta: corre na linha e, no fim dela (ou perto da beira), volta
            if (_j.Tem(JeitoDaBriga.VaiEVolta) && (agora >= _proximaVolta || _peixe.magnitude > beira * 0.92f))
            {
                _rumo += Mathf.PI + Random.Range(-0.25f, 0.25f);
                if (_peixe.magnitude > beira * 0.92f) _rumo = Mathf.Atan2(-_peixe.y, -_peixe.x) + Random.Range(-0.3f, 0.3f);
                _paradaAte = Mathf.Max(_paradaAte, agora + 0.12f);
                _proximaVolta = agora + Random.Range(0.8f, 1.6f);
            }
            // a finta: com a boia chegando, ele dispara para o lado contrário dela
            float pertoDaBoia = RaioDaBoia + _j.tamanho + 0.15f;
            if (_j.Tem(JeitoDaBriga.Finta) && agora >= _proximaFinta && Vector2.Distance(_boia, _peixe) < pertoDaBoia
                && Random.value < 0.9f * mais * dt)
            {
                Vector2 foge = _peixe - _boia;
                _rumo = Mathf.Atan2(foge.y, foge.x) + Random.Range(-0.4f, 0.4f);
                _arrancoAte = agora + 0.3f;
                _forcaDoArranco = 1.1f;
                _paradaAte = -1f;
                _proximaFinta = agora + Random.Range(1.8f, 3f);
            }
            // os arrancos, as paradas e o bote (a parada que acaba num disparo)
            if (agora >= _arrancoAte && agora >= _paradaAte)
            {
                if (_boteArmado)
                {
                    _boteArmado = false;
                    _arrancoAte = agora + Random.Range(0.25f, 0.4f);
                    _forcaDoArranco = 1.4f;
                    _rumo += Random.Range(-1.4f, 1.4f);
                }
                else if (Random.value < _j.arrancosPorSegundo * mais * dt)
                {
                    _arrancoAte = agora + Random.Range(0.35f, 0.6f);
                    _forcaDoArranco = 1f;
                    _rumo += Random.Range(1.0f, 2.6f) * (Random.value < 0.5f ? -1f : 1f);
                }
                else if (Random.value < _j.paradasPorSegundo * dt)
                {
                    bool bote = _j.Tem(JeitoDaBriga.Bote);
                    _paradaAte = agora + (bote ? Random.Range(0.6f, 1.2f) : Random.Range(0.4f, 1.0f));
                    _boteArmado = bote && Random.value < 0.75f;
                }
            }
            bool arrancando = agora < _arrancoAte, parado = agora < _paradaAte;
            float cansado = Mathf.Lerp(1f, 1f - _j.cansaco, Mathf.Clamp01(Tempo / (_j.limite * 0.5f)));
            float alvo = parado ? 0f : _j.velocidade * cansado * mais * (arrancando ? _j.arranco * _forcaDoArranco : 1f) * (Mergulhado ? 0.6f : 1f);
            _velocidade = Mathf.MoveTowards(_velocidade, alvo, (arrancando ? 8f : 2.5f) * dt);
            Arranco = Mathf.MoveTowards(Arranco, arrancando ? 1f : 0f, 5f * dt);
            _rumo += _giro * dt;

            if (_j.Tem(JeitoDaBriga.Borda))
            {
                // colado na borda: vai pela volta do círculo, corrigindo para ficar perto de 72% do raio
                float r = _peixe.magnitude;
                Vector2 fora = r > 0.001f ? _peixe / r : Vector2.right;
                Vector2 frente = new Vector2(Mathf.Cos(_rumo), Mathf.Sin(_rumo));
                Vector2 tangente = new Vector2(-fora.y, fora.x) * (Vector2.Dot(frente, new Vector2(-fora.y, fora.x)) >= 0f ? 1f : -1f);
                Vector2 quer = (tangente + fora * Mathf.Clamp((0.72f * beira - r) * 4f, -1f, 1f)).normalized;
                _rumo = Mathf.LerpAngle(_rumo * Mathf.Rad2Deg, Mathf.Atan2(quer.y, quer.x) * Mathf.Rad2Deg, 3f * dt) * Mathf.Deg2Rad;
            }
            else if (_peixe.magnitude > beira * 0.8f)
            {
                // perto da beira, o rumo vira para dentro
                float paraDentro = Mathf.Atan2(-_peixe.y, -_peixe.x);
                float k = Mathf.InverseLerp(beira * 0.8f, beira, _peixe.magnitude);
                _rumo = Mathf.LerpAngle(_rumo * Mathf.Rad2Deg, paraDentro * Mathf.Rad2Deg, k * 4f * dt) * Mathf.Deg2Rad;
            }
            // a correnteza leva um pouco o peixe (ele nada contra ela)
            _peixe = DentroDoDisco(_peixe + new Vector2(Mathf.Cos(_rumo), Mathf.Sin(_rumo)) * (_velocidade * dt) + _correnteza * (0.35f * dt), beira);
        }

        static Vector2 DentroDoDisco(Vector2 p, float raio) => p.sqrMagnitude > raio * raio ? p.normalized * raio : p;
    }
}
