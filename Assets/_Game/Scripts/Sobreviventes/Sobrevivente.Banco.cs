using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O sobrevivente sentado num carro (28/11/2026, a etapa 2 do Docs/26-O-Ataque-dos-Rebeldes.md: os rebeldes do Cristian
    /// perseguindo a caminhonete). O anfitrião senta (<see cref="SentarNoCarro"/>) e desce (<see cref="DescerDoCarro"/>);
    /// a <see cref="_carroDoBanco"/> e o <see cref="_lugarNoBanco"/> levam isso a todas as máquinas, onde ele fica preso ao
    /// banco no LateUpdate (o quadril no assento, como o jogador: PassageiroDoCarro) e o corpo toca a animação de sentado do
    /// lugar (o parâmetro "Lugar" do controlador: 1 o motorista, 2 os outros), sem os braços da arma. A cápsula sai enquanto
    /// ele está sentado (não empurra o carro). O agente fica desligado; ele não pensa a pé (quem dirige é o
    /// <see cref="World.MotoristaNpc"/>). Morrendo sentado, ele desce antes, do lado da porta, e cai ali.
    /// </summary>
    public partial class Sobrevivente
    {
        /// <summary>O carro em que ele está sentado (o NetworkObjectId; 0, a pé).</summary>
        readonly NetworkVariable<ulong> _carroDoBanco = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        /// <summary>O lugar no carro (0 o motorista, 1 o do lado, 2 e 3 atrás).</summary>
        readonly NetworkVariable<byte> _lugarNoBanco = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>Onde fica o quadril em pé, a partir da raiz (o do prefab do sobrevivente; lido uma vez).</summary>
        static Vector3? _quadrilNaRaiz;
        static readonly int LugarNoCorpoId = Animator.StringToHash("Lugar");

        Carro _carroVistoNoBanco;
        ulong _idVistoNoBanco;
        int _lugarPosto;
        bool? _temLugarNoCorpo;
        RuntimeAnimatorController _controladorDoBanco;
        CapsuleCollider _capsulaDoBanco;
        bool _capsulaTirada;

        /// <summary>Sentado num carro (em todas as máquinas).</summary>
        public bool NoBanco => IsSpawned && _carroDoBanco.Value != 0;
        /// <summary>O lugar em que ele está sentado (vale com <see cref="NoBanco"/>).</summary>
        public int LugarNoBanco => _lugarNoBanco.Value;

        /// <summary>O carro em que ele está sentado, ou null.</summary>
        public Carro CarroDoBanco
        {
            get
            {
                ulong id = IsSpawned ? _carroDoBanco.Value : 0;
                if (id == 0) return null;
                if (id != _idVistoNoBanco || _carroVistoNoBanco == null)
                {
                    _idVistoNoBanco = id;
                    _carroVistoNoBanco = NetworkManager != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) ? no.GetComponent<Carro>() : null;
                }
                return _carroVistoNoBanco;
            }
        }

        static Vector3 QuadrilNaRaiz
        {
            get
            {
                if (_quadrilNaRaiz == null)
                {
                    _quadrilNaRaiz = new Vector3(0f, 0.92f, -0.01f);
                    var sdm = SobreviventesDoMundo.Instancia;
                    if (sdm != null && sdm.prefab != null)
                        foreach (var t in sdm.prefab.GetComponentsInChildren<Transform>(true))
                            if (t.name == "hips") { _quadrilNaRaiz = sdm.prefab.transform.InverseTransformPoint(t.position); break; }
                }
                return _quadrilNaRaiz.Value;
            }
        }

        /// <summary>No anfitrião: senta no lugar do carro (o agente desliga; o lugar fica marcado no carro).</summary>
        public void SentarNoCarro(Carro c, int lugar)
        {
            if (!IsServer || c == null || !c.IsSpawned || _morto.Value || lugar < 0 || lugar >= Carro.Lugares) return;
            if (agente != null && agente.enabled)
            {
                if (agente.isOnNavMesh) agente.ResetPath();
                agente.enabled = false;
            }
            if (NoBanco) CarroDoBanco?.MarcarNpcNoLugar(LugarNoBanco, false);
            _lugarNoBanco.Value = (byte)lugar;
            _carroDoBanco.Value = c.NetworkObjectId;
            c.MarcarNpcNoLugar(lugar, true);
            _mirando.Value = false;
            PresoNoBanco();
        }

        /// <summary>No anfitrião: desce do carro, do lado da porta do lugar dele (no NavMesh perto), e o agente volta.</summary>
        public void DescerDoCarro()
        {
            if (!IsServer || !NoBanco) return;
            var c = CarroDoBanco;
            int lugar = LugarNoBanco;
            Vector3 ponto = transform.position;
            float giro = transform.eulerAngles.y;
            if (c != null)
            {
                c.MarcarNpcNoLugar(lugar, false);
                var saida = c.saidas != null && lugar < c.saidas.Length && c.saidas[lugar] != null ? c.saidas[lugar] : null;
                ponto = saida != null ? saida.position : c.transform.position + c.transform.right * (lugar % 2 == 0 ? -1.6f : 1.6f);
                if (NavMesh.SamplePosition(ponto, out var hit, 3f, NavMesh.AllAreas)) ponto = hit.position;
                else if (Physics.Raycast(ponto + Vector3.up * 2f, Vector3.down, out var chao, 6f, 1, QueryTriggerInteraction.Ignore)) ponto = chao.point;
                giro = c.transform.eulerAngles.y;
            }
            _carroDoBanco.Value = 0;
            transform.SetPositionAndRotation(ponto, Quaternion.Euler(0f, giro, 0f));
            LigarOAgente();
        }

        /// <summary>Em todas as máquinas, no LateUpdate: o quadril no assento, virado como o carro.</summary>
        void PresoNoBanco()
        {
            var c = CarroDoBanco;
            if (c == null || c.assentos == null) return;
            int lugar = LugarNoBanco;
            if (lugar >= c.assentos.Length || c.assentos[lugar] == null) return;
            var banco = c.assentos[lugar];
            transform.SetPositionAndRotation(banco.position - banco.rotation * QuadrilNaRaiz, banco.rotation);
        }

        /// <summary>
        /// Em todas as máquinas (do Update): a animação de sentado do lugar (sem os braços da arma) e a cápsula fora, enquanto
        /// ele está sentado; de pé de novo, tudo volta.
        /// </summary>
        void PoseNoBanco()
        {
            bool sentado = NoBanco && !_caido;
            int lugar = sentado ? (LugarNoBanco == 0 ? 1 : 2) : 0;
            var an = corpo.animador;
            if (_controladorDoBanco != an.runtimeAnimatorController)
            {
                _controladorDoBanco = an.runtimeAnimatorController;
                _temLugarNoCorpo = null;
                _lugarPosto = -1;
            }
            if (_temLugarNoCorpo == null)
            {
                _temLugarNoCorpo = false;
                foreach (var p in an.parameters)
                    if (p.nameHash == LugarNoCorpoId && p.type == AnimatorControllerParameterType.Int) _temLugarNoCorpo = true;
            }
            if (_temLugarNoCorpo == true && lugar != _lugarPosto && !DaEstrada)
            {
                _lugarPosto = lugar;
                an.SetInteger(LugarNoCorpoId, lugar);
                if (an.layerCount > 1) an.SetLayerWeight(1, sentado ? 0f : 1f);
            }
            // (28/11/2026, a etapa 3) sentado e mirando pela janela: os braços com a arma (a camada dos braços), suave
            if (sentado && _temLugarNoCorpo == true && an.layerCount > 1 && !DaEstrada)
            {
                _bracosNoBanco = Mathf.MoveTowards(_bracosNoBanco, _mirando.Value ? 1f : 0f, Time.deltaTime / 0.3f);
                an.SetLayerWeight(1, _bracosNoBanco);
            }
            else _bracosNoBanco = 0f;
            // a cápsula: fora enquanto sentado (a queda a tira de vez)
            if (_capsulaDoBanco == null) _capsulaDoBanco = GetComponent<CapsuleCollider>();
            if (_capsulaDoBanco != null && !_caido && _capsulaTirada != sentado)
            {
                _capsulaTirada = sentado;
                _capsulaDoBanco.enabled = !sentado;
            }
        }

        // no anfitrião, sentado: o carro sumiu (recolhido): de volta ao chão. (28/11/2026, a etapa 3) Os passageiros
        // armados atiram pela janela
        void PensarNoBanco()
        {
            var c = CarroDoBanco;
            if (c == null)
            {
                _carroDoBanco.Value = 0;
                LigarOAgente();
                return;
            }
            _querInclinar = 0;
            _querAgachar = 0;
            _mirandoEm = null;
            if (LugarNoBanco != 0 && !ComBranca && grupo != null && grupo.Hostil) AtirarDaJanela(c, Time.time);
            MirarDoBanco(c);
            AplicarAPose();
        }

        // ------------------------------------------------------------------ o tiro pela janela (28/11/2026, a etapa 3)

        /// <summary>
        /// O giro do tronco sentado, mirando pela janela (de -100 a 100: 1,2° cada, para a direita positivo), do anfitrião.
        /// </summary>
        readonly NetworkVariable<sbyte> _giroNoBanco = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        /// <summary>A chance de mirar nos pneus do carro do alvo, a cada decisão (de 3,5 a 6 s), com ele a menos de 28 m.</summary>
        public const float ChanceDoPneu = 0.2f;
        /// <summary>
        /// Quantos pneus as balas dos NPCs ainda podem furar (-1: sem limite). O ataque dos rebeldes põe 1 a cada tentativa
        /// (um pneu furado a bala deixa a caminhonete andando; o segundo fica para os pregos). Com o limite valendo, a bala só
        /// fura o pneu de um carro com os quatro bons (o teste: furando cedo, qualquer prego depois já quebrava a caminhonete).
        /// </summary>
        public static int PneusQueOTiroAindaFura = -1;
        /// <summary>Os pneus que as balas dos NPCs furaram (para os testes).</summary>
        public static int PneusFuradosPeloTiro;
        /// <summary>Os tiros dados de dentro de um carro (para os testes).</summary>
        public static int TirosPelaJanela;

        float _bracosNoBanco, _giroSuave, _proximaDecisaoDoPneu, _rajadaNoPneuAte;
        JogadorRede _alvoNoBanco;
        int _rodaNaMira = -1;

        /// <summary>O jogador do peito para a visão e a mira: sentado num carro, o osso do peito (visto pela janela).</summary>
        static Vector3 PeitoDoJogador(JogadorRede j) =>
            j.CarroEmQueEsta != null && j.ossoPeito != null ? j.ossoPeito.position : j.transform.position + Vector3.up * 1.3f;

        /// <summary>
        /// De 'de', ele vê o ponto do jogador? O carro em que o jogador está só tapa pela porta (o vidro deixa ver), e o
        /// carro em que ele mesmo está sentado não tapa.
        /// </summary>
        bool VeOJogador(Vector3 de, JogadorRede j, Vector3 ponto)
        {
            var doAlvo = j.CarroEmQueEsta;
            var meu = NoBanco ? CarroDoBanco : null;
            if (doAlvo == null && meu == null) return !Physics.Linecast(de, ponto, MascaraDoCenario, QueryTriggerInteraction.Ignore);
            return Carro.LinhaLivre(de, ponto, MascaraDoCenario, meu, doAlvo);
        }

        // para que lado fica a janela dele (1 a direita, -1 a esquerda), pelo assento
        static float LadoDaJanela(Carro c, int lugar)
        {
            if (c.assentos == null || lugar >= c.assentos.Length || c.assentos[lugar] == null) return lugar % 2 == 0 ? -1f : 1f;
            float x = c.transform.InverseTransformPoint(c.assentos[lugar].position).x;
            return Mathf.Abs(x) < 0.1f ? (lugar % 2 == 0 ? -1f : 1f) : Mathf.Sign(x);
        }

        // o jogador mais perto que ele vê do lado da janela dele (o outro lado do carro fica para quem está lá)
        JogadorRede AlvoDaJanela(Carro c)
        {
            float alcance = Mathf.Lerp(55f, 18f, CicloDoDia.Noite);
            var olho = OlhoAgora;
            var lado = c.transform.right * LadoDaJanela(c, LugarNoBanco);
            JogadorRede melhor = null;
            float menor = alcance * alcance;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.AlvoValido || !j.Criado) continue;
                var peito = PeitoDoJogador(j);
                var para = peito - olho;
                float d2 = para.sqrMagnitude;
                if (d2 >= menor) continue;
                var plano = new Vector3(para.x, 0f, para.z);
                if (plano.sqrMagnitude > 0.01f && Vector3.Angle(lado, plano) > 110f) continue;   // do outro lado do carro
                // (28/11/2026, o teste: de trás, a caçamba tapa o peito de quem vai na cabine; a cabeça aparece pelo vidro)
                j.PontoParaOTiro(olho, MascaraDoCenario, out bool visto, c);
                if (!visto) continue;
                menor = d2;
                melhor = j;
            }
            return melhor;
        }

        // a roda do carro do alvo que ele vê (a mais perto), ou -1
        int RodaAVista(Carro doAlvo)
        {
            var olho = OlhoAgora;
            var meu = CarroDoBanco;
            int melhor = -1;
            float menor = float.MaxValue;
            for (int i = 0; i < Mathf.Min(PneusDoCarro.Quantas, doAlvo.RodasParaOsPregos); i++)
            {
                if (!doAlvo.PneuBomNaRoda(i)) continue;
                var p = doAlvo.MiraNaRoda(i);
                float d2 = (p - olho).sqrMagnitude;
                if (d2 >= menor) continue;
                // (a roda fica embaixo da lataria: a linha não pode cruzar o carro dela)
                if (!Carro.LinhaLivre(olho, p, MascaraDoCenario, meu, null)) continue;
                menor = d2;
                melhor = i;
            }
            return melhor;
        }

        // no anfitrião: o passageiro armado escolhe quem está do lado da janela dele e atira; de vez em quando, nos pneus do
        // carro em que o alvo está
        void AtirarDaJanela(Carro c, float agora)
        {
            if (_recarregando && agora >= _recarregaAte) TerminarRecarga();
            if (agora >= _proximaOlhada)
            {
                _proximaOlhada = agora + Random.Range(0.22f, 0.32f);
                _alvoNoBanco = AlvoDaJanela(c);
                if (_alvoNoBanco != null) grupo.Ver(_alvoNoBanco, _alvoNoBanco.transform.position, this);
            }
            var j = _alvoNoBanco;
            // (o ponto que ele vê agora: o peito, ou a cabeça pelo vidro; os dois carros andando, a cada quadro)
            Vector3 visto = default;
            bool vejo = j != null && j.AlvoValido;
            if (vejo) visto = j.PontoParaOTiro(OlhoAgora, MascaraDoCenario, out vejo, c);
            AtualizarAMira(vejo);
            if (!vejo) return;
            var doAlvo = j.CarroEmQueEsta;
            if (doAlvo != null && agora >= _proximaDecisaoDoPneu)
            {
                _proximaDecisaoDoPneu = agora + Random.Range(3.5f, 6f);
                _rodaNaMira = -1;
                if (PneusQueOTiroAindaFura != 0 && (PneusQueOTiroAindaFura < 0 || doAlvo.PneusRuinsAgora == 0)
                    && Random.value < ChanceDoPneu && (doAlvo.transform.position - transform.position).sqrMagnitude < 28f * 28f)
                    _rodaNaMira = RodaAVista(doAlvo);
                if (_rodaNaMira >= 0) _rajadaNoPneuAte = agora + Random.Range(1.0f, 1.6f);
            }
            Vector3 ponto;
            if (doAlvo != null && _rodaNaMira >= 0 && agora < _rajadaNoPneuAte && doAlvo.PneuBomNaRoda(_rodaNaMira)) ponto = doAlvo.MiraNaRoda(_rodaNaMira);
            else ponto = PontoDaMira(j, visto);
            AtirarNo(j, ponto, agora);
        }

        // no anfitrião: mirando sentado (sem virar o corpo, que fica preso ao banco): o giro do tronco vai para a rede
        void MirarDoBanco(Carro c)
        {
            bool mirando = _mirandoEm.HasValue;
            if (_mirando.Value != mirando) _mirando.Value = mirando;
            sbyte giro = 0;
            if (!mirando) _mirandoDesde = -1f;
            else
            {
                if (_mirandoDesde < 0f) _mirandoDesde = Time.time;
                var para = _mirandoEm.Value - transform.position;
                para.y = 0f;
                var frente = c.transform.forward;
                frente.y = 0f;
                if (para.sqrMagnitude > 0.01f && frente.sqrMagnitude > 0.01f)
                    giro = (sbyte)Mathf.Clamp(Mathf.RoundToInt(Vector3.SignedAngle(frente, para, Vector3.up) / 1.2f), -100, 100);
            }
            if (_giroNoBanco.Value != giro) _giroNoBanco.Value = giro;
        }

        /// <summary>
        /// Em todas as máquinas (do LateUpdate, depois de preso ao banco): o tronco girado para onde ele mira pela janela (a
        /// coluna e o peito, até 120° para cada lado), suave.
        /// </summary>
        void GirarNoBanco()
        {
            float alvo = NoBanco && !_caido && _mirando.Value ? _giroNoBanco.Value * 1.2f : 0f;
            _giroSuave = Mathf.MoveTowards(_giroSuave, alvo, 300f * Time.deltaTime);
            if (Mathf.Abs(_giroSuave) < 0.5f) return;
            if (_coluna == null || _peito == null)
                foreach (var t in corpo.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "spine") _coluna = t;
                    else if (t.name == "chest") _peito = t;
                }
            if (_coluna == null || _peito == null) return;
            var cima = transform.up;
            _coluna.rotation = Quaternion.AngleAxis(_giroSuave * 0.4f, cima) * _coluna.rotation;
            _peito.rotation = Quaternion.AngleAxis(_giroSuave * 0.6f, cima) * _peito.rotation;
        }
    }
}
