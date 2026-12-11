using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Uma árvore caída no chão (18/11/2026, a pedido: "quando cortar a árvore, a árvore cair inteira e a gente dividir ela em 3
    /// troncos se for uma árvore grande - caso for árvore pequena, a gente consegue pegar alguns gravetos"). O pé, o rumo e a
    /// inclinação da queda (o anfitrião acha onde o tronco encosta no chão), o tamanho, em quantos pedaços ela vira e o corte
    /// em andamento. Vai pela rede (<see cref="MundoDeLakewood"/>) e no save.
    /// </summary>
    [System.Serializable]
    public struct TroncoNoChao : INetworkSerializeByMemcpy, System.IEquatable<TroncoNoChao>
    {
        public long chave;
        /// <summary>O pé da árvore (no mundo).</summary>
        public Vector3 pe;
        /// <summary>Para onde ela caiu (graus, como o giro do jogador) e quanto ela deitou desde de pé (graus).</summary>
        public float rumo, inclinacao;
        /// <summary>A altura da árvore em pé e o raio do tronco embaixo (m).</summary>
        public float altura, raio;
        /// <summary>Quando caiu (o tempo do servidor; para a queda aparecer só em quem viu cair).</summary>
        public float caiu;
        /// <summary>Em quantos pedaços ela vira (1: a pequena, só gravetos; 2 ou 3 toras), quantos já saíram e os golpes do corte de agora.</summary>
        public byte pedacos, cortes, golpes;
        /// <summary>
        /// (05/12/2026, Docs/30-O-Machado-na-Madeira.md: a árvore se parte no corte do machado) a altura do corte, do pé, e a
        /// distância do eixo do tronco até a dobradiça, para o lado da queda (a madeira que sobra entre os entalhes), em m: a
        /// parte de cima gira ali, e o toco fica. Nos saves de antes (e na roída pelo castor), os dois em 0: cai do pé.
        /// </summary>
        public float corte, dobra;
        /// <summary>
        /// (05/12/2026, Docs/30: a tora se separa onde você bate) onde o tronco que sobrou começa, do pé (m; no começo, o
        /// <see cref="corte"/>), e o corte em andamento, do pé (m; 0: nenhum). As toras que saem deixam o tronco mais curto.
        /// </summary>
        public float inicio, ondeCorta;
        /// <summary>
        /// (06/12/2026, a decisão do Pedro: "Escorrega para o chão", Docs/30) depois do tombo, o pé escorrega do toco e o tronco
        /// fica deitado no chão: o quanto a dobradiça andou (m, no mundo) e a inclinação de quando ela bateu, ainda no toco
        /// (graus). A <see cref="inclinacao"/> é a de depois. Nos saves de antes e na árvore cortada rente ao chão, zero: não
        /// escorrega.
        /// </summary>
        public Vector3 deslize;
        public float inclinacaoNoToco;

        public bool Equals(TroncoNoChao o) => chave == o.chave && cortes == o.cortes && golpes == o.golpes && caiu == o.caiu && pe == o.pe
                                              && corte == o.corte && dobra == o.dobra && inicio == o.inicio && ondeCorta == o.ondeCorta
                                              && deslize == o.deslize && inclinacaoNoToco == o.inclinacaoNoToco;

        /// <summary>O giro do tronco deitado: o "para cima" da árvore vira o <see cref="Eixo"/>.</summary>
        public Quaternion Giro => GiroDe(rumo, inclinacao);
        public Vector3 Eixo => Giro * Vector3.up;
        /// <summary>O tronco que vira tora (sem a copa).</summary>
        public float Comprimento => altura * 0.62f;
        /// <summary>Para onde ela cai, no chão.</summary>
        public Vector3 Frente => Quaternion.Euler(0f, rumo, 0f) * Vector3.forward;
        /// <summary>A dobradiça no toco: o ponto em volta do qual a parte de cima gira na queda (no pé, nos saves de antes).</summary>
        public Vector3 PivoNoToco => pe + Vector3.up * corte + Frente * dobra;
        /// <summary>A dobradiça do tronco deitado, depois de o pé escorregar do toco (06/12/2026).</summary>
        public Vector3 Pivo => PivoNoToco + deslize;
        /// <summary>O pé escorrega do toco depois do tombo (06/12/2026).</summary>
        public bool Escorrega => deslize.sqrMagnitude > 1e-6f;
        /// <summary>O giro de quando ela bateu no chão, ainda com o pé no toco.</summary>
        public Quaternion GiroNoToco => Escorrega ? GiroDe(rumo, inclinacaoNoToco) : Giro;
        /// <summary>O pé da árvore no espaço da dobradiça (o de antes de cair): o pé da malha e dos cortes da parte que cai.</summary>
        public Vector3 PeNaDobra => Vector3.down * corte - Frente * dobra;
        /// <summary>O ponto do eixo a 's' m do pé (medidos na árvore em pé), com a árvore deitada.</summary>
        public Vector3 Ponto(float s) => Pivo + Giro * (PeNaDobra + Vector3.up * s);
        /// <summary>Onde começa o tronco caído (o corte), do pé (m).</summary>
        public float Base => corte;
        /// <summary>Os golpes de cada corte do tronco deitado.</summary>
        public int GolpesPorCorte => pedacos <= 1 ? 2 : pedacos == 2 ? 3 : 4;
        /// <summary>Onde ficava o corte i, do pé (m), antes de 05/12/2026 (as divisas fixas; a pequena, no meio): os saves de antes.</summary>
        public float CorteDeAntes(int i) => pedacos <= 1 ? Comprimento * 0.5f : Comprimento * (i + 1) / pedacos;
        /// <summary>O comprimento de uma tora (m): o tronco do corte até a copa, pelas toras (2 ou 3).</summary>
        public float ToraNormal => Mathf.Max(0.5f, Comprimento - corte) / Mathf.Max(1, (int)pedacos);
        /// <summary>A tora mais curta (m): 0,6 da normal, e no mínimo 1 m.</summary>
        public float ToraMinima => Mathf.Max(1f, ToraNormal * 0.6f);
        /// <summary>A tora mais comprida (m): 1,6 da normal.</summary>
        public float ToraMaxima => Mathf.Max(ToraMinima + 0.5f, ToraNormal * 1.6f);
        /// <summary>O raio do tronco a s m do pé (o pinheiro afina para cima).</summary>
        public float RaioEm(float s) => raio * Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(s / Mathf.Max(1f, altura)));

        public static Quaternion GiroDe(float rumo, float inclinacao)
        {
            var d = Quaternion.Euler(0f, rumo, 0f) * Vector3.forward;
            return Quaternion.AngleAxis(inclinacao, Vector3.Cross(Vector3.up, d).normalized);
        }

        /// <summary>Em quantos pedaços vira uma árvore desta altura: até 8 m, a pequena (gravetos); até 14 m, 2 toras; depois, 3.</summary>
        public static byte PedacosPelaAltura(float altura) => (byte)(altura < 8f ? 1 : altura < 14f ? 2 : 3);
    }

    /// <summary>
    /// As árvores caídas do Lakewood (18/11/2026), no anfitrião: a queda (onde o tronco encosta no chão), o dano em quem está
    /// embaixo quando ela bate, o tronco deitado cortado em toras (ou em gravetos, a pequena) e o save. Quem desenha é o
    /// <see cref="LakewoodNaCena"/> (LakewoodNaCena.Troncos.cs).
    /// </summary>
    public partial class MundoDeLakewood
    {
        /// <summary>Quanto tempo a árvore leva caindo até bater no chão (s; o mesmo do desenho).</summary>
        public const float SegundosCaindo = 2.4f;
        /// <summary>Depois do tombo, quanto o pé leva escorregando do toco até o chão (s; 06/12/2026).</summary>
        public const float SegundosEscorregando = 0.5f;
        /// <summary>No máximo de árvores caídas ao mesmo tempo (a mais velha some quando passa).</summary>
        const int MaxTroncos = 40;

        NetworkList<TroncoNoChao> _troncos;
        // as quedas que ainda vão bater no chão (o dano), no anfitrião
        readonly List<(float quando, TroncoNoChao t, JogadorRede autor)> _quedas = new List<(float, TroncoNoChao, JogadorRede)>();

        void IniciarOsTroncos()
        {
            _troncos = new NetworkList<TroncoNoChao>();
            _troncos.OnListChanged += _ => LakewoodNaCena.DasArvores?.AcertarTroncos(CopiaDosTroncos());
        }

        List<TroncoNoChao> CopiaDosTroncos()
        {
            var c = new List<TroncoNoChao>(_troncos != null ? _troncos.Count : 0);
            if (_troncos != null) foreach (var t in _troncos) c.Add(t);
            return c;
        }

        void AoNascerOsTroncos() => LakewoodNaCena.DasArvores?.AcertarTroncos(CopiaDosTroncos());
        void AoSumirOsTroncos() => LakewoodNaCena.DasArvores?.AcertarTroncos(new List<TroncoNoChao>());

        float AgoraNoServidor => NetworkManager != null ? NetworkManager.ServerTime.TimeAsFloat : Time.time;

        /// <summary>As árvores caídas (o save).</summary>
        public List<TroncoNoChao> TroncosNoChao() => CopiaDosTroncos();

        /// <summary>No anfitrião: as árvores caídas de um save (deitadas, sem a queda).</summary>
        public void RestaurarTroncos(IEnumerable<TroncoNoChao> troncos)
        {
            if (!IsServer || _troncos == null) return;
            _troncos.Clear();
            if (troncos == null) return;
            foreach (var t in troncos)
            {
                var c = t;
                c.caiu = -1000f;
                c.golpes = 0;
                c.ondeCorta = 0f;
                // (os saves de antes de 05/12/2026: as toras saíam nas divisas fixas, do pé)
                if (c.inicio <= 0f && c.cortes > 0 && c.pedacos > 1) c.inicio = c.CorteDeAntes(c.cortes - 1);
                if (c.inicio < c.corte) c.inicio = c.corte;
                if (c.cortes >= c.pedacos || c.Comprimento - c.inicio < 0.3f) continue;   // (já tinha acabado)
                _troncos.Add(c);
            }
        }

        /// <summary>
        /// No anfitrião: a árvore cai para o rumo (o pé, a altura e o raio do tronco): acha onde ela encosta no chão, põe na
        /// lista e marca o tombo para o dano de quem estiver embaixo.
        /// </summary>
        /// <remarks>(05/12/2026) 'corte' e 'dobra': onde ela se parte e a dobradiça (<see cref="TroncoNoChao.corte"/>); em 0, cai do pé.</remarks>
        void Cair(long chave, Vector3 pe, Vector3 rumo, float altura, float raio, JogadorRede autor, float corte = 0f, float dobra = 0f)
        {
            if (_troncos == null) return;
            rumo.y = 0f;
            if (rumo.sqrMagnitude < 0.01f) rumo = Vector3.forward;
            float giro = Mathf.Atan2(rumo.x, rumo.z) * Mathf.Rad2Deg;
            var t = new TroncoNoChao
            {
                chave = chave, pe = pe, rumo = giro, altura = altura, raio = raio, caiu = AgoraNoServidor,
                pedacos = TroncoNoChao.PedacosPelaAltura(altura), corte = Mathf.Max(0f, corte), dobra = Mathf.Max(0f, dobra),
                inicio = Mathf.Max(0f, corte),
            };
            t.inclinacao = OndeEncosta(t);
            Escorregar(ref t);   // (06/12/2026: o pé escorrega do toco, e o tronco fica no chão)
            for (int i = _troncos.Count - 1; i >= 0; i--) if (_troncos[i].chave == chave) _troncos.RemoveAt(i);
            SoltarMachados(chave, true);
            while (_troncos.Count >= MaxTroncos)
            {
                SoltarMachados(_troncos[0].chave, true);   // (05/12/2026: os machados cravados no tronco que some caem no chão)
                _troncos.RemoveAt(0);
            }
            _troncos.Add(t);
            _quedas.Add((Time.time + SegundosCaindo, t, autor));
        }

        // (06/12/2026, a decisão do Pedro: "Escorrega para o chão"; Docs/30) a árvore bate com o pé ainda no toco, na altura do
        // corte (até 1,6 m), e o tronco ficava inclinado como uma rampa. Agora o pé escorrega um pouco para a frente, desce até
        // o chão (a dobradiça é a casca de baixo do tronco deitado), e a inclinação é achada de novo dali. Rente ao chão (a
        // roída pelo castor, os saves de antes) ou com o chão subindo na frente, fica como está
        static void Escorregar(ref TroncoNoChao t)
        {
            t.inclinacaoNoToco = t.inclinacao;
            t.deslize = Vector3.zero;
            if (t.corte < 0.2f) return;
            var chao = LakewoodNaCena.DasArvores != null && LakewoodNaCena.DasArvores.TemChao ? LakewoodNaCena.DasArvores : null;   // (06/12/2026: o chão plano das árvores do teste também)
            if (chao == null) return;
            var noToco = t.PivoNoToco;
            var alvo = noToco + t.Frente * (t.raio * 0.3f + 0.2f);
            alvo.y = chao.AlturaDoChao(alvo.x, alvo.z) + 0.03f;
            if (alvo.y >= noToco.y - 0.05f) return;
            t.deslize = alvo - noToco;
            t.inclinacao = OndeEncosta(t);
        }

        // o ângulo em que o tronco deitado encosta no chão (de 45 a 110°: no morro abaixo, passa do deitado). Só do meio do
        // tronco para cima: perto do pé, que é o eixo da queda, o tronco está sempre rente ao chão (18/11/2026: olhando
        // dali, ela parava a uns 68°, com o tronco no ar)
        static float OndeEncosta(TroncoNoChao t)
        {
            var chao = LakewoodNaCena.DasArvores != null && LakewoodNaCena.DasArvores.TemChao ? LakewoodNaCena.DasArvores : null;   // (06/12/2026: o chão plano das árvores do teste também)
            if (chao == null) return 88f;
            // (06/12/2026, a rodada 2 das árvores do teste) só a parte que cai, do corte para cima: na pequena (3,2 m, o corte a
            // 1,18 m), 2/6 da altura ficava abaixo do corte, no toco, e depois de escorregar "encostava" já a 30° (o tronco a
            // 45°, a copa no ar). Com o corte 0 (o castor, os saves de antes), a conta de sempre
            float de = t.corte, ate = Mathf.Max(t.altura * 0.92f, t.corte + 0.3f);
            for (float a = 30f; a <= 110f; a += 1f)
            {
                t.inclinacao = a;
                for (int k = 2; k <= 6; k++)
                {
                    float s = Mathf.Lerp(de, ate, k / 6f);
                    var p = t.Ponto(s);
                    if (p.y - t.RaioEm(s) < chao.AlturaDoChao(p.x, p.z)) return Mathf.Max(a, 45f);
                }
            }
            return 110f;
        }

        void Update()
        {
            CuidarDasQuedas();
            AcompanharOFimDoDiaZero();   // (o Dia 0: MundoDeLakewood.DiaZero.cs)
            AcompanharAFuga();           // (a fuga: MundoDeLakewood.Fuga.cs)
        }

        // a cada quadro, no anfitrião: as árvores que acabaram de bater no chão machucam quem está embaixo
        void CuidarDasQuedas()
        {
            if (!IsServer || _quedas.Count == 0) return;
            for (int i = _quedas.Count - 1; i >= 0; i--)
            {
                if (Time.time < _quedas[i].quando) continue;
                var q = _quedas[i];
                _quedas.RemoveAt(i);
                Esmagar(q.t, q.autor);
            }
        }

        /// <summary>
        /// O dano da árvore que caiu (a pedido: "ela pode machucar, dar bastante dano"): em quem está perto do tronco deitado,
        /// mais perto da copa larga e da árvore grande. Os jogadores, os zumbis, os sobreviventes e os bichos.
        /// </summary>
        void Esmagar(TroncoNoChao t, JogadorRede autor)
        {
            float forca = Mathf.Lerp(45f, 140f, Mathf.InverseLerp(6f, 20f, t.altura));
            Vector3 a = t.Ponto(Mathf.Max(0.8f, t.Base + 0.3f)), b = t.Ponto(t.altura * 0.95f);
            // o quanto pega (0 a 1) e onde, para um ponto do corpo
            float Pega(Vector3 p, out Vector3 ponto)
            {
                Vector3 ab = b - a;
                float u = Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                ponto = a + ab * u;
                float alcance = 0.6f + t.RaioEm(u * t.altura) + 1.8f * u;   // a copa pega mais longe
                float d = Vector3.Distance(p, ponto);
                return d > alcance ? 0f : 1f - 0.5f * d / alcance;
            }
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || j.Vida == null) continue;
                float k = Pega(j.transform.position + Vector3.up * 0.9f, out var ponto);
                if (k > 0f) j.Vida.Dano(forca * k, ponto + Vector3.up, "Esmagado por uma árvore.", TipoDeGolpe.Esmagamento);
            }
            var zm = Zombies.ZombieManager.Instancia;
            if (zm != null)
            {
                var ativos = new List<Zombies.Zumbi>(zm.Ativos);
                foreach (var z in ativos)
                {
                    if (z == null || z.Morto) continue;
                    float k = Pega(z.transform.position + Vector3.up * 0.9f, out var ponto);
                    if (k > 0f) Zombies.ZombieManager.Acertar(z.Id, z.Geracao, Zombies.RegiaoDoCorpo.Tronco, Zombies.Membro.Nenhum, forca * 1.6f * k, ponto, true, autor);
                }
            }
            foreach (var s in new List<Sobreviventes.Sobrevivente>(Sobreviventes.Sobrevivente.Todos))
            {
                if (s == null || s.Morto) continue;
                float k = Pega(s.transform.position + Vector3.up * 0.9f, out var ponto);
                if (k > 0f) s.LevarTiro(Sobreviventes.RegiaoDoSobrevivente.Tronco, forca * k, ponto, autor, false);
            }
            var fauna = Fauna.FaunaDoMundo.Instancia;
            if (fauna != null)
                foreach (var bicho in new List<Fauna.Bicho>(fauna.Ativos))
                {
                    if (bicho == null || bicho.Morto) continue;
                    float k = Pega(bicho.transform.position + Vector3.up * 0.4f, out _);
                    if (k > 0f) fauna.Acertar(bicho.Id, bicho.Geracao, forca * 1.4f * k, bicho.transform.position + Vector3.up * bicho.Altura * 0.6f, false, false, autor);
                }
        }

        // ------------------------------------------------------------------ o tronco deitado

        /// <summary>No dono: um golpe do machado na árvore caída, no ponto onde o fio bate (Player/FioDoMachado.NaTora).</summary>
        public void PedirGolpeNoTronco(long chave, Vector3 ponto)
        {
            if (IsSpawned) GolpeNoTroncoRpc(chave, ponto);
        }

        // os avisos do golpe no tronco deitado (para quem bateu): o golpe contou, a tora curta ou comprida demais, longe do corte
        const byte ToraContou = 0, ToraCurta = 1, ToraComprida = 2, LongeDoCorte = 3;

        [Rpc(SendTo.Server)]
        void GolpeNoTroncoRpc(long chave, Vector3 ponto, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            if (_troncos == null || !NetworkManager.ConnectedClients.TryGetValue(quem, out var cliente) || cliente.PlayerObject == null) return;
            var j = cliente.PlayerObject.GetComponent<JogadorRede>();
            int i = -1;
            for (int k = 0; k < _troncos.Count; k++) if (_troncos[k].chave == chave) { i = k; break; }
            if (j == null || i < 0) return;
            var t = _troncos[i];
            if (AgoraNoServidor - t.caiu < SegundosCaindo + (t.Escorrega ? SegundosEscorregando : 0f)) return;   // ainda caindo (ou escorregando)
            if (!float.IsFinite(ponto.x) || !float.IsFinite(ponto.y) || !float.IsFinite(ponto.z)) return;
            // quem bateu está perto do tronco deitado
            float fim = t.Comprimento;
            Vector3 a = t.Ponto(t.inicio), b = t.Ponto(fim);
            Vector3 ab = b - a;
            var de = j.transform.position + Vector3.up;
            var perto = a + ab * Mathf.Clamp01(Vector3.Dot(de - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            if ((perto - de).sqrMagnitude > 4.5f * 4.5f) return;
            // (05/12/2026, Docs/30, a pedido: "onde você bate") onde o fio bate, no eixo do tronco (do pé, em m)
            float s = Vector3.Dot(ponto - t.Ponto(0f), t.Eixo);
            if (!float.IsFinite(s)) return;
            // (a revisão: no tronco que existe, nos dois casos; o golpe além da ponta, na copa, contava "longe do corte" no corte
            // da copa, que fica na ponta)
            s = Mathf.Clamp(s, t.inicio, fim);
            byte aviso = ToraContou;
            if (t.ondeCorta <= 0f)
            {
                // o primeiro golpe de um corte escolhe a divisa (na pequena, qualquer lugar do tronco)
                if (t.pedacos <= 1)
                {
                    float folga = Mathf.Min(0.25f, (fim - t.inicio) * 0.5f);
                    s = Mathf.Clamp(s, t.inicio + folga, fim - folga);
                }
                else
                {
                    s = Mathf.Min(s, fim);   // (na copa: o corte da copa, a última tora)
                    float tora = s - t.inicio;
                    if (tora < t.ToraMinima) aviso = ToraCurta;
                    else if (tora > t.ToraMaxima) aviso = ToraComprida;
                }
                if (aviso == ToraContou) t.ondeCorta = s;
            }
            else if (Mathf.Abs(s - t.ondeCorta) > 0.6f) aviso = LongeDoCorte;
            float onde = aviso == ToraContou ? t.ondeCorta : Mathf.Clamp(s, t.inicio, fim);
            if (aviso != ToraContou)
            {
                // o golpe não conta (o machado bate na madeira, mas o corte não anda)
                GolpeNoTroncoEfeitoRpc(NaCasca(t, onde), quem, t.golpes, (byte)t.GolpesPorCorte, t.cortes, t.pedacos, aviso);
                return;
            }
            t.golpes++;
            GolpeNoTroncoEfeitoRpc(NaCasca(t, onde), quem, t.golpes, (byte)t.GolpesPorCorte, t.cortes, t.pedacos, aviso);
            if (t.golpes < t.GolpesPorCorte)
            {
                _troncos[i] = t;
                return;
            }
            // um pedaço sai: a tora (do começo do tronco até o corte) ao lado dele, e o tronco fica mais curto; na pequena, os
            // gravetos, e ela acaba
            float de0 = t.inicio, ate = t.ondeCorta;
            t.golpes = 0;
            t.ondeCorta = 0f;
            t.inicio = ate;
            t.cortes++;
            SoltarMachados(chave, true);   // (05/12/2026: a tora saiu; os machados cravados no tronco caem no chão)
            bool acabou;
            if (t.pedacos <= 1)
            {
                SoltarPedaco(t, de0, fim, Loot.Item.Gravetos, Random.Range(3, 6), j, "A árvore pequena virou gravetos");
                acabou = true;
            }
            else
            {
                float resto = fim - ate;
                acabou = t.cortes >= t.pedacos || resto < t.ToraMinima;
                int faltam = t.pedacos - t.cortes;
                SoltarPedaco(t, de0, ate, Loot.Item.Toras, 1, j,
                             acabou ? "A última tora saiu do tronco" : faltam == 1 ? "Uma tora saiu do tronco (dá mais uma)"
                                                                                  : $"Uma tora saiu do tronco (dá mais {faltam})");
                // o que sobra até a copa, curto demais para uma tora, vira gravetos
                if (acabou && resto >= 0.5f)
                    SoltarPedaco(t, ate, fim, Loot.Item.Gravetos, Mathf.Clamp(Mathf.RoundToInt(resto * 1.5f), 1, 5), null, null);
            }
            if (acabou) _troncos.RemoveAt(i);
            else _troncos[i] = t;
        }

        // o ponto da casca em cima do tronco deitado, a 's' m do pé (as lascas do golpe)
        static Vector3 NaCasca(TroncoNoChao t, float s)
        {
            var cima = Vector3.ProjectOnPlane(Vector3.up, t.Eixo);
            cima = cima.sqrMagnitude > 1e-4f ? cima.normalized : Vector3.up;
            return t.Ponto(s) + cima * t.RaioEm(s);
        }

        // o pedaço do tronco de 'de' a 'ate' (m, do pé) no chão, ao lado do tronco (do lado de quem cortou)
        void SoltarPedaco(TroncoNoChao t, float de, float ate, Loot.Item item, int quantos, JogadorRede j, string aviso)
        {
            var itens = Loot.ItensNoMundo.Instancia;
            var chao = LakewoodNaCena.DasArvores != null && LakewoodNaCena.DasArvores.TemChao ? LakewoodNaCena.DasArvores : null;   // (06/12/2026: o chão plano das árvores do teste também)
            Vector3 lado = Vector3.Cross(Vector3.up, t.Eixo);
            lado = lado.sqrMagnitude > 0.01f ? lado.normalized : Vector3.right;
            if (j != null && Vector3.Dot(j.transform.position - t.Ponto(de), lado) < 0f) lado = -lado;   // para o lado de quem cortou
            float meio = (de + ate) * 0.5f;
            var onde = t.Ponto(meio) + lado * (t.RaioEm(meio) + 0.5f);
            onde.y = (chao != null ? chao.AlturaDoChao(onde.x, onde.z) : onde.y) + 0.05f;
            itens?.Criar(item, onde, Random.Range(0f, 360f), quantos);
            if (j != null && !string.IsNullOrEmpty(aviso)) AvisoRpc(aviso, RpcTarget.Single(j.OwnerClientId, RpcTargetUse.Temp));
            j?.Inventario?.GanharXp(1, "tora");
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AvisoRpc(string texto, RpcParams parametros = default) => InventarioJogador.AvisoLocal(texto);

        [Rpc(SendTo.Everyone)]
        void GolpeNoTroncoEfeitoRpc(Vector3 ponto, ulong quem, byte golpes, byte precisa, byte cortes, byte pedacos, byte aviso)
        {
            LakewoodNaCena.DasArvores?.GolpeNaMadeira(ponto, Vector3.up, 0.8f);
            if (NetworkManager == null || quem != NetworkManager.LocalClientId) return;
            switch (aviso)
            {
                case ToraCurta: InventarioJogador.AvisoLocal("Tora curta demais: corte mais longe da ponta do tronco"); return;
                case ToraComprida: InventarioJogador.AvisoLocal("Tora comprida demais: corte mais perto da ponta do tronco"); return;
                case LongeDoCorte: InventarioJogador.AvisoLocal("Termine o corte começado (a marca no tronco)"); return;
            }
            if (golpes >= precisa) return;
            InventarioJogador.AvisoLocal(pedacos <= 1 ? $"Quebrando a árvore pequena: {golpes} de {precisa}"
                                                      : $"Cortando a tora {cortes + 1}: {golpes} de {precisa}");
        }
    }
}
