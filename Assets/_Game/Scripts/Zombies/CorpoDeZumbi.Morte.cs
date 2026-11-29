using UnityEngine;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// A morte animada (29/11/2026, a etapa 3 do plano do Mixamo): o Oco que morre de pé e inteiro, na morte comum (sem perder
    /// a cabeça, sem ser arremessado, sem virar pedra e sem estar correndo), toca a morte do Mixamo no corpo e, no último
    /// quadro, já deitado, vira o corpo com a física de sempre. Pelo lado do tiro: o tiro pelas costas o joga para a frente
    /// ("Oco_Morte_Frente", 3,3 s); pela frente, de costas ("Oco_Morte_Costas", 3 s). O Brutamonte tem uma morte só, de
    /// costas ("Bruta_Morte", 4,6 s), em qualquer tiro que não o arremesse.
    /// <para>
    /// Os clipes são gravados no esqueleto de cada modelo (MontagemDosZumbis.Mixamo.cs) e tocados aqui sem Animator
    /// (<see cref="AnimationClip.SampleAnimation"/> no "Modelo" do corpo, que tem os mesmos caminhos do zumbi), saindo da
    /// pose em que ele morreu (<see cref="MisturaDaMorte"/>). Enquanto toca, as partes ficam cinemáticas e sem colisão.
    /// </para>
    /// <para>
    /// Não toca (cai como antes) quando ele não estava de pé (rastejando, mordendo no chão, na fúria), quando o caminho da
    /// queda bate em algo (uma parede, um carro) ou quando o chão de lá é um degrau. Cada máquina decide sozinha, pelo que
    /// já vai na rede (a direção do tiro e o jeito da morte): nada novo na rede.
    /// </para>
    /// </summary>
    public partial class CorpoDeZumbi
    {
        [Header("A morte animada (a montagem preenche; 29/11/2026)")]
        [Tooltip("Caindo para a frente (o tiro pelas costas), gravada no esqueleto deste modelo. Vazia: só a de costas.")]
        public AnimationClip morteParaFrente;
        [Tooltip("Caindo de costas (o tiro pela frente). No Brutamonte, a morte dele, em todo tiro.")]
        public AnimationClip morteDeCostas;

        /// <summary>O tempo em que a pose da morte passa para o clipe (s).</summary>
        const float MisturaDaMorte = 0.25f;
        /// <summary>De pé: o quadril a pelo menos esta fração da altura de pé.</summary>
        const float DePe = 0.7f;

        AnimationClip _clipeDaMorte;
        float _morteDesde, _quadrilDePe = -1f;
        bool _animando;
        GameObject _raizDosClipes;
        Vector3[] _iniPos;
        Quaternion[] _iniRot;

        /// <summary>Tocando a morte (o corpo ainda sem física).</summary>
        internal bool Animando => _animando;
        /// <summary>(Para os testes) por que a última queda não tocou a morte animada ("" se tocou).</summary>
        internal static string PorQueNaoAnimou = "";

        GameObject RaizDosClipes
        {
            get
            {
                if (_raizDosClipes == null) _raizDosClipes = (transform.Find("Modelo") ?? transform).gameObject;
                return _raizDosClipes;
            }
        }

        /// <summary>A altura do quadril de pé (chamado com os ossos no repouso do prefab, de pé).</summary>
        void ConhecerAAlturaDePe() => _quadrilDePe = transform.InverseTransformPoint(partes[0].transform.position).y;

        /// <summary>
        /// Na queda, com a pose do zumbi já copiada: a morte animada, se ele estava de pé e o caminho da queda está livre.
        /// False: a queda com a física, como antes.
        /// </summary>
        bool ComecarMorteAnimada(Vector3 empurrao)
        {
            Vector3 frente = transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) return Nao("deitado");
            frente.Normalize();
            Vector3 d = empurrao;
            d.y = 0f;
            // o tiro empurra para a frente (veio pelas costas): cai para a frente; senão, de costas
            bool paraFrente = morteParaFrente != null && d.sqrMagnitude > 0.0001f && Vector3.Dot(frente, d) > 0f;
            var clipe = paraFrente ? morteParaFrente : morteDeCostas;
            if (clipe == null) return Nao("sem o clipe");
            Vector3 queda = paraFrente ? frente : -frente;

            // de pé (o que rastejava, mordia no chão ou golpeava o chão cai como antes)
            float quadril = transform.InverseTransformPoint(partes[0].transform.position).y;   // (o osso: o Rigidbody ainda está no pool)
            if (_quadrilDePe <= 0f || quadril < _quadrilDePe * DePe) return Nao($"não estava de pé (o quadril a {quadril:0.00} m; de pé, {_quadrilDePe:0.00})");
            // o caminho da queda livre: do quadril até onde a cabeça chega (~1,9 altura do quadril), na largura do tronco
            float alcance = Mathf.Max(1.2f, _quadrilDePe * 1.9f);
            Vector3 de = transform.position + Vector3.up * _quadrilDePe;
            if (Physics.SphereCast(de, 0.25f, queda, out var bateu, alcance, 1, QueryTriggerInteraction.Ignore))
                return Nao($"a queda bate em {bateu.collider.name} a {bateu.distance:0.00} m");
            // e o chão lá na altura do daqui (nem degrau nem barranco)
            Vector3 la = transform.position + queda * alcance * 0.8f;
            if (!Physics.Raycast(la + Vector3.up * 1.5f, Vector3.down, out var chao, 3f, 1, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(chao.point.y - transform.position.y) > 0.45f) return Nao("o chão de lá é um degrau");

            PorQueNaoAnimou = "";
            _clipeDaMorte = clipe;
            _morteDesde = Time.time;
            _animando = true;
            _comMusculos = false;
            int n = esqueleto.Length;
            if (_iniPos == null || _iniPos.Length != n)
            {
                _iniPos = new Vector3[n];
                _iniRot = new Quaternion[n];
            }
            for (int i = 0; i < n; i++) esqueleto[i].GetLocalPositionAndRotation(out _iniPos[i], out _iniRot[i]);
            foreach (var p in partes)
            {
                p.isKinematic = true;
                p.detectCollisions = false;
                p.interpolation = RigidbodyInterpolation.None;
            }
            return true;
        }

        static bool Nao(string motivo)
        {
            PorQueNaoAnimou = motivo;
            return false;
        }

        // depois das animações do quadro: a pose do clipe (misturada com a da morte no começo); no fim, a física
        void LateUpdate()
        {
            if (!_animando) return;
            if (_clipeDaMorte == null)
            {
                SoltarAMorte();
                return;
            }
            float t = Time.time - _morteDesde, fim = _clipeDaMorte.length;
            _clipeDaMorte.SampleAnimation(RaizDosClipes, Mathf.Min(t, fim));
            if (t < MisturaDaMorte)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / MisturaDaMorte);
                for (int i = 0; i < esqueleto.Length; i++)
                {
                    var o = esqueleto[i];
                    o.GetLocalPositionAndRotation(out var p, out var r);
                    o.SetLocalPositionAndRotation(Vector3.Lerp(_iniPos[i], p, k), Quaternion.Slerp(_iniRot[i], r, k));
                }
            }
            if (t >= fim) SoltarAMorte();
        }

        /// <summary>O fim da morte: deitado, o corpo vira física parada ali (o tempo do corpo conta daqui).</summary>
        void SoltarAMorte()
        {
            _animando = false;
            caiuEm = Time.time;
            LimitesNaPose();
            Musculos(Morte.Desligou);   // (deitado: só o atrito até assentar)
            foreach (var p in partes)
            {
                p.position = p.transform.position;
                p.rotation = p.transform.rotation;
                p.isKinematic = false;
                p.detectCollisions = true;
                p.linearVelocity = Vector3.zero;
                p.angularVelocity = Vector3.zero;
            }
            _passosSemInterpolar = 2;
            enabled = true;
        }
    }
}
