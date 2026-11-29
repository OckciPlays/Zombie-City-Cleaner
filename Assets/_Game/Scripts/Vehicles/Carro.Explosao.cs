using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Vehicles
{
    /// <summary>
    /// O carro que pega fogo e explode (28/11/2026, a etapa 4 do Docs/26-O-Ataque-dos-Rebeldes.md, a pedido: "O carro deles
    /// poderia bater em um brutamonte... poderia explodir o carro deles"):
    ///  - <b>a batida forte</b> (<see cref="BaterForte"/>, no anfitrião): o carro quase para e empina, o radiador se acaba (e
    ///    vaza), e o motor pega fogo; o estrondo do metal e a poeira para todos;
    ///  - <b>o motor pegando fogo</b> (<see cref="MotorEmChamas"/>): a fumaça escura e as chamas saindo da frente;
    ///  - <b>a explosão</b> (<see cref="Explodir"/>): a explosão geral (<see cref="ConstrucoesNoMundo.Explodir"/>, com os
    ///    números do carro: o fogo, o dano, o clarão e o barulho), o carro pula e gira, e fica <see cref="Queimado"/>: a lataria
    ///    preta, os pneus rasgados, as peças do motor perdidas e o tanque vazio (não anda nem acende mais); as chamas por uns
    ///    35 s e a fumaça por mais 2 min.
    /// O estado vai pela rede (<see cref="_queima"/>): quem chega depois vê o carro queimado. Hoje só o carro dos rebeldes que
    /// bate no Brutamonte (World/LakewoodNaCena.Brutamonte.cs) passa por isso.
    /// </summary>
    public partial class Carro
    {
        /// <summary>O estado do fogo no carro: nenhum, o motor pegando fogo, queimado (explodiu).</summary>
        public const byte SemFogo = 0, MotorEmChamas = 1, Queimado = 2;
        /// <summary>Quanto tempo as chamas ficam depois da explosão, e a fumaça depois delas (s).</summary>
        const float ChamasDoQueimado = 35f, FumacaDoQueimado = 120f;
        /// <summary>A cor do carro queimado (o preto da lataria e do resto).</summary>
        static readonly Color CorDoQueimado = new Color(0.075f, 0.068f, 0.062f);

        readonly NetworkVariable<byte> _queima = new(SemFogo, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        byte _queimaVista;
        ParticleSystem _fumacaDoCarro;
        GameObject _chamasDoMotor, _chamasDoCarro;
        float _chamasAte = -1f, _fumacaAte = -1f;
        bool _temCaixaDoCarro;
        Vector3 _minDoCarro, _maxDoCarro;

        /// <summary>O fogo no carro agora (<see cref="SemFogo"/>, <see cref="MotorEmChamas"/> ou <see cref="Queimado"/>).</summary>
        public byte Queima => IsSpawned ? _queima.Value : SemFogo;
        /// <summary>O carro explodiu e ficou queimado.</summary>
        public bool EstaQueimado => Queima == Queimado;

        /// <summary>
        /// No anfitrião: uma batida forte de frente, a <paramref name="kmh"/> (o Brutamonte): o carro quase para e empina, o
        /// radiador se acaba e o motor pega fogo. Um golpe depois (o carro já parado) só sacode e soa de novo.
        /// </summary>
        public void BaterForte(Vector3 ponto, float kmh)
        {
            if (!IsServer || !IsSpawned || EstaQueimado) return;
            if (Simula && !_corpo.isKinematic)
            {
                _corpo.linearVelocity = _corpo.linearVelocity * 0.12f + Vector3.up * Mathf.Clamp(kmh / 30f, 0.5f, 2.2f);
                _corpo.angularVelocity += transform.right * Mathf.Clamp(kmh / 25f, 0.6f, 2.4f) + transform.up * Random.Range(-0.8f, 0.8f);
            }
            var p = _pecas.Value;
            if (p.Tem(PecasDoMotor.Radiador) && p.radiador > 0)
            {
                p.radiador = 0;
                _pecas.Value = p;
                if (!RadiadorVazando) ComecarAVazar();
            }
            if (_queima.Value == SemFogo) _queima.Value = MotorEmChamas;
            BateuForteRpc(ponto);
        }

        [Rpc(SendTo.Everyone)]
        void BateuForteRpc(Vector3 ponto)
        {
            var batida = SomDoCarro.Batida(10f);
            Efeitos.Som(batida != null ? batida : Efeitos.SocoParede, ponto, 1f, true, 80f);
            Efeitos.Impacto(ponto, -transform.forward);
            float chao = transform.position.y;
            if (Physics.Raycast(ponto, Vector3.down, out var h, 3f, 1, QueryTriggerInteraction.Ignore)) chao = h.point.y;
            Efeitos.GolpeNoChao(new Vector3(ponto.x, chao, ponto.z), 0.55f);
        }

        /// <summary>
        /// No anfitrião: o carro explode. A explosão geral sai do meio dele (com os números do carro), ele pula e gira, e fica
        /// queimado (não anda nem acende mais). <paramref name="autor"/>: quem causou (o XP e a autoria do dano), ou null.
        /// </summary>
        public void Explodir(JogadorRede autor = null)
        {
            if (!IsServer || !IsSpawned || EstaQueimado) return;
            _queima.Value = Queimado;
            LigarMotoristaNpc(false);
            // (o que fica: a lataria. As peças do motor e os pneus se perdem, e o tanque se foi)
            _pecas.Value = PecasDoMotor.Com(0, 0, 0);
            var pn = _pneus.Value;
            for (int i = 0; i < PneusDoCarro.Quantas; i++)
                if (pn.Tem(i)) { pn[i] = 0; PararDeMurchar(i); }
            _pneus.Value = pn;
            _gasolina.Value = 0f;
            if (Simula && !_corpo.isKinematic)
            {
                _corpo.AddForce(Vector3.up * 5.5f + Random.insideUnitSphere * 1.2f, ForceMode.VelocityChange);
                _corpo.AddTorque(new Vector3(Random.Range(-2f, 2f), Random.Range(-1f, 1f), Random.Range(-2.5f, 2.5f)), ForceMode.VelocityChange);
            }
            var centro = transform.TransformPoint(new Vector3(0f, 0.9f, 0.4f));
            Vector3 chao = transform.position;
            if (Physics.Raycast(centro, Vector3.down, out var h, 4f, 1, QueryTriggerInteraction.Ignore)) chao = h.point;
            ConstrucoesNoMundo.Instancia?.Explodir(centro, chao, ConstrucoesNoMundo.DoCarro, autor, _corpo);
        }

        // ------------------------------------------------------------------ o que cada máquina vê (do Update)

        void AcompanharAQueima()
        {
            byte q = _queima.Value;
            float agora = Time.time;
            if (q != _queimaVista)
            {
                _queimaVista = q;
                if (q >= MotorEmChamas)
                {
                    MedirOCarro();
                    if (_fumacaDoCarro == null) _fumacaDoCarro = CriarAFumaca();
                    if (_chamasDoMotor == null) _chamasDoMotor = Chamas(new Vector3(0f, AlturaDoCapo, _maxDoCarro.z - 0.75f), 0.8f, 6f);
                }
                if (q == Queimado)
                {
                    Carbonizar();
                    if (_chamasDoCarro == null) _chamasDoCarro = Chamas(new Vector3(0f, _minDoCarro.y + (_maxDoCarro.y - _minDoCarro.y) * 0.62f, (_minDoCarro.z + _maxDoCarro.z) * 0.5f), 1.7f, 13f);
                    if (_chamasDoMotor != null) _chamasDoMotor.transform.localScale = Vector3.one * 1.4f;
                    _chamasAte = agora + ChamasDoQueimado;
                    _fumacaAte = _chamasAte + FumacaDoQueimado;
                    // (a coluna de fumaça preta, alta e grossa: quem fugiu a vê de longe, olhando para trás)
                    if (_fumacaDoCarro != null)
                    {
                        var e = _fumacaDoCarro.emission;
                        e.rateOverTime = 24f;
                        var m = _fumacaDoCarro.main;
                        m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
                        m.startSize = new ParticleSystem.MinMaxCurve(1.5f, 2.6f);
                        m.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
                        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.06f, 0.055f, 0.05f, 0.75f), new Color(0.14f, 0.13f, 0.12f, 0.65f));
                        m.maxParticles = 300;
                    }
                }
            }
            if (q != Queimado) return;
            // as chamas apagam, e depois a fumaça
            if (_chamasAte > 0f && agora > _chamasAte)
            {
                _chamasAte = -1f;
                Apagar(_chamasDoMotor);
                Apagar(_chamasDoCarro);
                _chamasDoMotor = _chamasDoCarro = null;
                if (_fumacaDoCarro != null)
                {
                    var e = _fumacaDoCarro.emission;
                    e.rateOverTime = 7f;
                }
            }
            if (_fumacaAte > 0f && agora > _fumacaAte && _fumacaDoCarro != null)
            {
                _fumacaAte = -1f;
                _fumacaDoCarro.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // a caixa do carro (no espaço dele), pela carroceria: onde ficam o capô e a cabine
        void MedirOCarro()
        {
            if (_temCaixaDoCarro) return;
            _temCaixaDoCarro = true;
            _minDoCarro = new Vector3(-0.9f, 0.2f, -2.2f);
            _maxDoCarro = new Vector3(0.9f, 1.5f, 2.2f);
            var mf = carroceria != null ? carroceria.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return;
            var b = mf.sharedMesh.bounds;
            var min = Vector3.one * float.MaxValue;
            var max = Vector3.one * float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var canto = new Vector3((i & 1) != 0 ? b.max.x : b.min.x, (i & 2) != 0 ? b.max.y : b.min.y, (i & 4) != 0 ? b.max.z : b.min.z);
                var l = transform.InverseTransformPoint(carroceria.transform.TransformPoint(canto));
                min = Vector3.Min(min, l);
                max = Vector3.Max(max, l);
            }
            _minDoCarro = min;
            _maxDoCarro = max;
        }

        float AlturaDoCapo => _minDoCarro.y + (_maxDoCarro.y - _minDoCarro.y) * 0.5f;

        GameObject Chamas(Vector3 local, float tamanho, float luz)
        {
            var cm = ConstrucoesNoMundo.Instancia;
            if (cm == null || cm.materialDoFogo == null) return null;
            var fogo = ConstrucoesNoMundo.Fogo(transform, local, cm.materialDoFogo, tamanho, luz, true, gameObject.layer);
            fogo.name = "Fogo no carro";
            return fogo;
        }

        static void Apagar(GameObject fogo)
        {
            if (fogo == null) return;
            foreach (var ps in fogo.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (var l in fogo.GetComponentsInChildren<Light>()) l.enabled = false;
            foreach (var a in fogo.GetComponentsInChildren<AudioSource>()) a.Stop();
            Destroy(fogo, 2f);
        }

        // a fumaça escura subindo da frente (a nuvem macia dos golpes do Brutamonte, escurecida)
        ParticleSystem CriarAFumaca()
        {
            var go = new GameObject("Fumaça do carro") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, AlturaDoCapo + 0.2f, _maxDoCarro.z - 0.9f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 2f * Mathf.PI);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.1f, 0.095f, 0.09f, 0.7f), new Color(0.2f, 0.19f, 0.18f, 0.6f));
            main.gravityModifier = -0.04f;
            main.maxParticles = 220;
            var emissao = ps.emission;
            emissao.rateOverTime = 9f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 14f;
            forma.radius = 0.4f;
            forma.rotation = new Vector3(-90f, 0f, 0f);
            var cresce = ps.sizeOverLifetime;
            cresce.enabled = true;
            cresce.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 3.2f));
            var gira = ps.rotationOverLifetime;
            gira.enabled = true;
            gira.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var cor = ps.colorOverLifetime;
            cor.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.75f, 0.1f), new GradientAlphaKey(0.4f, 0.55f), new GradientAlphaKey(0f, 1f) });
            cor.color = g;
            var render = go.GetComponent<ParticleSystemRenderer>();
            var material = Efeitos.MaterialDaNuvem;
            if (material != null) render.sharedMaterial = material;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
            return ps;
        }

        // o carro queimado: tudo preto e fosco (a lataria, as rodas, por dentro), as luzes apagadas
        void Carbonizar()
        {
            var bloco = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    r.GetPropertyBlock(bloco, i);
                    bloco.SetColor("_BaseColor", CorDoQueimado);
                    bloco.SetColor("_Color", CorDoQueimado);
                    bloco.SetColor("_EmissionColor", Color.black);
                    bloco.SetFloat("_Smoothness", 0.06f);
                    bloco.SetFloat("_Glossiness", 0.06f);
                    r.SetPropertyBlock(bloco, i);
                }
            }
            if (farois != null) foreach (var f in farois) if (f != null) f.enabled = false;
            if (luzDoPainel != null) luzDoPainel.enabled = false;
            if (luzDoTeto != null) luzDoTeto.enabled = false;
        }
    }
}
