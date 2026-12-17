using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>O que um pátio de um lugar faz no chão (11/12/2026, a Parte C, lote 1; só cresce no fim).</summary>
    public enum TipoDoPatioDoLugar : byte
    {
        /// <summary>O chão plano na altura, com o talude até o chão de fora.</summary>
        Patamar = 0,
        /// <summary>A cava: só corta o chão (em degraus ao longo de v, com a rampa ao longo de +u), com o talude na beira.</summary>
        Corte = 1,
        /// <summary>Não mexe na altura: só tira as árvores e muda a grama e o cascalho.</summary>
        SemArvores = 2,
        /// <summary>Não mexe na altura: o chão de terra batida (o cascalho é a terra), a grama rala e sem árvores.</summary>
        Terreiro = 3,
    }

    /// <summary>
    /// Um pátio de um lugar no chão do Lakewood (11/12/2026, a Parte C, lote 1), no espaço do MAPA. O quadro do pátio é o (u, v)
    /// do giro: o u ao longo do "Lado" de um lote com esse giro e o v para os "Fundos" (o giro 0: u para o leste, v para o norte).
    /// </summary>
    public struct PatioDoLugar
    {
        public string Nome;
        public TipoDoPatioDoLugar Tipo;
        /// <summary>No mapa.</summary>
        public Vector2 Centro;
        /// <summary>Graus (o mesmo giro dos lotes).</summary>
        public float Giro;
        /// <summary>A metade do tamanho (u, v); Meio.y == 0: um círculo de raio Meio.x.</summary>
        public Vector2 Meio;
        /// <summary>Absoluta; NaN = a média do chão no retângulo (calculada no construtor; só no Patamar e no Corte).</summary>
        public float Altura;
        public float Talude;
        /// <summary>O Corte: quantos degraus ao longo de v.</summary>
        public int Degraus;
        /// <summary>O Corte: até 12 m.</summary>
        public float Profundidade;
        /// <summary>O Corte: a largura da rampa, que desce ao longo de +u encostada na beira +v.</summary>
        public float LarguraDaRampa;
        /// <summary>0..1: o quanto da grama fica.</summary>
        public float Grama;
        /// <summary>0..1: o cascalho (no Terreiro, a terra).</summary>
        public float Cascalho;
        public bool SemArvores;

        /// <summary>Um círculo (Meio.y == 0) e não um retângulo.</summary>
        public bool Circulo => Meio.y <= 0f;

        /// <summary>O Patamar e o Corte mexem na altura do chão; os outros, não.</summary>
        public bool MexeNaAltura => Tipo <= TipoDoPatioDoLugar.Corte;

        public Vector2 EixoU
        {
            get
            {
                float g = Giro * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(g), -Mathf.Sin(g));
            }
        }

        public Vector2 EixoV
        {
            get
            {
                float g = Giro * Mathf.Deg2Rad;
                return new Vector2(Mathf.Sin(g), Mathf.Cos(g));
            }
        }

        /// <summary>Mapa → (u, v) do pátio.</summary>
        public Vector2 NoPatio(Vector2 mapa)
        {
            var q = mapa - Centro;
            return new Vector2(Vector2.Dot(q, EixoU), Vector2.Dot(q, EixoV));
        }

        /// <summary>(u, v) do pátio → mapa.</summary>
        public Vector2 DoPatio(Vector2 uv) => Centro + EixoU * uv.x + EixoV * uv.y;
    }

    /// <summary>
    /// Os pátios dos lugares (11/12/2026, a Parte C do Docs/33, lote 1, a etapa 4; o molde é o <see cref="UsinaDeLakewood"/>
    /// com os pátios dela): o patamar, a cava em degraus (o Corte), o chão sem árvores e o terreiro de terra. Os de código
    /// (as bases militares e a cava de prova na pedreira) saem do <see cref="MontarOsPatios"/>, antes dos lotes; os dos lugares
    /// (o terreiro e o milharal de cada fazenda do registro) saem do <see cref="PatiosDosLugares"/>, depois dele, que fecha o
    /// índice (uma grade de 128 m com os pátios de cada célula). Sem o índice fechado, nada muda no chão. Fixos depois do
    /// construtor; as consultas são seguras em várias threads. Os lotes não leem o Altura (o patamar deles é o Relevo e a rua):
    /// por isso nenhum lote pode cair num Corte ou num Patamar (conferido ao fechar o índice).
    /// </summary>
    public sealed partial class ChaoDeLakewood
    {
        /// <summary>O nome do pátio da cava da pedreira (11/12/2026, a Parte C, lote 2: era a cava de prova; ChaoDeLakewood.PatiosDoLote2.cs).</summary>
        public const string NomeDaCava = "Cava da pedreira";
        /// <summary>
        /// A cava de prova fica a 60 m ao norte do ponto da pedreira. (A revisão do C4, 11/12/2026: o projeto dizia 40 m, mas a
        /// Quarry Road sai do ponto para o noroeste e, a 40 m, a pista passava a 3 m do canto sudoeste da cava: o asfalto e o
        /// talude da estrada, que vêm depois dos pátios no Altura, enchiam esse canto. A 60 m, a cava fica a 20,7 m da linha da
        /// pista e o talude dela, a 14,7 m, fora do alcance da estrada.)
        /// </summary>
        public const float DistanciaDaCava = 60f;
        /// <summary>O Corte desce no máximo isto (m).</summary>
        public const float ProfundidadeMaxima = 12f;
        /// <summary>A rampa do Corte não passa disto (25%): mais íngreme, só o aviso no log.</summary>
        public const float RampaMaxima = 0.25f;
        /// <summary>O lado da célula do índice dos pátios (m).</summary>
        public const float CelulaDosPatios = 128f;

        /// <summary>
        /// Os pátios dos lugares (fixos depois do construtor; as bases militares vêm primeiro). (O projeto o chamava de "Patios", mas
        /// esse nome já é o das malhas dos cruzamentos das estradas, ChaoDeLakewood.Estradas.cs.)
        /// </summary>
        public IReadOnlyList<PatioDoLugar> PatiosNoChao => _patios;
        /// <summary>Quantas células do índice têm algum pátio.</summary>
        public int CelulasComPatios { get; private set; }

        readonly List<PatioDoLugar> _patios = new List<PatioDoLugar>();
        // o índice (fechado no fim do construtor): os pátios de cada célula (todos e só os que mexem na altura); null = nenhum
        PatioDoLugar[] _vetorDosPatios = new PatioDoLugar[0];
        Vector2[] _eixosU, _eixosV;
        short[][] _celulasDosPatios, _celulasDaAltura;
        int _nxDosPatios, _nzDosPatios;
        // as primeiras do _patios são as bases militares (o NaBaseMilitar)
        int _basesNosPatios;
        System.Diagnostics.Stopwatch _relogioDosPatios;

        /// <summary>O raio do círculo que contém o pátio (sem o talude). (O "RaioDoPatio" já é o dos cruzamentos das estradas.)</summary>
        public static float RaioDoPatioDoLugar(in PatioDoLugar p) => p.Circulo ? p.Meio.x : p.Meio.magnitude;

        /// <summary>O (u, v) do meio do degrau mais fundo do Corte (para ir ao fundo e mandar alguém até lá).</summary>
        public static Vector2 FundoDoCorte(in PatioDoLugar p)
        {
            if (p.Circulo) return Vector2.zero;
            float rampa = LarguraDaRampaDe(p);
            float inicio = p.Meio.y - rampa;
            int degraus = Mathf.Max(1, p.Degraus);
            float faixa = (inicio + p.Meio.y) / degraus;
            return new Vector2(0f, inicio - faixa * 0.5f);
        }

        static float LarguraDaRampaDe(in PatioDoLugar p) => Mathf.Clamp(p.LarguraDaRampa, 0f, Mathf.Max(0f, p.Meio.y * 2f - 2f));

        // o comprimento da descida da rampa (ao longo de +u): o pátio inteiro menos o patamar do fim (um quadrado da largura
        // dela, na altura do fundo, onde ela encontra o degrau mais fundo sem o degrau: o NavMesh passa)
        static float DescidaDaRampa(in PatioDoLugar p) => Mathf.Max(0.01f, 2f * p.Meio.x - Mathf.Min(LarguraDaRampaDe(p), p.Meio.x));

        // ------------------------------------------------------------------ a montagem (no construtor)

        // os pátios em código: as bases militares (o círculo de 36 m sem árvores, que era o NaBaseMilitar) e a cava de prova
        // na pedreira. Não dependem dos lotes (vêm antes do MontarOsLotes)
        void MontarOsPatios()
        {
            _relogioDosPatios = System.Diagnostics.Stopwatch.StartNew();
            _patios.Clear();
            if (Mapa.lugares != null)
                foreach (var lugar in Mapa.lugares)
                    if (lugar != null && lugar.tipo == TipoDeLugarDoMapa.BaseMilitar)
                        _patios.Add(new PatioDoLugar
                        {
                            Nome = $"Base militar {lugar.nome}", Tipo = TipoDoPatioDoLugar.SemArvores, Centro = lugar.ponto,
                            Meio = new Vector2(RaioDoPatioDaBase, 0f), Altura = float.NaN, Grama = 0.3f, Cascalho = 0.5f, SemArvores = true,
                        });
            _basesNosPatios = _patios.Count;
            // (11/12/2026, a Parte C, lote 2) a cava da pedreira e o fosso da arena (ChaoDeLakewood.PatiosDoLote2.cs), no lugar da cava de prova
            CavaDaPedreira();
            // (o T4, 11/12/2026) o relógio para aqui e volta no PatiosDosLugares: o "[Pátios] … em N ms" contava também o
            // MontarOsLotes e o registro, que ficam no meio (uns 150 a 200 ms; os pátios mesmo levam menos de 1 ms)
            _relogioDosPatios.Stop();
        }

        // os pátios dos lugares do registro (depois dele): o terreiro (os 2 lotes + 6 m, no quadro do par) e o milharal de cada
        // fazenda (as Farm N, ativas ou não: o chão é físico, vale sempre). Não mexem na altura. Fecha o índice
        void PatiosDosLugares()
        {
            if (_relogioDosPatios == null) _relogioDosPatios = System.Diagnostics.Stopwatch.StartNew();
            else _relogioDosPatios.Start();
            foreach (var l in _lugares)
            {
                if (l == null || l.Tipo != TipoDoLugarC.Fazenda || l.Numero <= 0) continue;
                float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
                if (l.Lotes != null)
                    foreach (int i in l.Lotes)
                    {
                        if (i < 0 || i >= TodosOsLotes.Count || TodosOsLotes[i] == null) continue;
                        foreach (var c in TodosOsLotes[i].Cantos())
                        {
                            var uv = l.NoPar(c);
                            u0 = Mathf.Min(u0, uv.x); u1 = Mathf.Max(u1, uv.x);
                            v0 = Mathf.Min(v0, uv.y); v1 = Mathf.Max(v1, uv.y);
                        }
                    }
                if (u1 > u0)
                {
                    const float folga = 6f;
                    _patios.Add(new PatioDoLugar
                    {
                        Nome = $"Terreiro da {l.NomeNaTela}", Tipo = TipoDoPatioDoLugar.Terreiro,
                        Centro = l.DoPar(new Vector2((u0 + u1) * 0.5f, (v0 + v1) * 0.5f)), Giro = l.GiroDoPar,
                        Meio = new Vector2((u1 - u0) * 0.5f + folga, (v1 - v0) * 0.5f + folga), Altura = float.NaN,
                        Grama = 0.4f, Cascalho = 0.6f, SemArvores = true,
                    });
                }
                if (l.Milharal.width > 0f && l.Milharal.height > 0f)
                    _patios.Add(new PatioDoLugar
                    {
                        Nome = $"Milharal da {l.NomeNaTela}", Tipo = TipoDoPatioDoLugar.SemArvores, Centro = l.DoPar(l.Milharal.center),
                        Giro = l.GiroDoPar, Meio = l.Milharal.size * 0.5f, Altura = float.NaN, Grama = 0.6f, Cascalho = 0f, SemArvores = true,
                    });
            }
            PatiosDoLote2();   // (11/12/2026, a Parte C, lote 2: o Degrau da cidade, a faixa da pedreira e o pátio da serraria)
            PatiosDoLote3();   // (12/12/2026, a Parte C, lote 3: o aceiro da gota, a fila e a pista do Fort Crowley; o corpo é do F10a)
            FecharOIndiceDosPatios();
            ConferirOsLotesNosPatios();
            _relogioDosPatios.Stop();
            if (Application.isPlaying)
            {
                int cortes = 0;
                foreach (var p in _patios) if (p.Tipo == TipoDoPatioDoLugar.Corte) cortes++;
                Debug.Log($"[Pátios] {_patios.Count} pátios ({cortes} cortes) em {_relogioDosPatios.Elapsed.TotalMilliseconds:0.0} ms; o índice com {CelulasComPatios} células.");
            }
        }

        // a altura de um Patamar ou de um Corte sem ela (NaN): a média do relevo no pátio (5 × 5 pontos), arredondada em 10 cm
        PatioDoLugar Nivelado(PatioDoLugar p)
        {
            if (!p.MexeNaAltura || !float.IsNaN(p.Altura)) return p;
            float soma = 0f;
            int n = 0;
            for (int j = 0; j <= 4; j++)
            for (int i = 0; i <= 4; i++)
            {
                var uv = p.Circulo
                    ? new Vector2(Mathf.Lerp(-p.Meio.x, p.Meio.x, i / 4f), Mathf.Lerp(-p.Meio.x, p.Meio.x, j / 4f)) * 0.7071f
                    : new Vector2(Mathf.Lerp(-p.Meio.x, p.Meio.x, i / 4f), Mathf.Lerp(-p.Meio.y, p.Meio.y, j / 4f));
                var q = p.DoPatio(uv);
                soma += Relevo.Altura(q.x, q.y);
                n++;
            }
            p.Altura = Mathf.Round(soma / n * 10f) / 10f;
            if (p.Tipo == TipoDoPatioDoLugar.Corte && !p.Circulo && p.Meio.x > 0f)
            {
                float inclinacao = Mathf.Clamp(p.Profundidade, 0f, ProfundidadeMaxima) / DescidaDaRampa(p);
                if (LarguraDaRampaDe(p) > 0f && inclinacao > RampaMaxima + 1e-4f && Application.isPlaying)
                    Debug.LogWarning($"[Pátios] A rampa do corte {p.Nome} ficou com {inclinacao * 100f:0}% (mais de {RampaMaxima * 100f:0}%).");
            }
            return p;
        }

        // o índice: uma grade de 128 m sobre o mapa, com os pátios de cada célula (todos, até onde a grama, o cascalho e as
        // árvores mudam; e só os que mexem na altura, até o fim do talude)
        void FecharOIndiceDosPatios()
        {
            int n = Mathf.Min(_patios.Count, short.MaxValue);
            _vetorDosPatios = new PatioDoLugar[n];
            _eixosU = new Vector2[n];
            _eixosV = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                _vetorDosPatios[i] = _patios[i];
                _eixosU[i] = _patios[i].EixoU;
                _eixosV[i] = _patios[i].EixoV;
            }
            int nx = _nxDosPatios = Mathf.Max(1, Mathf.CeilToInt(Mapa.largura / CelulaDosPatios));
            int nz = _nzDosPatios = Mathf.Max(1, Mathf.CeilToInt(Mapa.comprimento / CelulaDosPatios));
            var todas = new List<short>[nx * nz];
            var daAltura = new List<short>[nx * nz];
            void Marcar(List<short>[] celulas, int i, float raio)
            {
                var c = _vetorDosPatios[i].Centro;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((c.x - raio) / CelulaDosPatios)), i1 = Mathf.Min(nx - 1, Mathf.FloorToInt((c.x + raio) / CelulaDosPatios));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((c.y - raio) / CelulaDosPatios)), j1 = Mathf.Min(nz - 1, Mathf.FloorToInt((c.y + raio) / CelulaDosPatios));
                for (int j = j0; j <= j1; j++)
                for (int k = i0; k <= i1; k++)
                    (celulas[j * nx + k] ??= new List<short>(2)).Add((short)i);
            }
            for (int i = 0; i < n; i++)
            {
                var p = _vetorDosPatios[i];
                float raio = RaioDoPatioDoLugar(p);
                // (a beira: o talude e as árvores dele, a grama e o cascalho até 3 m fora e o ruído da beira do terreiro)
                Marcar(todas, i, raio + Mathf.Max(p.Talude + 2f, 3f) + 2f);
                if (p.MexeNaAltura) Marcar(daAltura, i, raio + p.Talude + 0.5f);
            }
            _celulasDosPatios = new short[nx * nz][];
            _celulasDaAltura = new short[nx * nz][];
            int comPatios = 0;
            for (int k = 0; k < todas.Length; k++)
            {
                if (todas[k] != null)
                {
                    _celulasDosPatios[k] = todas[k].ToArray();
                    comPatios++;
                }
                if (daAltura[k] != null) _celulasDaAltura[k] = daAltura[k].ToArray();
            }
            CelulasComPatios = comPatios;
        }

        // nenhum lote ocupado pode cair num Corte ou num Patamar (com o talude): o patamar dos lotes não lê o Altura e ignoraria
        // o pátio. No lote 1, a cava de prova fica longe dos lotes
        /// <summary>(12/12/2026, a Parte C, lote 3) Os pátios do Fort Crowley (o F10a, ChaoDeLakewood.PatiosDoLote3.cs): no PatiosDosLugares, antes de fechar o índice.</summary>
        partial void PatiosDoLote3();

        void ConferirOsLotesNosPatios()
        {
            for (int i = 0; i < _vetorDosPatios.Length; i++)
            {
                var p = _vetorDosPatios[i];
                if (!p.MexeNaAltura) continue;
                float meioU = p.Meio.x + p.Talude, meioV = (p.Circulo ? p.Meio.x : p.Meio.y) + p.Talude;
                var falso = new LoteDoMapa { meio = p.Centro, giro = p.Giro, largura = meioU * 2f, fundo = meioV * 2f };
                float alcance = Mathf.Sqrt(meioU * meioU + meioV * meioV);
                foreach (var l in Lotes)
                {
                    if (!l.Ocupado) continue;
                    // (12/12/2026, a Parte C, lote 3) as 8 casas da cidade do clã ficam no Corte da cava de propósito (no degrau da
                    // cidade; a altura delas é a do degrau, o F11a), e o fosso da arena fica a 9 m da Casa 4: os dois não são erro
                    if (l.Lote.cidade == LugaresDaParteC.NomeDaCidadeDoCla) continue;
                    float r = alcance + 0.5f * Mathf.Sqrt(l.Lote.largura * l.Lote.largura + l.Lote.fundo * l.Lote.fundo);
                    if ((l.Lote.meio - p.Centro).sqrMagnitude > r * r) continue;
                    if (!LoteDoMapa.Encostam(l.Lote, falso)) continue;
                    Debug.LogError(p.Tipo == TipoDoPatioDoLugar.Corte
                        ? $"[Pátios] ERRO: o lote {l.Indice} está dentro do corte {p.Nome}."
                        : $"[Pátios] ERRO: o lote {l.Indice} está dentro do patamar {p.Nome}.");
                }
            }
        }

        // ------------------------------------------------------------------ as consultas (seguras em várias threads)

        short[] PatiosNaCelula(short[][] celulas, float x, float z)
        {
            if (celulas == null) return null;
            int i = Mathf.FloorToInt(x / CelulaDosPatios), j = Mathf.FloorToInt(z / CelulaDosPatios);
            if ((uint)i >= (uint)_nxDosPatios || (uint)j >= (uint)_nzDosPatios) return null;
            return celulas[j * _nxDosPatios + i];
        }

        // a distância do ponto até o pátio i (0 dentro) e o (u, v) dele no pátio (no círculo, o deslocamento no mapa)
        float DistanciaAoPatio(int i, float x, float z, out Vector2 uv)
        {
            ref readonly var p = ref _vetorDosPatios[i];
            float qx = x - p.Centro.x, qz = z - p.Centro.y;
            if (p.Meio.y <= 0f)
            {
                uv = new Vector2(qx, qz);
                return Mathf.Max(0f, Mathf.Sqrt(qx * qx + qz * qz) - p.Meio.x);
            }
            var eu = _eixosU[i];
            var ev = _eixosV[i];
            uv = new Vector2(qx * eu.x + qz * eu.y, qx * ev.x + qz * ev.y);
            float du = Mathf.Max(Mathf.Abs(uv.x) - p.Meio.x, 0f), dv = Mathf.Max(Mathf.Abs(uv.y) - p.Meio.y, 0f);
            return Mathf.Sqrt(du * du + dv * dv);
        }

        /// <summary>A distância do ponto do mapa até o pátio de índice i em <see cref="PatiosNoChao"/> (0 dentro; sem o índice, infinita).</summary>
        public float DistanciaDoPatio(int i, float x, float z) =>
            i >= 0 && i < _vetorDosPatios.Length ? DistanciaAoPatio(i, x, z, out _) : float.MaxValue;

        /// <summary>O primeiro pátio que contém o ponto do mapa (até "folga" fora dele): o índice em <see cref="PatiosNoChao"/>, ou -1.</summary>
        public int PatioEm(float x, float z, float folga = 0f)
        {
            var cel = PatiosNaCelula(_celulasDosPatios, x, z);
            if (cel == null) return -1;
            for (int k = 0; k < cel.Length; k++)
                if (DistanciaAoPatio(cel[k], x, z, out _) <= folga) return cel[k];
            return -1;
        }

        /// <summary>O ponto do mapa está num pátio que mexe na altura (o Patamar e o Corte, com o talude): a ação 51 o tira das somas.</summary>
        public bool NoChaoDeUmPatio(float x, float z)
        {
            var cel = PatiosNaCelula(_celulasDaAltura, x, z);
            if (cel == null) return false;
            for (int k = 0; k < cel.Length; k++)
                if (DistanciaAoPatio(cel[k], x, z, out _) <= _vetorDosPatios[cel[k]].Talude + 0.5f) return true;
            return false;
        }

        // o alvo do Corte num ponto (u, v) do pátio (fora dele, o da beira mais perto): a rampa na faixa da beira +v, descendo
        // ao longo de +u da altura do pátio até o fundo (com o patamar do fim na altura do fundo); no resto, os degraus ao
        // longo de v (o k = 0 o mais raso, na beira -v; o último, o mais fundo, encostado na rampa)
        static float AlvoDoCorte(in PatioDoLugar p, Vector2 uv)
        {
            float prof = Mathf.Clamp(p.Profundidade, 0f, ProfundidadeMaxima);
            if (p.Meio.y <= 0f) return p.Altura - prof;
            float u = Mathf.Clamp(uv.x, -p.Meio.x, p.Meio.x), v = Mathf.Clamp(uv.y, -p.Meio.y, p.Meio.y);
            float rampa = LarguraDaRampaDe(p);
            float inicio = p.Meio.y - rampa;
            if (rampa > 0f && v >= inicio) return p.Altura - prof * Mathf.Clamp01((u + p.Meio.x) / DescidaDaRampa(p));
            int degraus = Mathf.Max(1, p.Degraus);
            float f = (v + p.Meio.y) / Mathf.Max(0.01f, inicio + p.Meio.y);
            int k = Mathf.Clamp((int)(f * degraus), 0, degraus - 1);
            return p.Altura - prof * (k + 1) / degraus;
        }

        // o chão com os pátios que mexem na altura (o Altura, depois do bunker e antes dos lotes): o Patamar plano na altura
        // dele, com o talude até o chão de fora; o Corte só corta (o que está abaixo fica), com o talude na beira
        float ChaoDosPatios(float x, float z, float h)
        {
            var cel = PatiosNaCelula(_celulasDaAltura, x, z);
            if (cel == null) return h;
            for (int k = 0; k < cel.Length; k++)
            {
                int i = cel[k];
                ref readonly var p = ref _vetorDosPatios[i];
                float d = DistanciaAoPatio(i, x, z, out var uv);
                float talude = Mathf.Max(p.Talude, 0.01f);
                if (d > talude) continue;
                if (p.Tipo == TipoDoPatioDoLugar.Corte)
                {
                    float alvo = AlvoDoCorte(p, uv);
                    if (d > 0f) alvo = Mathf.Lerp(alvo, h, Geo.Suave(0f, talude, d));
                    h = Mathf.Min(h, alvo);
                }
                else h = d <= 0f ? p.Altura : Mathf.Lerp(p.Altura, h, Geo.Suave(0f, talude, d));
            }
            return h;
        }

        /// <summary>Sem árvores: os pátios com o SemArvores (o Patamar e o Corte até 2 m depois do talude; os outros, só dentro).</summary>
        public bool SemArvoresNosPatios(float x, float z)
        {
            var cel = PatiosNaCelula(_celulasDosPatios, x, z);
            if (cel == null) return false;
            for (int k = 0; k < cel.Length; k++)
            {
                int i = cel[k];
                ref readonly var p = ref _vetorDosPatios[i];
                if (!p.SemArvores) continue;
                float folga = p.MexeNaAltura ? p.Talude + 2f : 0f;
                if (DistanciaAoPatio(i, x, z, out _) <= folga) return true;
            }
            return false;
        }

        // só as bases militares (as primeiras dos pátios): o círculo de 36 m
        bool NasBasesDosPatios(float x, float z)
        {
            var cel = PatiosNaCelula(_celulasDosPatios, x, z);
            if (cel == null) return false;
            for (int k = 0; k < cel.Length; k++)
                if (cel[k] < _basesNosPatios && DistanciaAoPatio(cel[k], x, z, out _) <= 0f) return true;
            return false;
        }

        // o quanto da grama densa fica (0 a 1): a do pátio dentro, passando a 1 na beira (2 m; no Corte, o talude e mais 1 m)
        float GramaDosPatios(float x, float z)
        {
            var cel = PatiosNaCelula(_celulasDosPatios, x, z);
            if (cel == null) return 1f;
            float f = 1f;
            for (int k = 0; k < cel.Length; k++)
            {
                int i = cel[k];
                ref readonly var p = ref _vetorDosPatios[i];
                if (p.Grama >= 1f) continue;
                float beira = p.MexeNaAltura ? p.Talude + 1f : 2f;
                float d = DistanciaAoPatio(i, x, z, out _);
                if (d > beira) continue;
                f = Mathf.Min(f, Mathf.Lerp(p.Grama, 1f, Geo.Suave(0f, beira, d)));
            }
            return f;
        }

        // o quanto o chão é cascalho (ou terra, no Terreiro) para os pesos das texturas, com a beira de 3 m (no Corte, o talude
        // e mais 1 m) e, nos que não mexem na altura, a beira torta pelo ruído
        float CascalhoDosPatios(float x, float z, out bool terra)
        {
            terra = false;
            var cel = PatiosNaCelula(_celulasDosPatios, x, z);
            if (cel == null) return 0f;
            float c = 0f;
            for (int k = 0; k < cel.Length; k++)
            {
                int i = cel[k];
                ref readonly var p = ref _vetorDosPatios[i];
                if (p.Cascalho <= 0f) continue;
                float alcance = p.MexeNaAltura ? Mathf.Max(3f, p.Talude + 1f) : 3f;
                float d = DistanciaAoPatio(i, x, z, out _);
                if (!p.MexeNaAltura) d += 1.5f * _sorte.Amostra(x / 9f + 31f, z / 9f - 17f);
                if (d > alcance) continue;
                float w = p.Cascalho * (1f - Geo.Suave(0f, alcance, d));
                if (w > c)
                {
                    c = w;
                    terra = p.Tipo == TipoDoPatioDoLugar.Terreiro;
                }
            }
            return c;
        }
    }
}
