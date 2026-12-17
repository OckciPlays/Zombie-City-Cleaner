using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Vehicles;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// A perseguição do ataque dos rebeldes (28/11/2026, a etapa 2 do Docs/26-O-Ataque-dos-Rebeldes.md; a decisão 2: "2 carros
    /// com 3 em cada... com mais jogadores, um carro a mais"). No anfitrião, na fuga do ataque:
    ///  - <b>os carros</b>: logo depois dos rebeldes a pé, as peruas dos rebeldes (a lataria grafite) param no fim da rua da
    ///    casa, a uns 90 m, atravessadas nas duas mãos, com o motor ligado e 3 rebeldes sentados em cada (o motorista, o do
    ///    lado e um atrás);
    ///  - <b>a perseguição</b>: quando a caminhonete sai do lugar (10 m) ou depois de 25 s, eles arrancam, cada um com o
    ///    <see cref="MotoristaNpc"/> seguindo o rastro dela (os pontos por onde ela passou, a cada 2,5 m), o segundo mais
    ///    atrás. O Capitão avisa;
    ///  - <b>alcançando</b> (29/11/2026): longe, eles correm mais que a caminhonete (MotoristaNpc); e o carro que ficou a mais
    ///    de 80 m atrás, fora da vista de todos, é adiantado no rastro para 45 m dela (<see cref="AdiantarSeFicouLonge"/>);
    ///  - <b>descendo</b>: o carro virado, o motorista morto, preso 3 vezes, quebrado (fervendo, dois pneus), ou parado há
    ///    3 s com um jogador a 30 m (a caminhonete parou): a turma desce e luta a pé, como os outros;
    ///  - <b>desistindo</b>: a caminhonete a menos de 160 m do portão do bunker, eles freiam e ficam (não encaram o bunker); os
    ///    carros e as turmas a mais de 140 m de todos saem.
    /// (28/11/2026, a etapa 3) Os tiros pela janela (Sobrevivente.Banco.cs) e os pregos na pista (LakewoodNaCena.Emboscada.cs);
    /// (a etapa 4) um dos carros bate no Brutamonte e explode (LakewoodNaCena.Brutamonte.cs).
    /// </summary>
    public partial class LakewoodNaCena
    {
        /// <summary>Quantos carros dos rebeldes (mais um com mais de um jogador) e quantos rebeldes em cada.</summary>
        const int CarrosDosRebeldes = 2, RebeldesPorCarro = 3;
        /// <summary>
        /// Os carros param a esta distância da caminhonete, no fim da rua (m), um atrás do outro. (29/11/2026, a pedido: "os
        /// carros estão muito longe": era 90 m; e, longe dela na reta, eles correm mais, MotoristaNpc.VelocidadeParaAlcancar)
        /// </summary>
        const float CarrosNaRua = 68f, EntreOsCarros = 11f;
        /// <summary>A caminhonete a menos disto (m) do portão do bunker: os carros desistem.</summary>
        const float DesistemPertoDoBunker = 160f;

        sealed class CarroDosRebeldes
        {
            public Carro carro;
            public MotoristaNpc motorista;
            public GrupoDeSobreviventes turma;
            public bool desceram, desistiram;
            public float viradoDesde = -1f;
            /// <summary>(28/11/2026, a etapa 4) Até esta hora, a turma que desceu não vai atrás dos jogadores (briga com o Brutamonte).</summary>
            public float semPerseguirAte;
            /// <summary>(29/11/2026) Quando ele foi adiantado fora da vista pela última vez.</summary>
            public float adiantadoEm = -99f;
        }

        /// <summary>
        /// (29/11/2026, a pedido: "os carros estão muito longe, parece que não alcançam a gente") O carro dos rebeldes a mais
        /// disto atrás da caminhonete, pelo rastro (m), fora da vista de todos, é adiantado para <see cref="DistanciaAdiantado"/>
        /// (mais <see cref="EntreOsAdiantados"/> por carro à frente dele na lista), e nunca a menos de
        /// <see cref="LongeDoOutroAdiantado"/> de outra perua.
        /// </summary>
        const float DistanciaParaAdiantar = 80f, DistanciaAdiantado = 45f, EntreOsAdiantados = 25f, LongeDoOutroAdiantado = 20f;
        float _perseguicaoDesde;

        /// <summary>Quantas vezes um carro dos rebeldes foi adiantado nesta tentativa (para os testes).</summary>
        public int CarrosAdiantados { get; private set; }

        readonly List<CarroDosRebeldes> _carrosDosRebeldes = new List<CarroDosRebeldes>();
        readonly List<Vector3> _rastroDaCaminhonete = new List<Vector3>();
        bool _carrosPostos, _perseguicaoComecou;
        float _carrosEm;
        Vector3 _caminhoneteNoComeco;
        bool _temComecoDaCaminhonete;

        /// <summary>Os carros dos rebeldes agora (para os testes).</summary>
        public IEnumerable<Carro> CarrosDosRebeldesAgora
        {
            get { foreach (var c in _carrosDosRebeldes) if (c.carro != null) yield return c.carro; }
        }
        /// <summary>Os rebeldes vivos sentados nos carros (para os testes).</summary>
        public int RebeldesNosCarros
        {
            get
            {
                int n = 0;
                foreach (var c in _carrosDosRebeldes)
                    if (c.turma != null) foreach (var s in c.turma.membros) if (s != null && !s.Morto && s.NoBanco) n++;
                return n;
            }
        }
        /// <summary>A perseguição já começou (para os testes).</summary>
        public bool PerseguicaoComecou => _perseguicaoComecou;
        /// <summary>Os pontos do rastro da caminhonete (para os testes).</summary>
        public int PontosDoRastro => _rastroDaCaminhonete.Count;

        // (na tentativa nova) os carros vêm logo depois dos rebeldes a pé
        void PrepararAPerseguicao()
        {
            RecolherOsCarros();
            _rastroDaCaminhonete.Clear();
            _carrosPostos = false;
            _perseguicaoComecou = false;
            _temComecoDaCaminhonete = false;
            CarrosAdiantados = 0;
            _carrosEm = Time.time + 3.5f;
        }

        // a cada quarto de segundo da fuga
        void AcompanharAPerseguicao(MundoDeLakewood m, Carro c)
        {
            float agora = Time.time;
            _mundoNaPerseguicao = m;
            AcompanharAEmboscada(c);   // (28/11/2026, a etapa 3: a barricada pega fogo, LakewoodNaCena.Emboscada.cs)
            if (c != null)
            {
                var p = c.transform.position;
                if (!_temComecoDaCaminhonete)
                {
                    _temComecoDaCaminhonete = true;
                    _caminhoneteNoComeco = p;
                }
                // (o rastro só depois de ela sair: a entrada da garagem não entra nele, senão os carros iam até lá)
                if (_perseguicaoComecou && (_rastroDaCaminhonete.Count == 0 || Horizontal(p - _rastroDaCaminhonete[_rastroDaCaminhonete.Count - 1]) > 2.5f))
                    if (_rastroDaCaminhonete.Count < 6000) _rastroDaCaminhonete.Add(p);
            }
            if (!_carrosPostos && agora >= _carrosEm) PorOsCarros(m);
            if (_carrosPostos && !_perseguicaoComecou && c != null
                && (Horizontal(c.transform.position - _caminhoneteNoComeco) > 10f || agora > _carrosEm + 25f))
            {
                _perseguicaoComecou = true;
                _perseguicaoDesde = agora;
                foreach (var cr in _carrosDosRebeldes) if (cr.motorista != null && !cr.desceram) cr.motorista.ativo = true;
                if (_carrosDosRebeldes.Count > 0)
                {
                    m.LegendaRpc("Capitão", "Carros atrás de nós! Pisa fundo!", 3.5f);
                    Debug.Log($"[Ataque] A perseguição começou: {_carrosDosRebeldes.Count} carros dos rebeldes atrás da caminhonete.");
                }
            }
            bool pertoDoBunker = c != null && PortaoDoBunker(out var portao) && Horizontal(c.transform.position - portao) < DesistemPertoDoBunker;
            foreach (var cr in _carrosDosRebeldes) CuidarDoCarro(cr, pertoDoBunker);
        }

        // um carro dos rebeldes: descer, ou desistir
        void CuidarDoCarro(CarroDosRebeldes cr, bool pertoDoBunker)
        {
            if (cr.desceram || cr.carro == null || !cr.carro.IsSpawned) return;
            var carro = cr.carro;
            float agora = Time.time;
            if (carro.Virado) { if (cr.viradoDesde < 0f) cr.viradoDesde = agora; }
            else cr.viradoDesde = -1f;
            if (pertoDoBunker && !cr.desistiram && _perseguicaoComecou)
            {
                cr.desistiram = true;
                if (cr.motorista != null) cr.motorista.ativo = false;
                Debug.Log($"[Ataque] Um carro dos rebeldes desistiu perto do bunker ({Horizontal(carro.transform.position - CaminhoneteDaFamiliaPos()):0} m da caminhonete).");
                return;
            }
            if (!_perseguicaoComecou || cr.desistiram) return;
            string porque = null;
            var mot = cr.motorista;
            if (cr.viradoDesde >= 0f && agora - cr.viradoDesde > 2f) porque = "virou";
            else if (mot != null && mot.motorista != null && (mot.motorista.Morto || !mot.motorista.NoBanco)) porque = "o motorista caiu";
            else if (mot != null && mot.Desistiu) porque = "ficou preso";
            else if (carro.Fervendo || PneusRuins(carro) >= 2) porque = "quebrou";
            else if (mot != null && mot.ParadoHa > 3f && GrupoDeSobreviventes.PertoDeUmJogador(carro.transform.position) < 30f) porque = "parou perto de nós";
            if (porque != null)
            {
                Descer(cr, porque);
                return;
            }
            if (AdiantarSeFicouLonge(cr, agora)) return;
            PassarNaFrente(cr, agora);   // (28/11/2026, a etapa 3: os pregos na pista, LakewoodNaCena.Emboscada.cs)
        }

        // (29/11/2026, a pedido: "os carros estão muito longe, parece que não alcançam a gente") o carro que ficou para trás
        // (preso, batido, ou mais lento nas curvas) a mais de DistanciaParaAdiantar da caminhonete, pelo rastro, passa para o
        // rastro a DistanciaAdiantado atrás dela, já andando, se ninguém vê nem onde ele está nem onde ele vai parar. Uma vez a
        // cada 6 s por carro, e não nos primeiros 8 s da perseguição; nem na cena do Brutamonte (o carro tem de passar por
        // ele), nem passando na frente (a manobra cuida)
        bool AdiantarSeFicouLonge(CarroDosRebeldes cr, float agora)
        {
            var mot = cr.motorista;
            var carro = cr.carro;
            if (mot == null || !mot.ativo || mot.investida != null || mot.Fase != MotoristaNpc.Manobra.Seguindo) return false;
            if (agora < cr.adiantadoEm + 6f || agora < _perseguicaoDesde + 8f) return false;
            if (_cenaDoBruto == CenaDoBruto.Brotou || _cenaDoBruto == CenaDoBruto.Investindo || _cenaDoBruto == CenaDoBruto.Bateu) return false;
            var cam = CaminhoneteDaFamilia();
            int n = _rastroDaCaminhonete.Count;
            if (cam == null || n < 8) return false;
            int de = Mathf.Clamp(mot.Indice, 0, n - 1);
            float atras = Horizontal(carro.transform.position - _rastroDaCaminhonete[de]) + Horizontal(cam.transform.position - _rastroDaCaminhonete[n - 1]);
            for (int k = de + 1; k < n; k++) atras += Horizontal(_rastroDaCaminhonete[k] - _rastroDaCaminhonete[k - 1]);
            if (atras < DistanciaParaAdiantar) return false;
            // o lugar novo: no rastro, a DistanciaAdiantado da caminhonete (o segundo carro, EntreOsAdiantados mais atrás:
            // 29/11/2026, o bug 189: com 14 m, o de trás caía colado no da frente, freava e desviava para o lado a 65 km/h)
            float quer = DistanciaAdiantado + Mathf.Max(0, _carrosDosRebeldes.IndexOf(cr)) * EntreOsAdiantados;
            float andou = Horizontal(cam.transform.position - _rastroDaCaminhonete[n - 1]);
            int j = n - 1;
            while (j > de + 4 && andou < quer)
            {
                andou += Horizontal(_rastroDaCaminhonete[j] - _rastroDaCaminhonete[j - 1]);
                j--;
            }
            if (j <= de + 4 || j + 2 >= n) return false;
            var rumo = _rastroDaCaminhonete[j + 2] - _rastroDaCaminhonete[j];
            rumo.y = 0f;
            if (rumo.sqrMagnitude < 0.5f) return false;
            if (!Physics.Raycast(_rastroDaCaminhonete[j] + Vector3.up * 3f, Vector3.down, out var chao, 8f, 1, QueryTriggerInteraction.Ignore)) return false;
            var giro = Quaternion.LookRotation(rumo, Vector3.up);
            if (Physics.CheckBox(chao.point + Vector3.up * 1.15f, new Vector3(1.1f, 0.7f, 2.6f), giro, 1 | (1 << Carro.CamadaVeiculo), QueryTriggerInteraction.Ignore))
                return false;
            // (e longe das outras peruas: nem em cima, nem colado atrás de uma)
            foreach (var outro in _carrosDosRebeldes)
                if (outro != cr && outro.carro != null && outro.carro.IsSpawned && Horizontal(outro.carro.transform.position - chao.point) < LongeDoOutroAdiantado)
                    return false;
            if (VistoPorUmJogador(carro.transform.position) || VistoPorUmJogador(chao.point)) return false;
            float vel = Mathf.Max(8f, cam.Velocidade * 0.9f);
            carro.AdiantarComNpc(chao.point + Vector3.up * 0.55f, giro, vel);
            mot.SeguirDe(j + 1);
            cr.adiantadoEm = agora;
            CarrosAdiantados++;
            Debug.Log($"[Ataque] Um carro dos rebeldes, {atras:0} m atrás, foi adiantado fora da vista para {andou:0} m atrás da caminhonete (a {vel * 3.6f:0} km/h).");
            return true;
        }

        // (29/11/2026) algum jogador vê o ponto: a linha da cabeça até ele livre, até 300 m, a menos de 75° para os lados de
        // onde ele olha (sentado, com o giro da cabeça)
        static bool VistoPorUmJogador(Vector3 p)
        {
            var alvo = p + Vector3.up;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado) continue;
                var olho = j.transform.position + Vector3.up * 1.6f;
                var para = alvo - olho;
                if (para.sqrMagnitude > 300f * 300f) continue;
                // (05/12/2026, a revisão) no veículo, o olhar de verdade: a câmera de trás (desde 05/12/2026 a de começo) gira em
                // volta do carro sem mudar o giro sentado, e o carro dos rebeldes aparecia na frente de quem olhava para trás. Na
                // máquina do anfitrião, a câmera dele; dos outros, o OlharNoVeiculo que eles mandam pela rede
                bool noVeiculo = j.Passageiro != null && j.Passageiro.NoCarro;
                float giro = noVeiculo ? j.OlharNoVeiculo.Value : j.GiroSentado.Value;
                var olhar = j.transform.rotation * Quaternion.Euler(0f, giro, 0f) * Vector3.forward;
                if (j.IsOwner && j.cameraMundo != null) olhar = j.cameraMundo.transform.forward;
                olhar.y = 0f;
                var noChao = para;
                noChao.y = 0f;
                if (noChao.sqrMagnitude > 1f && olhar.sqrMagnitude > 0.01f && Vector3.Angle(olhar, noChao) > 75f) continue;
                if (!Physics.Linecast(olho, alvo, 1, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        static int PneusRuins(Carro c)
        {
            int n = 0;
            var p = c.Pneus;
            for (int i = 0; i < PneusDoCarro.Quantas; i++) if (!p.Tem(i) || p.Furado(i)) n++;
            return n;
        }

        Vector3 CaminhoneteDaFamiliaPos()
        {
            var c = CaminhoneteDaFamilia();
            return c != null ? c.transform.position : _rastroDaCaminhonete.Count > 0 ? _rastroDaCaminhonete[_rastroDaCaminhonete.Count - 1] : Vector3.zero;
        }

        // a turma desce e luta a pé (o carro fica freado, com o motor ligado). Sem 'verOJogador' (a batida no Brutamonte), ela
        // não sai atrás do jogador: briga com o que está perto
        void Descer(CarroDosRebeldes cr, string porque, bool verOJogador = true)
        {
            cr.desceram = true;
            if (cr.motorista != null) cr.motorista.ativo = false;
            if (cr.carro != null && cr.carro.IsSpawned) cr.carro.LigarMotoristaNpc(false);
            if (cr.turma == null) return;
            foreach (var s in cr.turma.membros.ToArray())
                if (s != null && !s.Morto && s.NoBanco) s.DescerDoCarro();
            var alvo = PrimeiroJogador();
            var lider = cr.turma.Lider;
            if (verOJogador && lider != null && alvo != null) cr.turma.Ver(alvo, alvo.transform.position, lider);
            Debug.Log($"[Ataque] Os rebeldes desceram de um carro ({porque}): {cr.turma.Vivos} a pé.");
        }

        // as peruas dos rebeldes no fim da rua, atravessadas nas duas mãos, com 3 sentados em cada
        void PorOsCarros(MundoDeLakewood m)
        {
            _carrosPostos = true;
            var sdm = SobreviventesDoMundo.Instancia;
            var prefab = veiculos != null && veiculos.Length > 0 ? veiculos[0] : null;
            if (sdm == null || sdm.prefab == null || prefab == null) return;
            RuaDaCasa(out var rua, out var aoLongo, out var paraARua);
            int jogadores = 0;
            foreach (var j in JogadorRede.Todos) if (j != null && j.Criado) jogadores++;
            int quantos = CarrosDosRebeldes + (jogadores > 1 ? 1 : 0);
            var rnd = new System.Random(7270 + m.TentativaDoAtaque * 17);
            // (28/11/2026, o teste: a rua faz curva, e em linha reta eles nasciam no mato) pela estrada do mapa, da frente da
            // casa para o lado dos rebeldes
            var caminho = PelaRua(rua, aoLongo, CarrosNaRua + quantos * EntreOsCarros + 40f);
            float maisLonge = 0f;
            for (int i = 0; i < quantos; i++)
            {
                float dist = CarrosNaRua + i * EntreOsCarros, deLado = i % 2 == 0 ? -1.8f : 1.8f;
                if (!LugarDoCarroNaRua(caminho, dist, deLado, out var ponto, out var giro, out float achou))
                {
                    // (sem estrada do mapa perto: em linha reta pela rua, como antes)
                    if (!LugarDoCarro(rua, aoLongo, paraARua, dist, deLado, out ponto)) continue;
                    giro = Quaternion.LookRotation(-aoLongo, Vector3.up);
                    achou = dist;
                }
                maisLonge = Mathf.Max(maisLonge, achou);
                var go = Instantiate(prefab, ponto, giro);
                go.name = "Perua dos rebeldes";
                var carro = go.GetComponent<Carro>();
                if (carro == null) { Destroy(go); continue; }
                carro.ArrumadoDeFabrica();
                go.GetComponent<NetworkObject>().Spawn(true);
                carro.MarcarDosRebeldes();
                var turma = new GrupoDeSobreviventes { cidade = -1, quantos = RebeldesPorCarro };
                Sobrevivente primeiro = null;
                for (int k = 0; k < RebeldesPorCarro; k++)
                {
                    // (o motorista com a pistola; os outros com o rifle e a submetralhadora, as de sucata)
                    var real = k == 0 ? TipoDeArma.Pistola : k == 1 ? TipoDeArma.Rifle : TipoDeArma.Submetralhadora;
                    var arma = SobreviventesDoMundo.ArmaDoCivil(real);
                    var s = Instantiate(sdm.prefab, ponto + giro * Vector3.right * ((k - 1) * 0.6f), giro).GetComponent<Sobrevivente>();
                    s.Preparar(new IdentidadeDoSobrevivente   // (11/12/2026, a Parte C, lote 1: antes do Spawn, sem o aviso da NetworkVariable)
                    {
                        semente = rnd.Next(), arma = arma, roupa = (byte)(rnd.Next(2) == 0 ? 0 : 3), grupo = GrupoDosRebeldes,
                        papel = k == 0 ? PapelDoSobrevivente.Lider : PapelDoSobrevivente.Busca, indice = (byte)(10 + i * 4 + k),
                    });
                    s.grupo = turma;
                    SobreviventesDoMundo.Encher(s, arma);
                    s.GetComponent<NetworkObject>().Spawn(true);
                    turma.membros.Add(s);
                    s.SentarNoCarro(carro, k == 0 ? 0 : k == 1 ? 1 : 2);
                    if (k == 0) primeiro = s;
                }
                var mot = go.AddComponent<MotoristaNpc>();
                mot.carro = carro;
                mot.motorista = primeiro;
                mot.rastro = _rastroDaCaminhonete;
                mot.alvo = CaminhoneteDaFamiliaPos;
                mot.velocidadeDoAlvo = () => { var cc = CaminhoneteDaFamilia(); return cc != null ? cc.Velocidade : 0f; };
                mot.folga = 10f + i * 9f;
                mot.velocidadeMaxima = 19f - i * 0.8f;
                mot.ignorar = CaminhoneteDaFamilia();
                mot.frenteDoAlvo = FrenteDaCaminhonete;   // (28/11/2026, a etapa 3: para passar na frente dela)
                mot.ativo = false;
                carro.LigarMotoristaNpc(true);
                _carrosDosRebeldes.Add(new CarroDosRebeldes { carro = carro, motorista = mot, turma = turma });
            }
            // o caminho até a casa, pela rua (do carro mais longe até a frente da casa): o começo do rastro deles; o da
            // caminhonete vem depois, quando ela sair
            _rastroDaCaminhonete.Clear();
            for (int k = caminho.Count - 1; k >= 0; k--)
                if (DistanciaNoCaminho(caminho, k) <= maisLonge + 4f) _rastroDaCaminhonete.Add(caminho[k]);
            Debug.Log($"[Ataque] Os carros dos rebeldes pararam no fim da rua: {_carrosDosRebeldes.Count}, com {RebeldesNosCarros} sentados (a tentativa {m.TentativaDoAtaque}).");
        }

        // um lugar livre na rua para o carro (o chão embaixo; sem outro carro, poste ou parede em cima): tenta mais à frente
        static bool LugarDoCarro(Vector3 rua, Vector3 aoLongo, Vector3 paraARua, float distancia, float deLado, out Vector3 ponto)
        {
            var giro = Quaternion.LookRotation(-aoLongo, Vector3.up);
            for (int t = 0; t < 8; t++)
            {
                var p = rua + aoLongo * (distancia + t * 6f) + paraARua * deLado;
                if (!Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var chao, 80f, 1, QueryTriggerInteraction.Ignore)) continue;
                var centro = chao.point + Vector3.up * 1.15f;
                if (Physics.CheckBox(centro, new Vector3(1.1f, 0.7f, 2.5f), giro, 1 | (1 << Carro.CamadaVeiculo), QueryTriggerInteraction.Ignore)) continue;
                ponto = chao.point + Vector3.up * 0.55f;
                return true;
            }
            ponto = default;
            return false;
        }

        /// <summary>
        /// Os pontos da rua (no mundo, na altura do asfalto), a partir da estrada do mapa mais perto de <paramref name="de"/>
        /// (até 25 m), para o lado de <paramref name="rumo"/>, até <paramref name="metros"/>; no fim de uma estrada, segue
        /// pela que continua dali (a mais reta). Sem estrada perto, vazio. O primeiro ponto é o mais perto de 'de'.
        /// </summary>
        public List<Vector3> PelaRua(Vector3 de, Vector3 rumo, float metros)
        {
            var lista = new List<Vector3>();
            var estradas = ChaoNoMapa != null ? ChaoNoMapa.Estradas : null;
            if (estradas == null) return lista;
            int e0 = -1, i0 = -1;
            float menor = 25f;
            for (int e = 0; e < estradas.Count; e++)
            {
                var pts = estradas[e].Pontos;
                if (pts == null) continue;
                for (int i = 0; i < pts.Length; i++)
                {
                    var w = OrigemDeLakewood.NoMundo(new Vector3(pts[i].x, 0f, pts[i].y));
                    float d = Horizontal(w - de);
                    if (d < menor) { menor = d; e0 = e; i0 = i; }
                }
            }
            if (e0 < 0) return lista;
            Vector3 P(int e, int i) => OrigemDeLakewood.NoMundo(new Vector3(estradas[e].Pontos[i].x, estradas[e].Alturas[i], estradas[e].Pontos[i].y));
            int n0 = estradas[e0].Pontos.Length;
            int passo;
            if (i0 + 1 < n0 && i0 > 0) passo = Vector3.Dot(P(e0, i0 + 1) - P(e0, i0), rumo) >= 0f ? 1 : -1;
            else passo = i0 == 0 ? 1 : -1;
            lista.Add(P(e0, i0));
            float andou = 0f;
            int ea = e0, ia = i0 + passo;
            var usadas = new List<int> { e0 };
            for (int saltos = 0; saltos < 8 && andou < metros; saltos++)
            {
                for (int i = ia; i >= 0 && i < estradas[ea].Pontos.Length && andou < metros; i += passo)
                {
                    var w = P(ea, i);
                    andou += Horizontal(w - lista[lista.Count - 1]);
                    lista.Add(w);
                }
                if (andou >= metros || lista.Count < 2) break;
                // a estrada que continua do fim desta: o ponto dela mais perto do fim (a menos de 12 m: a ponta, ou o meio,
                // no cruzamento em T), para o lado mais reto; empatando (o T), o lado do rumo pedido. (28/11/2026, o teste:
                // só pela ponta, o caminho parava no primeiro T, a uns 70 m da casa, e os carros nasciam no mato)
                var fim = lista[lista.Count - 1];
                var dir = Vector3.ProjectOnPlane(fim - lista[lista.Count - 2], Vector3.up).normalized;
                var rumoPedido = Vector3.ProjectOnPlane(rumo, Vector3.up).normalized;
                int melhor = -1, inicio = 0, sentido = 1;
                float menorNota = float.MaxValue;
                for (int e = 0; e < estradas.Count; e++)
                {
                    if (usadas.Contains(e)) continue;
                    var pts = estradas[e].Pontos;
                    if (pts == null || pts.Length < 2) continue;
                    int perto = -1;
                    float dPerto = 12f;
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float d = Horizontal(P(e, i) - fim);
                        if (d < dPerto) { dPerto = d; perto = i; }
                    }
                    if (perto < 0) continue;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int prox = perto + s;
                        if (prox < 0 || prox >= pts.Length) continue;
                        var novo = Vector3.ProjectOnPlane(P(e, prox) - P(e, perto), Vector3.up).normalized;
                        float ang = Vector3.Angle(dir, novo);
                        if (ang > 135f) continue;   // (voltar pela mesma)
                        float nota = ang - 40f * Vector3.Dot(novo, rumoPedido);
                        if (nota < menorNota) { menorNota = nota; melhor = e; inicio = prox; sentido = s; }
                    }
                }
                if (melhor < 0) break;
                usadas.Add(melhor);
                ea = melhor;
                ia = inicio;
                passo = sentido;
            }
            return lista;
        }

        // quantos metros do começo do caminho até o ponto k
        static float DistanciaNoCaminho(List<Vector3> c, int k)
        {
            float d = 0f;
            for (int i = 1; i <= k && i < c.Count; i++) d += Horizontal(c[i] - c[i - 1]);
            return d;
        }

        /// <summary>O ponto do caminho a tantos metros do começo e o rumo dele ali (para longe do começo).</summary>
        static bool NoCaminho(List<Vector3> c, float metros, out Vector3 ponto, out Vector3 rumo)
        {
            ponto = default;
            rumo = Vector3.forward;
            if (c == null || c.Count < 2) return false;
            float andou = 0f;
            for (int i = 1; i < c.Count; i++)
            {
                float trecho = Horizontal(c[i] - c[i - 1]);
                var r = Vector3.ProjectOnPlane(c[i] - c[i - 1], Vector3.up);
                if (r.sqrMagnitude > 0.0001f) rumo = r.normalized;
                if (andou + trecho >= metros)
                {
                    ponto = Vector3.Lerp(c[i - 1], c[i], trecho > 0.001f ? (metros - andou) / trecho : 0f);
                    return true;
                }
                andou += trecho;
            }
            return false;
        }

        // um lugar livre para o carro na rua do caminho (a tanto do começo, de lado na mão dele), virado para o começo (a
        // casa); sem lugar, tenta mais à frente. 'achou' é a distância usada
        static bool LugarDoCarroNaRua(List<Vector3> caminho, float metros, float deLado, out Vector3 ponto, out Quaternion giro, out float achou)
        {
            ponto = default;
            giro = Quaternion.identity;
            achou = metros;
            if (caminho == null || caminho.Count < 2) return false;
            // (o caminho mais curto que a distância pedida, a rua acabando: do fim dele para a casa, até 30 m)
            float total = DistanciaNoCaminho(caminho, caminho.Count - 1);
            var tentativas = new List<float>();
            for (float d = metros; d <= total - 3f && tentativas.Count < 8; d += 6f) tentativas.Add(d);
            for (float d = Mathf.Min(metros, total - 3f) - (tentativas.Count > 0 ? 6f : 0f); d >= 30f && tentativas.Count < 14; d -= 6f) tentativas.Add(d);
            foreach (float d in tentativas)
            {
                if (!NoCaminho(caminho, d, out var p, out var rumo)) continue;
                var lado = Vector3.Cross(Vector3.up, rumo);
                p += lado * deLado;
                var g = Quaternion.LookRotation(-rumo, Vector3.up);
                // (o chão: de 3 m acima do asfalto para baixo, para não pegar a copa das árvores)
                if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var chao, 8f, 1, QueryTriggerInteraction.Ignore)) continue;
                var centro = chao.point + Vector3.up * 1.15f;
                if (Physics.CheckBox(centro, new Vector3(1.1f, 0.7f, 2.5f), g, 1 | (1 << Carro.CamadaVeiculo), QueryTriggerInteraction.Ignore)) continue;
                ponto = chao.point + Vector3.up * 0.55f;
                giro = g;
                achou = d;
                return true;
            }
            return false;
        }

        /// <summary>
        /// A rua da casa da família: o meio dela, em frente à caminhonete (o nariz para a garagem, uns 6 m para fora), o rumo
        /// dela para o lado de longe do bunker (de onde os rebeldes vêm) e o rumo da casa para a rua.
        /// </summary>
        void RuaDaCasa(out Vector3 rua, out Vector3 aoLongo, out Vector3 paraARua)
        {
            var casa = CasaDaFamiliaNoMundo();
            bool temPortao = PortaoDoBunker(out var portao);
            if (LugarDaCaminhoneteNaCasa(out var lugar, out float giroDela))
            {
                paraARua = -(Quaternion.Euler(0f, giroDela, 0f) * Vector3.forward);
                rua = lugar + paraARua * 6f;
                aoLongo = Vector3.Cross(Vector3.up, paraARua);
                if (temPortao && Horizontal(rua + aoLongo * 50f - portao) < Horizontal(rua - aoLongo * 50f - portao)) aoLongo = -aoLongo;
                return;
            }
            aoLongo = temPortao ? casa - portao : Vector3.forward;
            aoLongo.y = 0f;
            aoLongo = aoLongo.sqrMagnitude > 1f ? aoLongo.normalized : Vector3.forward;
            paraARua = Vector3.Cross(aoLongo, Vector3.up);
            rua = casa;
        }

        // as turmas que desceram dos carros pensam como os rebeldes a pé; os carros e as turmas longe de todos saem
        void PensarAsTurmas()
        {
            foreach (var cr in _carrosDosRebeldes)
            {
                if (!cr.desceram || cr.turma == null || cr.turma.Vivos == 0) continue;
                // (28/11/2026, a etapa 4: a turma que bateu no Brutamonte briga com ele, e não vai atrás de quem foge)
                if (Time.time < cr.semPerseguirAte) cr.turma.Pensar();
                else PensarOGrupo(cr.turma);
            }
        }

        // (contar ao Gus, ou de tempos em tempos) os carros e as turmas a mais de 140 m de todos saem
        void RecolherOsCarrosLonge()
        {
            for (int i = _carrosDosRebeldes.Count - 1; i >= 0; i--)
            {
                var cr = _carrosDosRebeldes[i];
                var onde = cr.carro != null ? cr.carro.transform.position : cr.turma != null ? cr.turma.Centro : Vector3.zero;
                bool turmaLonge = cr.turma == null || cr.turma.Vivos == 0 || GrupoDeSobreviventes.PertoDeUmJogador(cr.turma.Centro) > RebeldesLonge;
                // (28/11/2026, a etapa 4: o carro pegando fogo ou queimado fica até 260 m; a fumaça dele se vê de longe)
                float longe = cr.carro != null && cr.carro.Queima != Carro.SemFogo ? CenaLonge : RebeldesLonge;
                if (GrupoDeSobreviventes.PertoDeUmJogador(onde) <= longe || !turmaLonge) continue;
                RecolherOCarro(cr, false);
                _carrosDosRebeldes.RemoveAt(i);
            }
        }

        // todos os carros e as turmas saem (o checkpoint, o fim da fase)
        void RecolherOsCarros()
        {
            foreach (var cr in _carrosDosRebeldes) RecolherOCarro(cr, true);
            _carrosDosRebeldes.Clear();
        }

        static void RecolherOCarro(CarroDosRebeldes cr, bool todos)
        {
            if (cr.turma != null)
            {
                foreach (var s in cr.turma.membros.ToArray())
                {
                    if (s == null || (!todos && s.Morto)) continue;
                    var no = s.GetComponent<NetworkObject>();
                    if (no != null && no.IsSpawned) no.Despawn(true);
                }
                cr.turma.membros.Clear();
            }
            if (cr.carro != null && cr.carro.IsSpawned) cr.carro.NetworkObject.Despawn(true);
        }
    }
}
