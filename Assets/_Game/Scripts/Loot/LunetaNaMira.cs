using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// (13/12/2026, a Parte C, lote 3, onda 2: o F12, o projeto 11.6) A luneta do mirante da arena: um gatilho no tripé, com a
    /// linha "Olhar pela luneta" na lista do E. Olhando, a câmera do jogador local vai para a ocular, com o zoom da luneta da
    /// sniper (o fovLuneta dela, sem a arma nas mãos), apontando o meio do fundo do fosso; o mouse mexe um pouco (±30° para os
    /// lados, ±15° para cima e para baixo). Sai com o E, o clique direito, andando (o pé a 0,4 m de onde estava) ou levando
    /// dano (quem olha fica vulnerável: é a graça). Só local: nada vai para a rede.
    /// </summary>
    [DefaultExecutionOrder(200)]   // a câmera é posta depois da terceira pessoa (100) e da arma, como a do capô
    public sealed class LunetaNaMira : Interagivel
    {
        /// <summary>A linha da lista do E.</summary>
        public const string Texto = "Olhar pela luneta";
        const float GiroLivre = 30f, InclinacaoLivre = 15f, SaiAndando = 0.4f, Sensibilidade = 0.02f;
        /// <summary>
        /// (16/12/2026, o conserto do Play, D1 da arena) O plano de perto da câmera olhando (m): a ocular, o tubo (1,28 m até o
        /// para-sol), a cabeça de quem olha e o guarda-corpo ficam antes dele e não tapam a vista (antes, tudo preto).
        /// </summary>
        const float PertoDaLente = 1.5f;

        /// <summary>A ocular (o filho "Olho"); o lugar de onde se olha.</summary>
        public Transform olho;
        /// <summary>O lugar (a pedreira): o meio do fundo do fosso é para onde a luneta aponta.</summary>
        public LugarDaParteC lugar;

        static Texture2D _circulo;
        JogadorRede _quem;
        ArmaJogador _arma;
        Vector3 _pe;
        float _vidaAntes, _fovAntes, _nearAntes, _giro, _inclina;
        int _abriuNoQuadro = -1, _fechouNoQuadro = -1;
        Quaternion _base;

        /// <summary>Alguém (o jogador local) olha por esta luneta agora.</summary>
        public bool Olhando => _quem != null;

        public override string Dica(ArmaJogador quem) => Olhando ? null : "[E] " + Texto;

        public override void Usar(ArmaJogador quem) => Abrir(quem);

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            if (Olhando) return;
            lista.Add(new OpcaoDoE { texto = Texto, pronto = false, dono = this, id = 0 });
        }

        public override void UsarOpcao(ArmaJogador quem, int id) => Abrir(quem);

        /// <summary>
        /// Põe a luneta: um filho de 'pai' (a peça do mirante) no 'pe' (o pé do tripé, no quadro da peça), com o gatilho em volta
        /// do tripé e a ocular em 'olho' (no quadro da peça). A malha é da peça (KitDaArena.Luneta).
        /// </summary>
        public static LunetaNaMira Por(Transform pai, Vector3 pe, float giro, Vector3 olho, LugarDaParteC lugar)
        {
            var go = new GameObject("Luneta");
            go.transform.SetParent(pai, false);
            go.transform.SetLocalPositionAndRotation(pe, Quaternion.Euler(0f, giro, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(0.9f, 1.6f, 1.2f);
            var ocular = new GameObject("Olho");
            ocular.transform.SetParent(pai, false);
            ocular.transform.localPosition = olho;
            var l = go.AddComponent<LunetaNaMira>();
            l.olho = ocular.transform;
            l.lugar = lugar;
            return l;
        }

        /// <summary>O jogador local passa a olhar pela luneta (a ação 204 do F1 também).</summary>
        public void Abrir(ArmaJogador quem)
        {
            if (quem == null || quem.rede == null || !quem.rede.IsOwner || quem.rede.cameraMundo == null || olho == null) return;
            if (Olhando || Time.frameCount == _fechouNoQuadro) return;
            _quem = quem.rede;
            _arma = quem;
            _pe = _quem.transform.position;
            _vidaAntes = _quem.Vida != null ? _quem.Vida.Vida.Value : 0f;
            _fovAntes = _quem.cameraMundo.fieldOfView;
            _nearAntes = _quem.cameraMundo.nearClipPlane;
            _abriuNoQuadro = Time.frameCount;
            _giro = _inclina = 0f;
            var alvo = lugar != null ? DesenhoDaArena.EstacaNoMundo(lugar) : olho.position + transform.forward * -10f;
            var dir = alvo - olho.position;
            _base = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : olho.rotation;
            AmbienteDoDia.NaLuneta = true;
            Debug.Log($"[Arena] olhando pela luneta do mirante (o fosso a {dir.magnitude:0} m).");
        }

        /// <summary>Volta para a câmera de sempre.</summary>
        public void Fechar()
        {
            if (!Olhando) return;
            var rede = _quem;
            _quem = null;
            _fechouNoQuadro = Time.frameCount;
            AmbienteDoDia.NaLuneta = false;
            if (rede != null && rede.cameraMundo != null)
            {
                var cam = rede.cameraMundo;
                cam.fieldOfView = _fovAntes;
                cam.nearClipPlane = _nearAntes;
                // na terceira pessoa (a pé, sempre), a câmera dela volta a ser posta no próximo quadro; na primeira, a do olho
                if (!rede.EmTerceiraPessoa)
                {
                    cam.transform.localPosition = Vector3.zero;
                    cam.transform.localRotation = Quaternion.identity;
                }
                if (rede.cameraBracos != null) rede.cameraBracos.enabled = _arma == null || !_arma.NaLuneta;
            }
            _arma = null;
        }

        void OnDisable() => Fechar();

        void Update()
        {
            if (!Olhando) return;
            var rede = _quem;
            if (rede == null || !rede.IsSpawned || rede.cameraMundo == null)
            {
                Fechar();
                return;
            }
            // sai: o E (não o do quadro que abriu), o clique direito, andando ou levando dano
            var teclado = Keyboard.current;
            var mouse = Mouse.current;
            bool e = teclado != null && teclado.eKey.wasPressedThisFrame && Time.frameCount > _abriuNoQuadro;
            bool direito = mouse != null && mouse.rightButton.wasPressedThisFrame;
            var andou = rede.transform.position - _pe;
            andou.y = 0f;
            float vida = rede.Vida != null ? rede.Vida.Vida.Value : _vidaAntes;
            bool dano = vida < _vidaAntes - 0.01f;
            if (e || direito || andou.sqrMagnitude > SaiAndando * SaiAndando || dano)
            {
                Debug.Log($"[Arena] saiu da luneta ({(e ? "o E" : direito ? "o clique direito" : dano ? "levou dano" : "andou")}).");
                Fechar();
                return;
            }
            _vidaAntes = vida;
            // o mouse mexe um pouco, devagar como na luneta (o zoom de 12°)
            if (mouse != null)
            {
                var d = mouse.delta.ReadValue();
                _giro = Mathf.Clamp(_giro + d.x * Sensibilidade, -GiroLivre, GiroLivre);
                _inclina = Mathf.Clamp(_inclina - d.y * Sensibilidade, -InclinacaoLivre, InclinacaoLivre);
            }
        }

        void LateUpdate()
        {
            if (!Olhando || _quem == null || _quem.cameraMundo == null || olho == null) return;
            var cam = _quem.cameraMundo;
            var giro = Quaternion.AngleAxis(_giro, Vector3.up) * _base * Quaternion.AngleAxis(_inclina, Vector3.right);
            cam.transform.SetPositionAndRotation(olho.position, giro);
            cam.fieldOfView = Armas.Dados(TipoDeArma.Sniper).fovLuneta;
            cam.nearClipPlane = Mathf.Max(_nearAntes, PertoDaLente);
            if (_quem.cameraBracos != null && _quem.cameraBracos.enabled) _quem.cameraBracos.enabled = false;
        }

        // o círculo da luneta: transparente no meio, escuro na borda, preto fora (o molde do ArmaJogador.Luneta)
        void OnGUI()
        {
            if (!Olhando || Event.current.type != EventType.Repaint) return;
            if (_circulo == null) _circulo = Circulo();
            float lado = Screen.height;
            var r = new Rect((Screen.width - lado) * 0.5f, 0f, lado, lado);
            GUI.DrawTexture(r, _circulo);
            var preto = Texture2D.blackTexture;
            GUI.DrawTexture(new Rect(0f, 0f, r.x + 1f, Screen.height), preto);
            GUI.DrawTexture(new Rect(r.xMax - 1f, 0f, Screen.width - r.xMax + 1f, Screen.height), preto);
        }

        static Texture2D Circulo()
        {
            const int n = 256;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.33f, 0.47f, d)) * 0.7f, Mathf.InverseLerp(0.465f, 0.475f, d));
                    px[y * n + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Luneta do mirante", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // (o círculo é estático: zera com o domínio; sem a recarga do domínio, a textura velha seria destruída com a cena)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() => _circulo = null;
    }
}
