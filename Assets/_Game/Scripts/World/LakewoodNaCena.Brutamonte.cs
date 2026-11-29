using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O Brutamonte no caminho do ataque dos rebeldes (28/11/2026, a etapa 4 do Docs/26-O-Ataque-dos-Rebeldes.md, a pedido: "O
    /// carro deles poderia bater em um brutamonte, onde começaria a brigar com eles, poderia explodir o carro deles o brutamonte e
    /// encher de zumbi ao redor deles"). No anfitrião, na fuga:
    ///  - <b>onde</b>: dois lugares na rota da emboscada (o trecho mais reto perto de 31% e de 69% dela, longe das armadilhas);
    ///    vale o primeiro em que um carro dos rebeldes vem atrás da caminhonete (a menos de 130 m);
    ///  - <b>o Brutamonte brota</b> na beira da rua, do lado da mão da caminhonete, com ela a uns 75 m: a terra abre à vista de
    ///    quem foge, e o Capitão avisa. Por uns segundos ele não trava em ninguém (olha em volta; um tiro no olho ainda o faz
    ///    travar). Os carros não passam na frente da caminhonete perto dele;
    ///  - <b>a batida</b>: a caminhonete passa, ele dá uns passos para a rua, e o carro dos rebeldes que vem atrás (o motorista
    ///    de olho nela) vai reto nele (<see cref="MotoristaNpc.investida"/>): o carro quase para e empina, o motor pega fogo
    ///    (<see cref="Carro.BaterForte"/>), a turma se machuca e desce para brigar com ele (sem ir atrás da caminhonete por uns
    ///    14 s). Ele leva o dano da batida no casco, fica tonto 1 s e entra na fúria virado para o carro;
    ///  - <b>a explosão</b>: no segundo golpe da fúria perto do carro (o primeiro o sacode), uns 2,4 s depois da batida, ou 6 s
    ///    depois dela (o fogo chegando ao tanque), o carro explode (<see cref="Carro.Explodir"/>) e fica queimado. (28/11/2026, o
    ///    teste: no terceiro golpe, 5,4 s depois, a caminhonete já estava a 137 m e quase não se via);
    ///  - <b>os zumbis</b>: o barulho chama os de perto, e duas levas de Ocos (11, mais 2 por jogador a mais) chegam em volta
    ///    deles, de 24 a 34 m, pelos lados de trás, de fora da rua e do outro lado, atrás dos rebeldes que sobraram (ou para ver
    ///    o carro queimando). Nenhuma leva vem pela frente, por onde a caminhonete foge.
    /// O NavMesh em volta do lugar (uma área parada de 110 m, NavMeshDoMundo.Ancorar) é pedido com a caminhonete a 260 m dele: a
    /// dos jogadores vai com eles, e a cena acontece atrás da caminhonete, já longe. Ela sai quando a cena acaba e ninguém está
    /// a menos de 260 m (e o carro queimado também só sai assim: a fumaça dele se vê de longe).
    /// No checkpoint, o Brutamonte e os zumbis saem com os outros (ZombieManager.RecolherTodos), e a cena se arma de novo.
    /// </summary>
    public partial class LakewoodNaCena
    {
        /// <summary>Os lugares do Brutamonte na rota (a fração dela; o trecho mais reto perto de cada um).</summary>
        static readonly float[] LugaresDoBrutamonte = { 0.31f, 0.69f };
        /// <summary>
        /// Ele brota com a caminhonete a esta distância do lugar (m, pela rota), se um carro dos rebeldes vem até 130 m atrás
        /// dela (28/11/2026, o teste: com 70 m, um carro que ficou para trás não contava, e ele não brotava). Ele fica distraído
        /// (sem travar em ninguém) o tempo de o carro chegar.
        /// </summary>
        const float BrotaComACaminhoneteA = 75f, CarroAtrasParaBrotar = 130f, DistraidoAoBrotar = 20f;
        /// <summary>Com o carro a esta distância dele (m), e a caminhonete já tendo passado, o carro vai em cima dele.</summary>
        const float InvesteDe = 34f;
        /// <summary>A explosão: no segundo golpe da fúria (o Brutamonte tonto 1 s antes dela), ou tantos segundos depois da batida.</summary>
        const float ExplodeDepoisDaBatida = 6f, TontoDaBatida = 1f;
        const int GolpesQueExplodem = 2;
        /// <summary>O carro queimado e o NavMesh do lugar saem com todos os jogadores mais longe que isto (m).</summary>
        const float CenaLonge = 260f;
        /// <summary>Os Ocos que chegam pelo barulho (as duas levas; mais 2 por jogador a mais) e quando vem a segunda (s).</summary>
        const int OcosPeloBarulho = 11;
        const float SegundaLevaDepois = 6f;
        /// <summary>O NavMesh parado em cima do lugar: o lado da área (m) e a que distância da caminhonete (pela rota) ele é pedido.</summary>
        const float LadoDaAncora = 110f, AncoraAntes = 260f;

        readonly object _ancoraDoBruto = new object();
        bool _ancorado;
        Vector3 _ondeDaAncora;

        /// <summary>Em que ponto a cena do Brutamonte está.</summary>
        public enum CenaDoBruto : byte { Esperando, Brotou, Investindo, Bateu, Explodiu, Acabou }

        CenaDoBruto _cenaDoBruto = CenaDoBruto.Acabou;
        readonly List<float> _lugaresDoBruto = new List<float>();
        int _lugarDoBruto, _geracaoDoBruto, _golpesVistosDoBruto, _golpesNoCarro;
        float _metrosDoBruto, _ladoDoBruto = 1f, _cenaDesde, _bateuEm, _segundaLevaEm = -1f, _proximaContaDoBruto;
        Vector3 _ruaDoBruto, _rumoDoBruto, _ondeExplodiu;
        Zumbi _bruto;
        CarroDosRebeldes _carroDaBatida;

        /// <summary>Em que ponto a cena do Brutamonte está (para os testes).</summary>
        public CenaDoBruto CenaDoBrutamonte => _cenaDoBruto;
        /// <summary>O Brutamonte da cena, vivo (para os testes; null sem ele).</summary>
        public Zumbi BrutamonteDaCena => BrutoVivo ? _bruto : null;
        /// <summary>O carro que bateu nele (para os testes).</summary>
        public Carro CarroDaBatida => _carroDaBatida?.carro;
        /// <summary>O lugar dele na rota (m da casa), os que sobraram e a velocidade da batida (para os testes).</summary>
        public float MetrosDoBrutamonte => _metrosDoBruto;
        public int LugaresDoBrutamonteNaRota => _lugaresDoBruto.Count;
        public float KmhDaBatida { get; private set; }
        /// <summary>Quantos Ocos vieram pelo barulho nesta tentativa (para os testes).</summary>
        public int OcosDoBarulho { get; private set; }

        bool BrutoVivo => _bruto != null && _bruto.isActiveAndEnabled && !_bruto.Morto && _bruto.Geracao == _geracaoDoBruto
                          && _bruto.tipo == TipoDeZumbi.Brutamonte;

        // (na tentativa nova, depois da emboscada: a rota é a dela) os lugares do Brutamonte
        void ArmarOBrutamonte()
        {
            SoltarAInvestida();
            _cenaDoBruto = CenaDoBruto.Acabou;
            _bruto = null;
            _carroDaBatida = null;
            _segundaLevaEm = -1f;
            _golpesNoCarro = 0;
            _lugaresDoBruto.Clear();
            _lugarDoBruto = 0;
            KmhDaBatida = 0f;
            OcosDoBarulho = 0;
            var rota = RotaDaEmboscada;
            if (rota == null || rota.Count < 3) return;
            float total = DistanciaNoCaminho(rota, rota.Count - 1);
            foreach (float f in LugaresDoBrutamonte)
            {
                float m = MaisReto(rota, total * f, 50f, total);
                // (longe das armadilhas: desviando delas, o carro não pega o Brutamonte, e uma cena não se mistura com a outra)
                if (Mathf.Abs(m - MetrosDosPregos) < 80f || Mathf.Abs(m - MetrosDaBarricada) < 90f || Mathf.Abs(m - MetrosDasLatas) < 90f) continue;
                _lugaresDoBruto.Add(m);
            }
            if (_lugaresDoBruto.Count == 0)
            {
                Debug.Log("[Ataque] O Brutamonte: sem lugar na rota longe das armadilhas; nesta tentativa ele não aparece.");
                return;
            }
            _metrosDoBruto = _lugaresDoBruto[0];
            _cenaDoBruto = CenaDoBruto.Esperando;
            Debug.Log($"[Ataque] O Brutamonte espera na rota: a {string.Join(" e a ", _lugaresDoBruto.ConvertAll(x => x.ToString("0")))} m da casa (de {total:0} m).");
        }

        // a cada quadro da fuga (a batida não pode passar entre duas contas de 0,25 s)
        void AcompanharOBrutamonte(MundoDeLakewood m, Carro c)
        {
            if (_cenaDoBruto == CenaDoBruto.Acabou) return;
            float agora = Time.time;
            switch (_cenaDoBruto)
            {
                case CenaDoBruto.Esperando:
                {
                    if (c == null || !_perseguicaoComecou || agora < _proximaContaDoBruto) return;
                    _proximaContaDoBruto = agora + 0.2f;
                    float naRota = MetrosNaRota(c.transform.position, out float fora);
                    // (o NavMesh em volta do lugar, montado antes de a caminhonete chegar: a cena continua depois que ela passa)
                    if (fora < 25f && naRota > _metrosDoBruto - AncoraAntes) AncorarNoLugarDoBruto();
                    if (fora > 25f || naRota < _metrosDoBruto - BrotaComACaminhoneteA) return;
                    // (passou da janela sem um carro dos rebeldes atrás: o próximo lugar)
                    if (naRota > _metrosDoBruto - 30f || !CarroAtras(c, CarroAtrasParaBrotar))
                    {
                        if (naRota > _metrosDoBruto - 30f) ProximoLugarDoBruto("nenhum carro dos rebeldes vinha atrás");
                        return;
                    }
                    if (!Brotar(m)) ProximoLugarDoBruto("sem lugar para ele brotar na beira da rua");
                    return;
                }
                case CenaDoBruto.Brotou:
                {
                    if (!BrutoVivo) { AcabarACena("o Brutamonte morreu ou sumiu antes da batida"); return; }
                    if (agora - _cenaDesde > 30f) { AcabarACena("nenhum carro dos rebeldes chegou nele"); return; }
                    if (c == null || MetrosNaRota(c.transform.position, out _) < _metrosDoBruto + 2f) return;
                    // a caminhonete passou: ele dá uns passos para a rua, e o carro de trás vai em cima dele
                    if (_bruto.FaseBruto == Zumbi.FaseDoBruto.Procurando) _bruto.AndarAte(_ruaDoBruto);
                    var cr = CarroParaABatida();
                    if (cr == null) return;
                    _carroDaBatida = cr;
                    cr.motorista.investida = () => BrutoVivo ? _bruto.transform.position : _ruaDoBruto;
                    _cenaDoBruto = CenaDoBruto.Investindo;
                    _cenaDesde = agora;
                    Debug.Log($"[Ataque] Um carro dos rebeldes vai em cima do Brutamonte: a {Horizontal(cr.carro.transform.position - _bruto.transform.position):0} m dele, a {cr.carro.Velocidade * 3.6f:0} km/h.");
                    return;
                }
                case CenaDoBruto.Investindo:
                {
                    var cr = _carroDaBatida;
                    if (!BrutoVivo || cr == null || cr.carro == null || !cr.carro.IsSpawned || cr.desceram || cr.motorista == null || !cr.motorista.ativo)
                    {
                        AcabarACena("o carro ou o Brutamonte saiu da cena antes da batida");
                        return;
                    }
                    var carro = cr.carro;
                    var l = carro.transform.InverseTransformPoint(_bruto.transform.position);
                    if (l.z > 0.8f && l.z < 3.4f && Mathf.Abs(l.x) < 1.7f && Mathf.Abs(l.y) < 2.2f && carro.Velocidade > 2.5f)
                    {
                        Bater(m, cr);
                        return;
                    }
                    if (l.z < -1f || agora - _cenaDesde > 5f) AcabarACena($"o carro passou sem bater (a {Horizontal(carro.transform.position - _bruto.transform.position):0.0} m dele)");
                    return;
                }
                case CenaDoBruto.Bateu:
                {
                    var carro = _carroDaBatida?.carro;
                    if (carro == null || !carro.IsSpawned) { AcabarACena("o carro sumiu antes de explodir"); return; }
                    bool explodir = agora - _bateuEm >= ExplodeDepoisDaBatida;
                    if (BrutoVivo && _bruto.Golpes != (byte)_golpesVistosDoBruto)
                    {
                        int novos = (byte)(_bruto.Golpes - (byte)_golpesVistosDoBruto);
                        _golpesVistosDoBruto = _bruto.Golpes;
                        if (_bruto.FaseBruto == Zumbi.FaseDoBruto.Furia && Horizontal(_bruto.transform.position - carro.transform.position) < 5.5f)
                        {
                            _golpesNoCarro += novos;
                            if (_golpesNoCarro >= GolpesQueExplodem) explodir = true;
                            else carro.BaterForte(Vector3.Lerp(carro.transform.position, _bruto.transform.position, 0.5f) + Vector3.up * 0.8f, 22f);
                        }
                    }
                    if (explodir) ExplodirOCarroDaBatida(m, agora);
                    return;
                }
                case CenaDoBruto.Explodiu:
                {
                    if (_segundaLevaEm > 0f && agora >= _segundaLevaEm)
                    {
                        _segundaLevaEm = -1f;
                        ChamarOsOcos(_ondeExplodiu, false);   // (28/11/2026, o teste: o carro já podia ter saído)
                        _cenaDoBruto = CenaDoBruto.Acabou;
                        Debug.Log($"[Ataque] A cena do Brutamonte acabou: {OcosDoBarulho} Ocos vieram pelo barulho; o Brutamonte {(BrutoVivo ? "vivo" : "morto")}.");
                    }
                    return;
                }
            }
        }

        // o Brutamonte brota na beira da rua (a da mão da caminhonete; sem lugar, a do outro lado), de frente para ela
        bool Brotar(MundoDeLakewood m)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null || !NoCaminho(RotaDaEmboscada, _metrosDoBruto, out var p, out var rumo)) return false;
            var r = Vector3.Cross(Vector3.up, rumo);
            float meia = MeiaLarguraDaRua(p);
            Vector3 ponto = default;
            bool achou = false;
            for (int t = 0; t < 6 && !achou; t++)
            {
                float lado = t < 3 ? 1f : -1f;
                var tentativa = p + r * (lado * (meia + 1.1f + (t % 3) * 0.7f));
                if (!NavMesh.SamplePosition(tentativa, out var hit, 1.5f, NavMesh.AllAreas) || Horizontal(hit.position - p) < meia + 0.4f) continue;
                ponto = hit.position;
                _ladoDoBruto = lado;
                achou = true;
            }
            if (!achou) return false;
            var z = zm.NascerEspecial(TipoDeZumbi.Brutamonte, ponto, GiroDe(NoPlano(p - ponto)));
            if (z == null) return false;
            z.Distrair(DistraidoAoBrotar);
            _bruto = z;
            _geracaoDoBruto = z.Geracao;
            _ruaDoBruto = p + r * (_ladoDoBruto * 1.6f);
            _rumoDoBruto = rumo;
            _cenaDoBruto = CenaDoBruto.Brotou;
            _cenaDesde = Time.time;
            m.LegendaRpc("Capitão", "Brutamonte saindo do chão, na beira da rua! Passa reto, não para!", 4f);
            var c = CaminhoneteDaFamilia();
            Debug.Log($"[Ataque] O Brutamonte brotou na beira da rua, a {_metrosDoBruto:0} m da casa pela rota ({(_ladoDoBruto > 0f ? "na mão da caminhonete" : "do outro lado")}, "
                      + $"a {Horizontal(ponto - p):0.0} m do meio dela), com a caminhonete a {(c != null ? Horizontal(c.transform.position - ponto) : -1f):0} m.");
            return true;
        }

        void ProximoLugarDoBruto(string porque)
        {
            _lugarDoBruto++;
            if (_lugarDoBruto >= _lugaresDoBruto.Count)
            {
                _cenaDoBruto = CenaDoBruto.Acabou;
                Debug.Log($"[Ataque] O Brutamonte não apareceu nesta tentativa ({porque}).");
                return;
            }
            _metrosDoBruto = _lugaresDoBruto[_lugarDoBruto];
            Debug.Log($"[Ataque] O Brutamonte fica para o próximo lugar, a {_metrosDoBruto:0} m da casa ({porque}).");
        }

        // a batida: o carro e o Brutamonte, a turma descendo para brigar com ele
        void Bater(MundoDeLakewood m, CarroDosRebeldes cr)
        {
            var carro = cr.carro;
            float kmh = carro.Velocidade * 3.6f;
            KmhDaBatida = kmh;
            SoltarAInvestida();
            var ponto = Vector3.Lerp(carro.transform.position, _bruto.transform.position, 0.55f) + Vector3.up;
            carro.BaterForte(ponto, kmh);
            _bruto.BateuUmCarro(carro.transform.position, kmh, TontoDaBatida);
            if (cr.turma != null)
                foreach (var s in cr.turma.membros.ToArray())
                    if (s != null && !s.Morto) s.LevarGolpe(Random.Range(12f, 26f), ponto);
            Descer(cr, "bateu no Brutamonte", false);
            cr.semPerseguirAte = Time.time + 14f;
            ZombieManager.Barulho(ponto, null, 60f);
            _cenaDoBruto = CenaDoBruto.Bateu;
            _bateuEm = Time.time;
            _golpesNoCarro = 0;
            _golpesVistosDoBruto = BrutoVivo ? _bruto.Golpes : 0;
            m.LegendaRpc("Capitão", "Eles bateram no Brutamonte! Acelera, acelera!", 3.5f);
            var c = CaminhoneteDaFamilia();
            Debug.Log($"[Ataque] Um carro dos rebeldes bateu no Brutamonte a {kmh:0} km/h (a caminhonete a {(c != null ? Horizontal(c.transform.position - carro.transform.position) : -1f):0} m); "
                      + $"ele: {(BrutoVivo ? $"{_bruto.FaseBruto}, {_bruto.FracaoDaVida * 100f:0}% da vida" : "morreu na batida")}; a turma: {(cr.turma != null ? cr.turma.Vivos : 0)} vivos.");
        }

        void ExplodirOCarroDaBatida(MundoDeLakewood m, float agora)
        {
            var carro = _carroDaBatida.carro;
            int antes = RebeldesVivosPerto(carro.transform.position, 12f);
            _ondeExplodiu = carro.transform.position;
            carro.Explodir(null);
            _cenaDoBruto = CenaDoBruto.Explodiu;
            _segundaLevaEm = agora + SegundaLevaDepois;
            m.LegendaRpc("Capitão", "O carro deles explodiu! Esse barulho vai chamar os Ocos todos!", 4f);
            int depois = RebeldesVivosPerto(carro.transform.position, 12f);
            Debug.Log($"[Ataque] O carro dos rebeldes explodiu, {agora - _bateuEm:0.0} s depois da batida ({(_golpesNoCarro >= GolpesQueExplodem ? "no segundo golpe da fúria" : $"pelo fogo, com {_golpesNoCarro} golpes perto dele")}); "
                      + $"os rebeldes perto: {antes} vivos antes, {depois} depois; o Brutamonte {(BrutoVivo ? $"{_bruto.FracaoDaVida * 100f:0}% da vida" : "morto")}.");
            ChamarOsOcos(carro.transform.position, true);
        }

        // uma leva de Ocos pelo barulho, em volta do carro: a primeira por trás (o lado da casa) e por fora da rua; a segunda pelo
        // outro lado da rua e na diagonal de trás. Nenhuma pela frente (por onde a caminhonete foge)
        void ChamarOsOcos(Vector3 centro, bool primeira)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null) return;
            int jogadores = 0;
            foreach (var j in JogadorRede.Todos) if (j != null && j.Criado) jogadores++;
            int total = OcosPeloBarulho + 2 * Mathf.Max(0, jogadores - 1);
            int primeiros = Mathf.CeilToInt(total * 0.55f);
            int nesta = primeira ? primeiros : total - primeiros;
            var atras = -NoPlano(_rumoDoBruto).normalized;
            var fora = Vector3.Cross(Vector3.up, -atras) * _ladoDoBruto;
            var lados = primeira ? new[] { atras, fora } : new[] { -fora, (atras - fora).normalized };
            int feitos = 0;
            for (int i = 0; i < lados.Length; i++)
            {
                int k = nesta / lados.Length + (i < nesta % lados.Length ? 1 : 0);
                int nasceram = 0;
                // (um prédio ou o mato fechado no lugar: gira um pouco para cada lado)
                for (int t = 0; t < 4 && nasceram == 0; t++)
                {
                    float giro = t == 0 ? 0f : (t % 2 == 1 ? 1f : -1f) * 25f * ((t + 1) / 2);
                    var nasce = centro + Quaternion.Euler(0f, giro, 0f) * lados[i] * Random.Range(24f, 34f);
                    nasceram = zm.CriarHordaPeloBarulho(nasce, centro, RebeldeVivoMaisPerto(nasce, centro, 45f), k);
                }
                feitos += nasceram;
            }
            OcosDoBarulho += feitos;
            Debug.Log($"[Ataque] {(primeira ? "A primeira" : "A segunda")} leva de Ocos pelo barulho: {feitos} de {nesta}, em volta do carro queimado.");
        }

        // os rebeldes vivos (a pé e das turmas) a menos de 'raio' do ponto
        int RebeldesVivosPerto(Vector3 p, float raio)
        {
            int n = 0;
            foreach (var s in TodosOsRebeldesVivos())
                if (Horizontal(s.transform.position - p) < raio) n++;
            return n;
        }

        // o rebelde vivo de pé (perto do carro queimado: a menos de 'raio' de 'centro') mais perto de 'de', ou null
        IAlvoDeZumbi RebeldeVivoMaisPerto(Vector3 de, Vector3 centro, float raio)
        {
            Sobrevivente melhor = null;
            float menor = float.MaxValue;
            foreach (var s in TodosOsRebeldesVivos())
            {
                if (s.NoBanco || Horizontal(s.transform.position - centro) > raio) continue;
                float d = Horizontal(s.transform.position - de);
                if (d < menor) { menor = d; melhor = s; }
            }
            return melhor;
        }

        IEnumerable<Sobrevivente> TodosOsRebeldesVivos()
        {
            if (_rebeldes != null)
                foreach (var s in _rebeldes.membros) if (s != null && s.AlvoValido) yield return s;
            foreach (var cr in _carrosDosRebeldes)
                if (cr.turma != null)
                    foreach (var s in cr.turma.membros) if (s != null && s.AlvoValido) yield return s;
        }

        // um carro dos rebeldes perseguindo, atrás da caminhonete a menos de 'ate' m?
        bool CarroAtras(Carro c, float ate)
        {
            var f = NoPlano(c.transform.forward).normalized;
            foreach (var cr in _carrosDosRebeldes)
            {
                if (cr.desceram || cr.desistiram || cr.carro == null || cr.motorista == null || !cr.motorista.ativo) continue;
                var rel = NoPlano(cr.carro.transform.position - c.transform.position);
                if (Vector3.Dot(rel, f) < 0f && rel.magnitude < ate) return true;
            }
            return false;
        }

        // o carro que vai em cima do Brutamonte: o mais perto dele que ainda não passou, seguindo a caminhonete (não passando na
        // frente dela), a menos de InvesteDe
        CarroDosRebeldes CarroParaABatida()
        {
            CarroDosRebeldes melhor = null;
            float menor = InvesteDe;
            var rumo = NoPlano(_rumoDoBruto).normalized;
            foreach (var cr in _carrosDosRebeldes)
            {
                if (cr.desceram || cr.desistiram || cr.carro == null || cr.motorista == null || !cr.motorista.ativo) continue;
                if (cr.motorista.Fase != MotoristaNpc.Manobra.Seguindo) continue;
                var rel = NoPlano(_bruto.transform.position - cr.carro.transform.position);
                if (Vector3.Dot(rel, rumo) < 3f) continue;
                float d = rel.magnitude;
                if (d < menor) { menor = d; melhor = cr; }
            }
            return melhor;
        }

        /// <summary>
        /// Quantos metros da rota da emboscada (da casa) até o ponto dela mais perto de 'p', e a distância de 'p' até a rota.
        /// </summary>
        float MetrosNaRota(Vector3 p, out float foraDaRota)
        {
            var rota = RotaDaEmboscada;
            foraDaRota = float.MaxValue;
            if (rota == null || rota.Count < 2) return 0f;
            var q = NoPlano(p);
            float melhor = 0f, andou = 0f;
            for (int i = 1; i < rota.Count; i++)
            {
                var a = NoPlano(rota[i - 1]);
                var ab = NoPlano(rota[i]) - a;
                float len = ab.magnitude;
                float t = len > 0.001f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / (len * len)) : 0f;
                float d = Vector3.Distance(q, a + ab * t);
                if (d < foraDaRota)
                {
                    foraDaRota = d;
                    melhor = andou + len * t;
                }
                andou += len;
            }
            return melhor;
        }

        /// <summary>A caminhonete chegando perto do Brutamonte (que ainda não bateu): os carros não passam na frente dela ali.</summary>
        bool BrutamonteAFrente(Carro c)
        {
            if (c == null || (_cenaDoBruto != CenaDoBruto.Esperando && _cenaDoBruto != CenaDoBruto.Brotou && _cenaDoBruto != CenaDoBruto.Investindo)) return false;
            float naRota = MetrosNaRota(c.transform.position, out float fora);
            return fora < 25f && naRota > _metrosDoBruto - 220f && naRota < _metrosDoBruto + 25f;
        }

        void SoltarAInvestida()
        {
            if (_carroDaBatida != null && _carroDaBatida.motorista != null) _carroDaBatida.motorista.investida = null;
        }

        void AcabarACena(string porque)
        {
            SoltarAInvestida();
            _cenaDoBruto = CenaDoBruto.Acabou;
            if (BrutoVivo) _bruto.Distrair(0f);
            Debug.Log($"[Ataque] A cena do Brutamonte acabou sem a explosão: {porque}.");
        }

        // (o checkpoint e o fim da fase) a cena para; o Brutamonte e os zumbis saem com os outros, no checkpoint
        void LimparACenaDoBrutamonte()
        {
            SoltarAInvestida();
            SoltarAAncoraDoBruto();
            _cenaDoBruto = CenaDoBruto.Acabou;
            _bruto = null;
            _carroDaBatida = null;
            _segundaLevaEm = -1f;
        }

        // ------------------------------------------------------------------ o NavMesh em volta do lugar

        // a área de NavMesh parada em cima do lugar do Brutamonte (NavMeshDoMundo.Ancorar): a dos jogadores vai com eles (60 m
        // para cada lado), e a batida, a fúria e os Ocos chegando acontecem atrás da caminhonete, já longe dela
        void AncorarNoLugarDoBruto()
        {
            if (!NoCaminho(RotaDaEmboscada, _metrosDoBruto, out var p, out _)) return;
            if (_ancorado && Horizontal(_ondeDaAncora - p) < 5f) return;
            NavMeshDoMundo.Ancorar(_ancoraDoBruto, p, LadoDaAncora);
            _ancorado = true;
            _ondeDaAncora = p;
            Debug.Log($"[Ataque] O NavMesh em volta do lugar do Brutamonte ({LadoDaAncora:0} m), a {_metrosDoBruto:0} m da casa.");
        }

        void SoltarAAncoraDoBruto()
        {
            if (!_ancorado) return;
            NavMeshDoMundo.Soltar(_ancoraDoBruto);
            _ancorado = false;
        }

        // (a cada segundo) a cena acabou e ninguém está perto do lugar: a área sai
        void SoltarAAncoraLonge()
        {
            if (!_ancorado || _cenaDoBruto != CenaDoBruto.Acabou) return;
            if (GrupoDeSobreviventes.PertoDeUmJogador(_ondeDaAncora) > CenaLonge) SoltarAAncoraDoBruto();
        }
    }
}
