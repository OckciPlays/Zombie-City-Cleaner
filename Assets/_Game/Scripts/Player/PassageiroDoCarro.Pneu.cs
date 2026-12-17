using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O pneu nas mãos (05/12/2026, a pedido do Pedro, Docs/29: "ele segura o balde desse jeito, e ele estava fazendo tudo pelo
    /// IK, será que a gente consegue fazer uma posição parecida para o pneu?"). Como o barril do pacote que ele viu: o pneu em
    /// pé na frente da barriga, com a calota para a frente, e as duas mãos dos lados, na banda de rodagem, um pouco acima do
    /// meio, os cotovelos dobrados para fora; andando, ele balança um pouco com os passos. O rig do corpo é Generic (sem o IK
    /// do Animator): a pose é a do violão e do pandeiro (PassageiroDoCarro.NoChao.cs), por cima da animação, em cada máquina
    /// (só o <see cref="InventarioJogador.PneuNasMaos"/> vai pela rede).
    /// </summary>
    public partial class PassageiroDoCarro
    {
        /// <summary>A altura do meio do pneu em pé (m do chão, de pé): a barriga (a lanterna do peito fica acima da borda).</summary>
        public const float AlturaDoPneu = 0.92f;
        /// <summary>O meio do pneu, à frente da raiz do corpo (m).</summary>
        public const float FrenteDoPneu = 0.25f;
        /// <summary>Onde as mãos pegam: graus acima da linha do meio, dos dois lados.</summary>
        const float AnguloDasMaos = 32f;

        // a cabeça da canela de cada perna (o joelho)
        static readonly string[] Joelhos = { "shin.L", "shin.R" };

        bool _pneuAntes;
        float _passoDoPneu;
        Vector3 _pneuAndouDe;
        bool _pneuAndouTem;

        /// <summary>O pneu está nas mãos e a pose dele vale (em pé, fora do carro, sem cair, desmaiar nem dormir).</summary>
        bool PoseDoPneuVale
        {
            get
            {
                var inv = _rede != null && _rede.IsSpawned ? _rede.Inventario : null;
                if (inv == null || !inv.MaosCheias || _rede.animadorCorpo == null || _ossos.Count == 0) return false;
                // (16/12/2026, o teste no Play) sentado no caiaque, o peixe grande vai deitado no barco: some das mãos (subia ao
                // queixo, atravessado acima dos ombros) e volta a elas ao sair
                if (inv.CarregandoPeixe && PassageiroDoCaiaque.Sentado(inv)) return false;
                var vida = _rede.Vida;
                return vida == null || (!vida.Caido.Value && !vida.Desmaiado.Value && !vida.Dormindo.Value);
            }
        }

        // no LateUpdate, fora do carro, depois da animação e do golpe do F1 (que põe os braços da arma escondida)
        void PoseDoPneu()
        {
            var inv = _rede != null ? _rede.Inventario : null;
            var r = inv != null ? inv.CargaNoCorpo : null;   // (16/12/2026: o pneu ou o peixe grande)
            if (!PoseDoPneuVale || r == null || !r.gameObject.activeInHierarchy)
            {
                if (_pneuAntes) PararOPneu(r);
                // (a revisão de 05/12/2026) deitado com o pneu ainda nas mãos (não devia acontecer: dormir derruba ou não deixa),
                // ele some, em vez de ficar de pé no ar sobre o corpo; a pose o mostra de novo quando voltar a valer
                var vida = _rede != null ? _rede.Vida : null;
                if (r != null && r.enabled && inv.MaosCheias && vida != null && (vida.Caido.Value || vida.Desmaiado.Value || vida.Dormindo.Value))
                    r.enabled = false;
                return;
            }
            _pneuAntes = true;
            // (o corpo meio transparente do dono, dentro de casa: o pneu, de outro shader, não fica transparente; ele some, como
            // a mochila e o cigarro: JogadorRede.DesbotarCorpo)
            bool some = _rede.IsOwner && _rede.CorpoDesbotado;
            if (r.enabled == some) r.enabled = !some;

            Vector3 frente = transform.forward, cima = transform.up, direita = transform.right;
            Vector3 raiz = transform.position;
            // a altura vem do quadril (abaixado, o pneu desce junto; andando, sobe e desce com ele), e o resto, da raiz (o
            // quadril balança de um lado para o outro na animação)
            float alturaDoQuadril = _ossos.TryGetValue("hips", out var quadril) ? Vector3.Dot(quadril.position - raiz, cima) : _quadrilNaRaiz.y;
            float baixou = alturaDoQuadril - (_quadrilNaRaiz.y > 0.3f ? _quadrilNaRaiz.y : alturaDoQuadril);

            // andando: o passo balança o pneu (sobe e desce duas vezes por passada, e gira um pouco de um lado para o outro)
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 andou = _pneuAndouTem ? Vector3.ProjectOnPlane(raiz - _pneuAndouDe, cima) : Vector3.zero;
            _pneuAndouDe = raiz;
            _pneuAndouTem = true;
            float velocidade = Mathf.Min(andou.magnitude / dt, 4f);
            _passoDoPneu += velocidade * dt / 1.3f * Mathf.PI * 2f;   // (uma passada a cada 1,3 m)
            float k = Mathf.Clamp01(velocidade / 1.2f);
            float sobe = 0.012f * k * Mathf.Sin(_passoDoPneu * 2f);
            float rola = 3.5f * k * Mathf.Sin(_passoDoPneu);

            var mf = r.GetComponent<MeshFilter>();
            var malha = mf != null ? mf.sharedMesh : null;
            Vector3 centroDaMalha = malha != null ? malha.bounds.center : Vector3.zero;
            // (16/12/2026) o peixe grande: a malha deitada de lado (o X o comprimento, o Y a grossura, o Z a altura do corpo)
            // fica de pé como o pneu (o Z para cima, a grossura para a frente, o comprimento de um lado ao outro); o "raio" é
            // a meia altura dele
            bool peixe = inv.CarregandoPeixe;
            float raio = malha != null ? (peixe ? malha.bounds.extents.z : Mathf.Max(malha.bounds.extents.x, malha.bounds.extents.z)) : 0.3f;
            float metade = malha != null ? malha.bounds.extents.y : 0.1135f;   // (a meia largura do pneu)

            // (05/12/2026, a revisão) agachado, o pneu desce só a metade do que o quadril desceu e vai um pouco para a frente:
            // descendo junto, as coxas e os joelhos o atravessavam. E ele fica acima dos joelhos que estão embaixo dele
            float altura = AlturaDoPneu + sobe + (baixou < 0f ? baixou * 0.5f : baixou);
            float naFrente = FrenteDoPneu + (baixou < 0f ? -baixou * 0.5f : 0f);
            // (16/12/2026, o teste no Play) o peixe grande ficava no quadril, encostado no corpo e na mochila: vai mais para a
            // frente (pela grossura dele) e mais para cima (pela meia altura), com as mãos embaixo na altura da barriga
            if (peixe)
            {
                naFrente += metade * 0.6f;
                altura += raio * 0.5f;
            }
            foreach (var nome in Joelhos)
            {
                if (!_ossos.TryGetValue(nome, out var joelho) || joelho == null) continue;
                Vector3 j = joelho.position - raiz;
                if (Vector3.Dot(j, frente) > naFrente - metade - 0.08f)
                    altura = Mathf.Max(altura, Vector3.Dot(j, cima) + raio + 0.07f);
            }
            Vector3 meio = raiz + cima * Mathf.Max(0.33f, altura) + frente * naFrente;
            var giro = Quaternion.AngleAxis(rola, frente) * Quaternion.LookRotation(cima, frente);   // (o eixo da malha, +Y, para a frente)
            r.transform.SetPositionAndRotation(meio - giro * centroDaMalha, giro);

            // as mãos: dos dois lados, na banda de rodagem, um pouco acima do meio (o pulso por fora dela e um pouco atrás, os
            // dedos dando a volta para a frente), a palma para o meio do pneu, os cotovelos dobrados para fora e para baixo
            Vector3 lado = giro * Vector3.right, alto = giro * Vector3.forward;   // (no plano do pneu: a direita e o cima dele)
            if (Vector3.Dot(lado, direita) < 0f) lado = -lado;
            if (Vector3.Dot(alto, cima) < 0f) alto = -alto;
            if (peixe)
            {
                float largura = Mathf.Min(0.26f, (malha != null ? malha.bounds.extents.x : 0.5f) * 0.6f);
                MaoNoPeixe(".L", -1f, meio, lado, alto, raio, largura, frente, cima, direita);
                MaoNoPeixe(".R", 1f, meio, lado, alto, raio, largura, frente, cima, direita);
                return;
            }
            MaoNoPneu(".L", -1f, meio, lado, alto, raio, frente, cima, direita);
            MaoNoPneu(".R", 1f, meio, lado, alto, raio, frente, cima, direita);
        }

        // uma das mãos na banda de rodagem (s: -1 a esquerda, 1 a direita)
        void MaoNoPneu(string l, float s, Vector3 meio, Vector3 lado, Vector3 alto, float raio, Vector3 frente, Vector3 cima, Vector3 direita)
        {
            float a = AnguloDasMaos * Mathf.Deg2Rad;
            Vector3 paraFora = (lado * (s * Mathf.Cos(a)) + alto * Mathf.Sin(a)).normalized;
            Vector3 pulso = meio + paraFora * (raio + 0.035f) - frente * 0.03f;
            Braco(l, pulso, direita * (s * 0.75f) - cima * 0.55f - frente * 0.35f, -paraFora);
            Mao(l, (frente * 0.9f - paraFora * 0.35f).normalized, -paraFora, 75f);
            Dedos(l, 55f, 35f, 4f);
        }

        // (16/12/2026) uma das mãos embaixo da barriga do peixe grande (s: -1 a esquerda, 1 a direita): a palma para cima, os
        // dedos para a frente, como quem segura uma tora; os cotovelos para baixo e um pouco para fora
        void MaoNoPeixe(string l, float s, Vector3 meio, Vector3 lado, Vector3 alto, float meiaAltura, float largura, Vector3 frente, Vector3 cima, Vector3 direita)
        {
            Vector3 pulso = meio + lado * (s * largura) - alto * (meiaAltura + 0.03f) - frente * 0.05f;
            Braco(l, pulso, direita * (s * 0.6f) - cima * 0.7f - frente * 0.2f, alto);
            Mao(l, frente, alto, 30f);
            Dedos(l, 40f, 30f, 4f);
        }

        void PararOPneu(Renderer r)
        {
            _pneuAntes = false;
            _pneuAndouTem = false;
            // as mãos e os dedos voltam ao repouso (a animação põe o resto)
            foreach (var (osso, rot) in _maosNoRepouso)
                if (osso != null) osso.localRotation = rot;
            if (r != null && !r.enabled) r.enabled = true;
        }
    }
}
