using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A morte animada no corpo do jogador e dos NPCs (29/11/2026, a etapa 3 do plano do Mixamo), em cada máquina: o clipe da
    /// morte pelo lado do golpe (<see cref="MortesDoCorpo"/>) tocado no corpo sem o Animator (que fica desligado), saindo da
    /// pose do momento. No fim, o jogador fica na última pose (até renascer); o NPC vira o boneco com física, já deitado.
    /// <para>
    /// O lado: o golpe pelas costas (ou sem direção) cai para a frente; pela frente, de costas; pela direita, para a esquerda;
    /// pela esquerda, para a direita. Com uma parede ou um carro no caminho da queda, ou um degrau, não toca (quem chamou cai
    /// do jeito de antes).
    /// </para>
    /// Roda depois de tudo no quadro (a ordem de execução alta): os scripts que mexem nos ossos (o olhar, as mãos na arma) não
    /// desmancham a pose; e, parado no fim, a pose é posta de novo a cada quadro pelo mesmo motivo.
    /// </summary>
    [DefaultExecutionOrder(32000)]
    public class MorteDoCorpo : MonoBehaviour
    {
        public enum Lado : byte { Frente, Costas, Direita, Esquerda }

        /// <summary>O tempo em que a pose do momento passa para o clipe (s).</summary>
        const float Mistura = 0.25f;

        Animator _animador;
        AnimationClip _clipe;
        float _desde;
        bool _ativa, _segurar, _fimAvisado, _animadorAntes;
        System.Action _noFim;
        Transform[] _ossos;
        Vector3[] _iniPos;
        Quaternion[] _iniRot;

        /// <summary>Tocando, ou parada no fim segurando a pose.</summary>
        public bool Ativa => _ativa;
        public Lado LadoTocado { get; private set; }

        /// <summary>A do corpo deste Animator (criada na primeira vez).</summary>
        public static MorteDoCorpo De(Animator animador)
        {
            if (animador == null) return null;
            if (!animador.TryGetComponent<MorteDoCorpo>(out var m)) m = animador.gameObject.AddComponent<MorteDoCorpo>();
            m._animador = animador;
            return m;
        }

        /// <summary>O lado da queda pelo empurrão do golpe (no mundo; zero: sem direção, cai para a frente).</summary>
        public static Lado LadoDoGolpe(Transform corpo, Vector3 empurrao)
        {
            Vector3 f = corpo.forward;
            f.y = 0f;
            empurrao.y = 0f;
            if (empurrao.sqrMagnitude < 0.0001f || f.sqrMagnitude < 0.0001f) return Lado.Frente;
            float a = Vector3.SignedAngle(f, empurrao, Vector3.up);   // (0: para a frente; 90: para a direita)
            if (Mathf.Abs(a) <= 45f) return Lado.Frente;
            if (Mathf.Abs(a) >= 135f) return Lado.Costas;
            return a > 0f ? Lado.Esquerda : Lado.Direita;   // empurrado para a direita: o golpe veio da esquerda
        }

        /// <summary>
        /// Toca a morte. False sem o clipe ou sem espaço para cair (quem chamou cai do jeito de antes). Com
        /// <paramref name="segurarNoFim"/>, fica na última pose até <see cref="Parar"/>; senão, para no fim. O
        /// <paramref name="noFim"/> é chamado uma vez, com a última pose posta.
        /// </summary>
        public bool Tocar(Lado lado, bool segurarNoFim, System.Action noFim = null)
        {
            var mortes = MortesDoCorpo.Carregar();
            var clipe = mortes != null ? mortes.Clipe(lado) : null;
            if (clipe == null || _animador == null || !Livre(lado)) return false;
            if (_ossos == null)
            {
                var rig = _animador.transform;
                foreach (Transform filho in _animador.transform)
                    if (filho.name.EndsWith("_Rig")) { rig = filho; break; }
                _ossos = rig.GetComponentsInChildren<Transform>(true);
                _iniPos = new Vector3[_ossos.Length];
                _iniRot = new Quaternion[_ossos.Length];
            }
            for (int i = 0; i < _ossos.Length; i++) _ossos[i].GetLocalPositionAndRotation(out _iniPos[i], out _iniRot[i]);
            if (!_ativa) _animadorAntes = _animador.enabled;
            _animador.enabled = false;
            _clipe = clipe;
            LadoTocado = lado;
            _desde = Time.time;
            _segurar = segurarNoFim;
            _noFim = noFim;
            _fimAvisado = false;
            _ativa = true;
            enabled = true;
            return true;
        }

        /// <summary>Para de tocar (o jogador renasceu): o Animator volta como estava.</summary>
        public void Parar()
        {
            if (!_ativa) return;
            _ativa = false;
            _noFim = null;
            if (_animador != null) _animador.enabled = _animadorAntes || _animador.enabled;
        }

        // o caminho da queda livre (do quadril até onde a cabeça chega) e o chão de lá na altura daqui
        bool Livre(Lado lado)
        {
            Transform t = _animador.transform;
            Vector3 f = t.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 0.0001f) return false;
            f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);
            Vector3 queda = lado switch { Lado.Frente => f, Lado.Costas => -f, Lado.Direita => -r, _ => r };
            if (Physics.SphereCast(t.position + Vector3.up * 0.9f, 0.22f, queda, out _, 1.7f, 1, QueryTriggerInteraction.Ignore)) return false;
            Vector3 la = t.position + queda * 1.3f;
            return Physics.Raycast(la + Vector3.up * 1.5f, Vector3.down, out var chao, 3f, 1, QueryTriggerInteraction.Ignore)
                   && Mathf.Abs(chao.point.y - t.position.y) <= 0.45f;
        }

        void LateUpdate()
        {
            if (!_ativa) return;
            if (_clipe == null || _animador == null)
            {
                Parar();
                return;
            }
            float t = Time.time - _desde, fim = _clipe.length;
            _clipe.SampleAnimation(_animador.gameObject, Mathf.Min(t, fim));
            if (t < Mistura)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / Mistura);
                for (int i = 0; i < _ossos.Length; i++)
                {
                    var o = _ossos[i];
                    if (o == null) continue;
                    o.GetLocalPositionAndRotation(out var p, out var q);
                    o.SetLocalPositionAndRotation(Vector3.Lerp(_iniPos[i], p, k), Quaternion.Slerp(_iniRot[i], q, k));
                }
            }
            if (t >= fim && !_fimAvisado)
            {
                _fimAvisado = true;
                var aviso = _noFim;
                _noFim = null;
                if (!_segurar) _ativa = false;   // (o NPC: daqui é a física; o Animator fica desligado)
                aviso?.Invoke();
            }
        }
    }
}
