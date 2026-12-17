using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>Onde fica uma vaga de um lugar da Parte C.</summary>
    /// <remarks>(12/12/2026, a Parte C, lote 3: só cresce no fim) o setor do forte, dentro de um abrigo, o fosso e a jaula da
    /// arena, o salão e as salas da usina.</remarks>
    public enum OndeDaVaga : byte { Poste, Trator, Casa, Celeiro, Milharal, Terreiro, Escombros, Teste, Setor, Dentro, Fosso, Jaula, Salao, Sala }

    /// <summary>Quando a vaga pode nascer (as de fora, sem teto, só à noite ou com o tempo fechado).</summary>
    public enum QuandoDaVaga : byte { Sempre, NoiteOuTempoFechado }

    /// <summary>O que nasce na vaga.</summary>
    public enum TipoDaVaga : byte { Oco, Trabalho, Corredor, Brutamonte, Chefe }

    /// <summary>Uma vaga de um lugar: o ponto no quadro do par, o giro, o modo do preso, onde, quando e o tipo.</summary>
    public struct VagaDoLugar
    {
        public sbyte vaga;
        /// <summary>O ponto no quadro do par (u, v). No lugar de teste: em volta do Centro (os eixos do par).</summary>
        public Vector2 noPar;
        /// <summary>O giro no quadro do par (graus; 0 = o +v, para os fundos).</summary>
        public float giroNoPar;
        /// <summary>O ModoPreso (0: solto).</summary>
        public byte modo;
        public OndeDaVaga onde;
        public QuandoDaVaga quando;
        public TipoDaVaga tipo;
        /// <summary>(12/12/2026, a Parte C, lote 3) Na vaga do tipo Chefe: qual chefe (o padrão, 0, é o Blindado, como antes).</summary>
        public QualChefe chefe;
        /// <summary>(12/12/2026, a Parte C, lote 3: o F10b) O Oco da vaga nasce soldado (o capacete e o colete).</summary>
        public bool soldado;
        /// <summary>
        /// (12/12/2026, a Parte C, lote 3: o F13) A altura da vaga acima do chão do mapa no ponto (m; 0, o padrão: no chão). A sala
        /// de controle da usina, no mezanino, a 5 m; o piso do salão, 0,1 m.
        /// </summary>
        public float acima;
    }

    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C2a) As vagas dos zumbis de cada lugar, por desenho e estado. Puro: só lê
    /// o registro e o kit (KitDaFazenda.Arranjo); o mesmo lugar, o mesmo estado, a mesma hora e o mesmo dia dão as mesmas vagas.
    /// </summary>
    public static partial class ZumbisDoLugarC
    {
        /// <summary>O teto de vivos por lugar.</summary>
        public const int MaxVivos = 8;
        /// <summary>A âncora: pedida a até 200 m (a menos de 15 m/s); o lado = a caixa + 20 m (até 160); solta a mais de 300 m.</summary>
        public const float AncorarAte = 200f, VelocidadeQueAncora = 15f, FolgaDoLado = 20f, LadoMaximo = 160f, SoltarAlem = 300f;
        /// <summary>Povoar a até 180 m; a vista só conta a menos de 120 m (no milharal, 25 m); guardar sem ninguém a 220 m.</summary>
        public const float PovoarAte = 180f, VistaQueImpede = 120f, VistaNoMilharal = 25f, GuardarAlem = 220f;
        /// <summary>O reforço: 5 dias depois de o lugar ficar vazio.</summary>
        public const int DiasDoReforco = 5;
        /// <summary>Os bits 32 a 63 dos mortos: a vaga v voltou como errante no reforço (o bit 32 + v).</summary>
        public const int BitDoErrante = 32;
        /// <summary>
        /// O lugar de teste: os 3 presos (as vagas 10 a 12), o chefe da ação 15 (a vaga 15) e o recorte da zona segura na torre,
        /// em volta do Centro (pelos eixos do par: x ao longo do EixoU, y ao longo do EixoV).
        /// </summary>
        // (11/12/2026, a revisão do C2: os pontos são os que o C2c publicou no LugaresNaCena, o dono das peças do Teste; antes,
        // o recorte ficava a 3 m da torre de verdade e os presos em outros pontos)
        public static Vector2[] PresosDoTeste => LugaresNaCena.PresosNoTeste;
        public static Vector2 TorreDoTeste => LugaresNaCena.TorreNoTeste;
        public static readonly Vector2 ChefeDoTeste = new Vector2(0f, -6f);
        public const float ZonaDoTeste = LugaresNaCena.ZonaSeguraDoTeste, RecorteDoTeste = LugaresNaCena.RecorteDoTeste;
        public const sbyte VagaDoChefeDoTeste = 15;

        // ---------------------------------------------------------------- (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.4)

        /// <summary>O teto de vivos do lugar: a fazenda e o Teste 8; o setor do forte 16; a pedreira (a arena) 13; a usina 12.</summary>
        public static int MaxVivosDe(LugarDaParteC l)
        {
            if (l == null) return MaxVivos;
            switch (l.Tipo)
            {
                case TipoDoLugarC.FortCrowley: return l.Numero >= 1 ? RegrasDoLote3.VivosNoSetor : MaxVivos;
                case TipoDoLugarC.Pedreira: return RegrasDoLote3.VivosNaArena;
                case TipoDoLugarC.Usina: return RegrasDoLote3.VivosNaUsina;
                default: return MaxVivos;
            }
        }

        /// <summary>A âncora do lugar: pedida a até 200 m (como antes); o setor do forte a 140 m; a usina a 120 m.</summary>
        public static float AncorarAteDe(LugarDaParteC l) =>
            l == null ? AncorarAte
            : l.Tipo == TipoDoLugarC.FortCrowley && l.Numero >= 1 ? RegrasDoLote3.AncorarOSetor
            : l.Tipo == TipoDoLugarC.Usina ? RegrasDoLote3.AncorarAUsina
            : AncorarAte;

        /// <summary>O povoar do lugar: a até 180 m (como antes); o setor do forte a 130 m; a usina a 90 m.</summary>
        public static float PovoarAteDe(LugarDaParteC l) =>
            l == null ? PovoarAte
            : l.Tipo == TipoDoLugarC.FortCrowley && l.Numero >= 1 ? RegrasDoLote3.PovoarOSetor
            : l.Tipo == TipoDoLugarC.Usina ? RegrasDoLote3.PovoarAUsina
            : PovoarAte;

        /// <summary>
        /// O lugar fica Vazio quando as vagas todas morrem, e o reforço o devolve ao estado inicial (o <see cref="LugarDaParteC.EstadoInicial"/>):
        /// a fazenda, o setor do forte e a usina. A pedreira tem o reforço dela (o chefe da arena, o F12).
        /// </summary>
        public static bool ViraVazio(LugarDaParteC l) =>
            l != null && (l.Tipo == TipoDoLugarC.Fazenda || l.Tipo == TipoDoLugarC.FortCrowley || l.Tipo == TipoDoLugarC.Usina);

        /// <summary>F10b (ZombieManager.Forte.cs): as vagas do setor do forte (a mãe, Numero 0, não tem). Sem o F10b, nenhuma.</summary>
        static partial void DoForte(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida);
        /// <summary>F12 (onda 2, ZombieManager.Arena.cs): as vagas da arena da pedreira.</summary>
        static partial void DaArena(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida);
        /// <summary>F13 (onda 2, ZombieManager.Usina.cs): as vagas da usina, por sala.</summary>
        static partial void DaUsina(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida);

        /// <summary>As vagas do lugar agora (uma lista nova). Vazio fora do Hostil e fora das fazendas.</summary>
        public static List<VagaDoLugar> De(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos = 0)
        {
            var saida = new List<VagaDoLugar>(10);
            De(l, e, noite, dia, mortos, saida);
            return saida;
        }

        /// <summary>
        /// As vagas do lugar (na lista dada, limpa antes): os presos (o espantalho, o rastejante), a casa, o celeiro e as do
        /// milharal (de dia) ou do terreiro (à noite), pelo desenho e pelo estado da fazenda. Os errantes do reforço (os bits 32+
        /// dos <paramref name="mortos"/>) ficam no terreiro, à noite ou com o tempo fechado.
        /// </summary>
        public static void De(LugarDaParteC l, EstadoDoLugar e, bool noite, int dia, long mortos, List<VagaDoLugar> saida)
        {
            saida.Clear();
            // (12/12/2026, a Parte C, lote 3: o F0) o plano por tipo: o forte (o F10b), a arena (o F12) e a usina (o F13), cada um
            // no seu arquivo; os outros tipos (o Teste, as bases, os rivais) continuam sem vagas aqui
            if (l != null && l.Tipo != TipoDoLugarC.Fazenda)
            {
                switch (l.Tipo)
                {
                    case TipoDoLugarC.FortCrowley: DoForte(l, e, noite, dia, mortos, saida); break;
                    case TipoDoLugarC.Pedreira: DaArena(l, e, noite, dia, mortos, saida); break;
                    case TipoDoLugarC.Usina: DaUsina(l, e, noite, dia, mortos, saida); break;
                }
                return;
            }
            if (l == null || l.Tipo != TipoDoLugarC.Fazenda || l.Desenho == DesenhoDaFazenda.SitioAntigo) return;
            if (e != EstadoDoLugar.Hostil) return;
            var a = KitDaFazenda.Arranjo(l.Desenho);
            bool temMilho = l.Milharal.width > 0f && l.Milharal.height > 0f;
            int s = l.Semente;
            switch (l.EstadoDaFazenda)
            {
                case EstadoDaFazenda.Queimada:
                    // a ruína não tem teto: de dia só com o tempo fechado
                    for (sbyte v = 2; v <= 3; v++) Por(saida, v, Perto(a.Casa, 3f, s, dia, v), Giro(s, dia, v), OndeDaVaga.Escombros, QuandoDaVaga.NoiteOuTempoFechado, TipoComum(s, dia, v));
                    break;
                case EstadoDaFazenda.Fortificada:
                    Por(saida, 2, Perto(a.Celeiro, 3f, s, dia, 2), Giro(s, dia, 2), OndeDaVaga.Celeiro, QuandoDaVaga.Sempre, TipoComum(s, dia, 2));
                    Por(saida, 3, Perto(a.Celeiro, 3f, s, dia, 3), Giro(s, dia, 3), OndeDaVaga.Celeiro, QuandoDaVaga.Sempre, TipoComum(s, dia, 3));
                    // o milharal colhido não é sombra: de dia, os do terreiro ficam no celeiro
                    for (sbyte v = 4; v <= 5; v++)
                    {
                        if (noite) Por(saida, v, NoTerreiro(a, s, dia, v), Giro(s, dia, v), OndeDaVaga.Terreiro, QuandoDaVaga.Sempre, TipoComum(s, dia, v));
                        else Por(saida, v, Perto(a.Celeiro, 3f, s, dia, v), Giro(s, dia, v), OndeDaVaga.Celeiro, QuandoDaVaga.Sempre, TipoComum(s, dia, v));
                    }
                    break;
                default:
                {
                    bool intacta = l.EstadoDaFazenda == EstadoDaFazenda.Intacta;
                    bool sullivan = intacta && l.Desenho == DesenhoDaFazenda.Sullivan;
                    if (sullivan && temMilho)
                    {
                        PontoDoEspantalho(l, a, out var pe, out float giro);
                        Por(saida, 0, pe, giro, OndeDaVaga.Poste, QuandoDaVaga.Sempre, TipoDaVaga.Oco, Zumbi.Espantalho);
                    }
                    if (sullivan && a.TemTrator && Sorte01(s, 1, 4040) < 0.4f)
                    {
                        PontoDoRastejante(a, out var pr, out float giro);
                        Por(saida, 1, pr, giro, OndeDaVaga.Trator, QuandoDaVaga.Sempre, TipoDaVaga.Oco, Zumbi.Rastejante);
                    }
                    Por(saida, 2, Perto(a.Casa, 1.5f, s, dia, 2), Giro(s, dia, 2), OndeDaVaga.Casa, QuandoDaVaga.Sempre, TipoComum(s, dia, 2));
                    Por(saida, 3, Perto(a.Celeiro, 2.5f, s, dia, 3), Giro(s, dia, 3), OndeDaVaga.Celeiro, QuandoDaVaga.Sempre, TipoComum(s, dia, 3));
                    // 3 a 5 (a Sullivan e a saqueada) ou 2 a 4 (as outras intactas), pela semente e pelo dia
                    int k = (intacta && !sullivan ? 2 : 3) + Mistura(s, dia, 5151) % 3;
                    bool corredor = false, bruto = false;
                    for (int i = 0; i < k; i++)
                    {
                        sbyte v = (sbyte)(4 + i);
                        var tipo = TipoComum(s, dia, v);
                        if (noite)
                        {
                            // à noite, uma vaga do terreiro vira Corredor (30%)
                            if (!corredor && Sorte01(s, dia, 3030) < 0.3f) { tipo = TipoDaVaga.Corredor; corredor = true; }
                            Por(saida, v, NoTerreiro(a, s, dia, v), Giro(s, dia, v), OndeDaVaga.Terreiro, QuandoDaVaga.Sempre, tipo);
                        }
                        else if (temMilho)
                        {
                            // na do milho, 5% de um Brutamonte do lugar numa vaga do milharal
                            if (!bruto && l.Desenho == DesenhoDaFazenda.DoMilho && Sorte01(s, dia, 505) < 0.05f) { tipo = TipoDaVaga.Brutamonte; bruto = true; }
                            Por(saida, v, NoMilharal(l.Milharal, s, dia, v), Giro(s, dia, v), OndeDaVaga.Milharal, QuandoDaVaga.Sempre, tipo);
                        }
                        else Por(saida, v, Perto(a.Celeiro, 3f, s, dia, v), Giro(s, dia, v), OndeDaVaga.Celeiro, QuandoDaVaga.Sempre, tipo);   // (sem milharal: a sombra do celeiro)
                    }
                    break;
                }
            }
            // os errantes do reforço: no terreiro, à noite ou com o tempo fechado (a vaga do plano que voltou, ou uma a mais)
            long errantes = (long)((ulong)mortos >> BitDoErrante);
            if (errantes == 0) return;
            for (int v = 0; v < 32; v++)
            {
                if ((errantes & (1L << v)) == 0) continue;
                var vaga = new VagaDoLugar
                {
                    vaga = (sbyte)v, noPar = NoTerreiro(a, s, dia, v), giroNoPar = Giro(s, dia, v), onde = OndeDaVaga.Terreiro,
                    quando = QuandoDaVaga.NoiteOuTempoFechado, tipo = TipoDaVaga.Oco,
                };
                int i = saida.FindIndex(x => x.vaga == v);
                if (i >= 0) saida[i] = vaga;
                else saida.Add(vaga);
            }
        }

        /// <summary>
        /// O poste do espantalho (para o montador e o C3): o do <see cref="LugaresNaCena.PosteDoEspantalhoNoPar"/> (a beira do
        /// milharal mais perto da casa, no meio dela, 1 m para fora); o Oco 0,2 m na frente do poste (o <see cref="KitDaFazenda.PeDoOcoNoPoste"/>), de frente para a casa. O giro é o do Oco (o -z do poste).
        /// </summary>
        public static void PosteDoEspantalho(LugarDaParteC l, out Vector2 posteNoPar, out float giroDoOcoNoPar)
        {
            var a = KitDaFazenda.Arranjo(l.Desenho);
            PontoDoEspantalho(l, a, out var pe, out giroDoOcoNoPar);
            var frente = DirecaoDoGiro(giroDoOcoNoPar);
            posteNoPar = pe + frente * KitDaFazenda.PeDoOcoNoPoste.z;   // (o pé fica em -z do poste: o poste fica atrás dele)
        }

        static void PontoDoEspantalho(LugarDaParteC l, ArranjoDaFazenda a, out Vector2 pe, out float giro)
        {
            // (11/12/2026, a revisão do C2) o poste é o do montador (LugaresNaCena.PosteDoEspantalhoNoPar: a beira do milharal
            // mais perto da casa, 1 m para fora; a peça com o -z para a casa), para o Oco ficar colado na peça que o C2c monta;
            // antes, aqui, o poste ficava a 1,2 m da beira de baixo e o Oco a 0,4 m do poste de verdade
            Vector2 poste, paraCasa;
            if (LugaresNaCena.PosteDoEspantalhoNoPar(l, out poste, out float giroDoPoste))
                paraCasa = DirecaoDoGiro(giroDoPoste + 180f);   // (o -z da peça)
            else
            {
                var m = l.Milharal;
                poste = new Vector2(m.center.x, m.yMin - 1f);
                paraCasa = a.Casa - poste;
                if (paraCasa.sqrMagnitude < 0.01f) paraCasa = new Vector2(0f, -1f);
                paraCasa.Normalize();
            }
            giro = Mathf.Atan2(paraCasa.x, paraCasa.y) * Mathf.Rad2Deg;
            pe = poste - paraCasa * KitDaFazenda.PeDoOcoNoPoste.z;   // 0,2 m para a casa
        }

        // o rastejante: ao lado do trator (o lado de +x dele), meio para baixo dele, com a cabeça para fora
        static void PontoDoRastejante(ArranjoDaFazenda a, out Vector2 p, out float giro)
        {
            var lado = Girar(new Vector2(1f, 0f), a.GiroDoTrator);
            p = a.Trator + lado * 1.1f;
            giro = a.GiroDoTrator + 90f;
        }

        /// <summary>O ponto do lugar de teste (em volta do Centro, pelos eixos do par) no mapa.</summary>
        public static Vector2 NoTesteParaOMapa(LugarDaParteC l, Vector2 local) => l.Centro + l.EixoU * local.x + l.EixoV * local.y;

        /// <summary>O nome do lugar do índice (para os logs).</summary>
        public static string NomeDoLugar(int indice)
        {
            if (indice < 0) return "nenhum";
            var l = LugarDe(indice);
            return l != null ? l.NomeNaTela : $"#{indice}";
        }

        /// <summary>O lugar do registro pelo índice (null sem o Lakewood).</summary>
        public static LugarDaParteC LugarDe(int indice)
        {
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null || indice < 0 || indice >= chao.Lugares.Count) return null;
            return chao.Lugares[indice];
        }

        /// <summary>O zumbi é de uma fazenda (o ofício "Fazendeiro" no saque).</summary>
        public static bool DaFazenda(Zumbi z) => z != null && z.DoLugar >= 0 && LugarDe(z.DoLugar)?.Tipo == TipoDoLugarC.Fazenda;

        // ------------------------------------------------------------------ as contas

        static void Por(List<VagaDoLugar> saida, sbyte v, Vector2 p, float giro, OndeDaVaga onde, QuandoDaVaga quando, TipoDaVaga tipo, byte modo = 0) =>
            saida.Add(new VagaDoLugar { vaga = v, noPar = p, giroNoPar = giro, onde = onde, quando = quando, tipo = tipo, modo = modo });

        // 60% com a roupa de trabalho
        static TipoDaVaga TipoComum(int s, int dia, int v) => Sorte01(s, dia * 31 + v, 6060) < 0.6f ? TipoDaVaga.Trabalho : TipoDaVaga.Oco;

        static float Giro(int s, int dia, int v) => Sorte01(s, dia * 17 + v, 360) * 360f;

        static Vector2 Perto(Vector2 meio, float raio, int s, int dia, int v)
        {
            float ang = Sorte01(s, dia * 13 + v, 11) * Mathf.PI * 2f, r = Mathf.Sqrt(Sorte01(s, dia * 13 + v, 12)) * raio;
            return meio + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
        }

        static Vector2 NoMilharal(Rect m, int s, int dia, int v)
        {
            float x = Mathf.Lerp(m.xMin + 3f, m.xMax - 3f, Sorte01(s, dia * 7 + v, 21));
            float y = Mathf.Lerp(m.yMin + 3f, m.yMax - 3f, Sorte01(s, dia * 7 + v, 22));
            return new Vector2(x, y);
        }

        // o terreiro: entre a casa e o celeiro, da frente até o meio deles (sem espaço entre eles, na frente do par)
        static Vector2 NoTerreiro(ArranjoDaFazenda a, int s, int dia, int v)
        {
            float u0 = a.Casa.x + a.TamanhoDaCasa.x * 0.5f + 2f, u1 = a.Celeiro.x - a.TamanhoDoCeleiro.x * 0.5f - 2f;
            float v0 = 3f, v1 = Mathf.Max(a.Casa.y, a.Celeiro.y);
            if (u1 - u0 < 2f)
            {
                u0 = -5f; u1 = 5f;
                v1 = Mathf.Min(v1, 6f);
            }
            return new Vector2(Mathf.Lerp(u0, u1, Sorte01(s, dia * 5 + v, 31)), Mathf.Lerp(v0, v1, Sorte01(s, dia * 5 + v, 32)));
        }

        /// <summary>A direção (u, v) de um giro no quadro do par (0 = +v).</summary>
        public static Vector2 DirecaoDoGiro(float giro)
        {
            float g = giro * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(g), Mathf.Cos(g));
        }

        // um vetor (u, v) girado como o y do Unity (horário, visto de cima)
        static Vector2 Girar(Vector2 p, float graus)
        {
            float g = graus * Mathf.Deg2Rad, c = Mathf.Cos(g), sn = Mathf.Sin(g);
            return new Vector2(p.x * c + p.y * sn, -p.x * sn + p.y * c);
        }

        internal static int Mistura(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 0x9E3779B1u ^ (uint)b * 0x85EBCA77u ^ (uint)c * 0xC2B2AE3Du;
                h ^= h >> 15; h *= 0x2C1B3C6Du;
                h ^= h >> 12; h *= 0x297A2D39u;
                h ^= h >> 15;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        internal static float Sorte01(int a, int b, int c) => Mistura(a, b, c) / 2147483648f;
    }

    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o C2a; o molde do ZombieManager.Hospital.cs) Os zumbis dos lugares, só no
    /// anfitrião e só com a Parte C ligada. A cada segundo, junto do povoamento, cada lugar ativo:
    /// <list type="number">
    /// <item>a âncora de NavMesh: pedida quando alguém chega a 200 m (a menos de 15 m/s), solta quando todos estão a mais de 300 m;</item>
    /// <item>os presos (o espantalho, o rastejante) nascem logo com a âncora, sem o NavMesh e no ponto exato;</item>
    /// <item>os outros nascem com o NavMesh pronto no centro, a até 180 m, onde ninguém vê (a menos de 120 m; no milharal, 25 m)
    /// e, de dia, fora do sol (o milharal é sombra);</item>
    /// <item>sem ninguém a 220 m, os que não estão atrás de alguém voltam ao pool, e o lugar de cada um fica guardado;</item>
    /// <item>o reforço: 5 dias depois de o lugar ficar vazio, 2 a 4 errantes voltam (no terreiro, à noite ou com o tempo fechado).</item>
    /// </list>
    /// Os mortos (um bit por vaga) e o dia do reforço vão no save (SobreviventesDoMundo.Lugares.cs). O troféu só sai na
    /// primeira morte de cada vaga (a memória dos troféus não se esquece no F1, só numa partida nova).
    /// </summary>
    public partial class ZombieManager
    {
        sealed class ZumbisDoLugar
        {
            public readonly List<(Zumbi z, int id, byte geracao)> vivos = new List<(Zumbi, int, byte)>();
            public List<(Vector3 pos, float giro, sbyte vaga, byte modo)> guardados;
            public bool povoado, ancorado;
            public float ancoradoEm;
            public long mortos;
            public int diaDoReforco = -1;
            // (além do projeto) as vagas que já deram o troféu; o NavMesh no centro pronto; a distância de quem pediu a âncora; as
            // vagas do lugar de teste (os presos da ação 10, o chefe da ação 15)
            public long trofeus;
            public bool pronto;
            public float pedidaA;
            public readonly List<VagaDoLugar> extras = new List<VagaDoLugar>();
        }

        readonly Dictionary<int, ZumbisDoLugar> _lugares = new Dictionary<int, ZumbisDoLugar>();
        readonly List<VagaDoLugar> _planoDoLugar = new List<VagaDoLugar>(12), _planoDaMorte = new List<VagaDoLugar>(12);
        readonly Dictionary<JogadorRede, (Vector3 pos, float quando, float velocidade)> _passoDosJogadores = new Dictionary<JogadorRede, (Vector3, float, float)>();
        readonly List<JogadorRede> _jogadoresQueSairam = new List<JogadorRede>();
        int[] _modelosDeTrabalho;

        // o lugar de teste (as ações 10 e 11): a zona segura de 30 m e o recorte de 10 m na torre
        bool _testePedido, _recorteDoTestePosto;
        AreaLivre _zonaDoTeste;
        bool _temZonaDoTeste;
        (Vector3 centro, float raio) _recorteDoTeste;
        // a ação 13 (o preso de teste, com a posição no log a cada 2 s) e a ação 23 (o Oco que passa ao lado)
        (Zumbi z, int id, byte geracao) _presoDeTeste;
        Vector3 _pontoDoPresoDeTeste;
        float _proximoLogDoPreso;
        (Zumbi z, int id, byte geracao) _andanteDeTeste;
        Vector3 _segundaPernaDoAndante;
        bool _andanteNaPrimeira;

        static ChaoDeLakewood ChaoDosLugares => LakewoodNaCena.Instancia != null ? LakewoodNaCena.Instancia.ChaoNoMapa : null;

        /// <summary>Para conferir (o F1): quantos zumbis dos lugares estão de pé agora.</summary>
        public int ZumbisNosLugares
        {
            get
            {
                int n = 0;
                foreach (var r in _lugares.Values)
                    foreach (var v in r.vivos) if (Vale(v)) n++;
                return n;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarOsLugaresAoComecar()
        {
            SobOMilho = null;
            RecortesDaZonaSegura.Clear();
        }

        // depois do SubsystemRegistration (que zera os ganchos da Parte C): a partida nova zera os lugares
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OuvirAPartidaDosLugares()
        {
            GanchosDaParteC.AoComecarAPartida -= AoComecarAPartidaDosLugares;
            GanchosDaParteC.AoComecarAPartida += AoComecarAPartidaDosLugares;
        }

        static void AoComecarAPartidaDosLugares()
        {
            RecortesDaZonaSegura.Clear();
            var m = Instancia;
            if (m != null) m.ZerarOsLugaresDaPartida();
        }

        // a partida nova (as duas máquinas): solta as âncoras e esquece tudo (os zumbis já voltaram ao pool no Limpar)
        void ZerarOsLugaresDaPartida()
        {
            foreach (var r in _lugares.Values)
                if (r.ancorado) NavMeshDoMundo.Soltar(r);
            _lugares.Clear();
            GanchosDaParteC.AncorasDosLugares.Clear();
            TirarAZonaDoTeste();
            _testePedido = false;
            _presoDeTeste = default;
            _andanteDeTeste = default;
            _passoDosJogadores.Clear();
        }

        /// <summary>O ponto está num recorte de zona segura (no plano: a altura não conta).</summary>
        static bool NoRecorteDaZonaSegura(Vector3 p)
        {
            for (int i = 0; i < RecortesDaZonaSegura.Count; i++)
            {
                var r = RecortesDaZonaSegura[i];
                float dx = p.x - r.centro.x, dz = p.z - r.centro.z;
                if (dx * dx + dz * dz < r.raio * r.raio) return true;
            }
            return false;
        }

        ZumbisDoLugar RegistroDoLugar(int indice)
        {
            if (!_lugares.TryGetValue(indice, out var r)) _lugares[indice] = r = new ZumbisDoLugar();
            return r;
        }

        // os lugares que têm zumbis e âncora: as fazendas ativas (menos o sítio antigo, que nasce vazio) e o lugar de teste
        // (12/12/2026, a Parte C, lote 3) e os 5 setores do Fort Crowley (com a Parte C ligada); a arena e a usina na onda 2
        static bool TemZumbis(LugarDaParteC l) =>
            l != null && l.Ativo && (l.Tipo == TipoDoLugarC.Teste || (l.Tipo == TipoDoLugarC.Fazenda && l.Desenho != DesenhoDaFazenda.SitioAntigo)
                || (l.Tipo == TipoDoLugarC.FortCrowley && l.Numero >= 1 && RegrasDaParteC.Ligada) || TemNaOnda2(l));

        static bool TemNaOnda2(LugarDaParteC l)
        {
            bool tem = false;
            TemZumbisDaOnda2(l, ref tem);
            return tem;
        }

        /// <summary>
        /// (12/12/2026, a Parte C, lote 3) F12 (onda 2): a pedreira tem zumbis (a arena); um corpo só (um método parcial só aceita
        /// uma implementação), com o ramo da usina chamando o ZumbisDaUsina.Tem(l) do F13.
        /// </summary>
        static partial void TemZumbisDaOnda2(LugarDaParteC l, ref bool tem);

        /// <summary>O ponto está num lugar da Parte C sem o povoamento comum (a caixa + 20 m). Só com a Parte C ligada.</summary>
        bool DentroDeUmLugar(Vector3 p)
        {
            if (!RegrasDaParteC.Ligada) return false;
            var chao = ChaoDosLugares;
            if (chao == null) return false;
            var m = OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z));
            var l = chao.LugarEm(m.x, m.y, 20f);
            return l != null && l.SemPovoamento;
        }

        // ------------------------------------------------------------------ a cada segundo (Povoamento.cs, junto do hospital)

        void PovoarOsLugares(IChaoDosZumbis dados)
        {
            float agora = Time.time;
            CuidarDosDeTeste(agora);
            var chao = ChaoDosLugares;
            var sdm = SobreviventesDoMundo.Instancia;
            if (chao == null || dados == null || !RegrasDaParteC.Ligada || sdm == null || !sdm.LugaresAplicados)
            {
                SoltarAsAncoras();
                return;
            }
            MedirOsPassos(agora);
            GanchosDaParteC.AncorasDosLugares.Clear();
            var lugares = chao.Lugares;
            for (int i = 0; i < lugares.Count; i++)
            {
                var l = lugares[i];
                if (!TemZumbis(l))
                {
                    if (_lugares.TryGetValue(i, out var fora) && fora.ancorado) Desancorar(l, fora);
                    continue;
                }
                var r = RegistroDoLugar(i);
                try { CicloDoLugar(l, r, dados, sdm, agora); }
                catch (System.Exception e) { Debug.LogException(e); }
                if (r.ancorado) GanchosDaParteC.AncorasDosLugares.Add((CentroNoMundo(l, dados), Lado(l) * 0.72f + 4f));
            }
            PorORecorteDoTeste(chao, dados);
        }

        void SoltarAsAncoras()
        {
            foreach (var kv in _lugares)
                if (kv.Value.ancorado)
                {
                    NavMeshDoMundo.Soltar(kv.Value);
                    kv.Value.ancorado = kv.Value.pronto = false;
                }
            GanchosDaParteC.AncorasDosLugares.Clear();
        }

        // a velocidade de cada jogador pela posição de 1 s antes (de carro rápido não ancora)
        void MedirOsPassos(float agora)
        {
            for (int k = 0; k < QuantosJogadores; k++)
            {
                var j = Jogadores[k].jogador;
                if (j == null) continue;
                Vector3 p = Jogadores[k].pes;
                float vel = 0f;
                if (_passoDosJogadores.TryGetValue(j, out var antes))
                {
                    float dt = agora - antes.quando;
                    Vector3 d = p - antes.pos;
                    d.y = 0f;
                    vel = dt > 0.2f && dt < 5f ? d.magnitude / dt : antes.velocidade;
                }
                _passoDosJogadores[j] = (p, agora, vel);
            }
            if (_passoDosJogadores.Count <= QuantosJogadores) return;
            _jogadoresQueSairam.Clear();
            foreach (var j in _passoDosJogadores.Keys)
            {
                bool esta = false;
                for (int k = 0; k < QuantosJogadores && !esta; k++) esta = Jogadores[k].jogador == j;
                if (!esta) _jogadoresQueSairam.Add(j);
            }
            foreach (var j in _jogadoresQueSairam) _passoDosJogadores.Remove(j);
        }

        float VelocidadeDe(JogadorRede j) => j != null && _passoDosJogadores.TryGetValue(j, out var p) ? p.velocidade : 0f;

        static float Lado(LugarDaParteC l) => Mathf.Min(ZumbisDoLugarC.LadoMaximo, Mathf.Max(l.MeiaCaixa.x, l.MeiaCaixa.y) * 2f + ZumbisDoLugarC.FolgaDoLado);

        static Vector3 CentroNoMundo(LugarDaParteC l, IChaoDosZumbis dados)
        {
            var w = OrigemDeLakewood.NoMundo(l.Centro);
            return new Vector3(w.x, dados.Altura(w.x, w.y), w.y);
        }

        // o ponto da vaga no mundo, no chão (o do teste, em volta do Centro; o das fazendas, no quadro do par)
        static Vector3 PontoNoMundo(LugarDaParteC l, Vector2 noPar, IChaoDosZumbis dados)
        {
            var mapa = l.Tipo == TipoDoLugarC.Teste ? ZumbisDoLugarC.NoTesteParaOMapa(l, noPar) : l.DoPar(noPar);
            var w = OrigemDeLakewood.NoMundo(mapa);
            return new Vector3(w.x, dados.Altura(w.x, w.y), w.y);
        }

        // (12/12/2026, a Parte C, lote 3: o F13) o ponto da vaga no mundo: o chão no ponto do par mais a altura da vaga (o mezanino)
        static Vector3 PontoDaVaga(LugarDaParteC l, VagaDoLugar vaga, IChaoDosZumbis dados) =>
            PontoNoMundo(l, vaga.noPar, dados) + Vector3.up * vaga.acima;

        static float GiroNoMundo(LugarDaParteC l, float giroNoPar)
        {
            var d = ZumbisDoLugarC.DirecaoDoGiro(giroNoPar);
            var m = l.EixoU * d.x + l.EixoV * d.y;
            return Mathf.Atan2(m.x, m.y) * Mathf.Rad2Deg;
        }

        // o jogador mais perto do ponto (no plano)
        float JogadorMaisPerto(Vector3 p, out int quem)
        {
            quem = -1;
            float menor = float.MaxValue;
            for (int k = 0; k < QuantosJogadores; k++)
            {
                Vector3 d = Jogadores[k].pes - p;
                d.y = 0f;
                float m = d.magnitude;
                if (m < menor) { menor = m; quem = k; }
            }
            return menor;
        }

        void CicloDoLugar(LugarDaParteC l, ZumbisDoLugar r, IChaoDosZumbis dados, SobreviventesDoMundo sdm, float agora)
        {
            var centro = CentroNoMundo(l, dados);
            float perto = JogadorMaisPerto(centro, out int quem);
            // 1. a âncora
            if (!r.ancorado)
            {
                if (quem >= 0 && perto <= ZumbisDoLugarC.AncorarAteDe(l) && VelocidadeDe(Jogadores[quem].jogador) < ZumbisDoLugarC.VelocidadeQueAncora)
                {
                    NavMeshDoMundo.Ancorar(r, centro, Lado(l));
                    r.ancorado = true;
                    r.pronto = false;
                    r.ancoradoEm = agora;
                    r.pedidaA = perto;
                }
            }
            else if (perto > ZumbisDoLugarC.SoltarAlem) Desancorar(l, r);
            if (r.ancorado && !r.pronto && NavMeshNoLugar(l, centro, dados))
            {
                r.pronto = true;
                Debug.Log($"[Zumbis do lugar] {l.NomeNaTela}: a âncora pedida a {r.pedidaA:0} m; pronta a {perto:0} m ({agora - r.ancoradoEm:0.0} s depois).");
            }
            // 4. guardar (ninguém a 220 m)
            if (perto > ZumbisDoLugarC.GuardarAlem) Guardar(r);
            // 5. o reforço
            Reforco(l, r, sdm);
            if (!r.ancorado) return;
            // 2 e 3. os presos e os outros
            Plano(l, r, _planoDoLugar);
            Povoar(l, r, dados, _planoDoLugar, perto);
        }

        void Desancorar(LugarDaParteC l, ZumbisDoLugar r)
        {
            NavMeshDoMundo.Soltar(r);
            r.ancorado = r.pronto = false;
        }

        // o NavMesh já cobre o lugar? (o centro da caixa; senão a frente do par, se o centro cair dentro de uma construção)
        static bool NavMeshNoLugar(LugarDaParteC l, Vector3 centro, IChaoDosZumbis dados)
        {
            if (NavMesh.SamplePosition(centro, out var hit, 2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - centro.y) < 1.5f) return true;
            // (12/12/2026, a Parte C, lote 3) a segunda tentativa vale para todo tipo (o centro do S5 cai no prédio do comando)
            var frente = PontoNoMundo(l, new Vector2(0f, 4f), dados);
            return NavMesh.SamplePosition(frente, out hit, 2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - frente.y) < 1.5f;
        }

        // as vagas do lugar agora: as do desenho (fazendas) ou as do teste
        void Plano(LugarDaParteC l, ZumbisDoLugar r, List<VagaDoLugar> plano)
        {
            if (l.Tipo == TipoDoLugarC.Teste)
            {
                plano.Clear();
                plano.AddRange(r.extras);
                return;
            }
            ZumbisDoLugarC.De(l, SobreviventesDoMundo.EstadoDe(l.Indice), !EDia, CicloDoDia.Dia, r.mortos, plano);
        }

        static bool Morta(ZumbisDoLugar r, int vaga) => vaga >= 0 && vaga < 32 && (r.mortos & (1L << vaga)) != 0;

        bool Posta(ZumbisDoLugar r, int vaga)
        {
            foreach (var v in r.vivos)
                if (Vale(v) && v.z.VagaNoLugar == vaga) return true;
            return false;
        }

        int VivosDoLugar(ZumbisDoLugar r)
        {
            int n = 0;
            for (int i = r.vivos.Count - 1; i >= 0; i--)
            {
                if (Vale(r.vivos[i])) n++;
                else r.vivos.RemoveAt(i);   // (o que voltou ao pool por outro caminho)
            }
            return n;
        }

        bool TempoFechado => !EDia || Tempo.Sol <= 0.05f || Tempo.Chuva > 0.1f;

        void Povoar(LugarDaParteC l, ZumbisDoLugar r, IChaoDosZumbis dados, List<VagaDoLugar> plano, float perto)
        {
            int vivos = VivosDoLugar(r), postos = 0, presos = 0, faltam = 0;
            bool podeOsSoltos = r.pronto && perto <= ZumbisDoLugarC.PovoarAteDe(l);
            bool podeOsPresos = perto <= ZumbisDoLugarC.AncorarAteDe(l);   // (entre 220 e 300 m a âncora fica, mas o lugar está guardado)
            int maxVivos = ZumbisDoLugarC.MaxVivosDe(l);   // (12/12/2026, a Parte C, lote 3: o teto por lugar)
            // (16/12/2026, o conserto do Play, D2 do TC2) duas passadas: primeiro os especiais (o chefe, o Brutamonte, os Corredores),
            // depois os Ocos; com o teto do setor (16) cheio pelos Ocos, o chefe do heliponto (a vaga 29) só nascia depois de ~18 mortes
            for (int passada = 0; passada < 2; passada++)
            foreach (var vaga in plano)
            {
                if ((vaga.tipo >= TipoDaVaga.Corredor) != (passada == 0)) continue;
                if (Morta(r, vaga.vaga) || Posta(r, vaga.vaga)) continue;
                faltam++;
                if (vivos >= maxVivos || postos >= 4) continue;   // (até 4 por segundo)
                int g = IndiceDoGuardado(r, vaga.vaga);
                var guardado = g >= 0 ? r.guardados[g] : default;
                Zumbi z;
                byte modo = g >= 0 ? guardado.modo : vaga.modo;   // (o preso que já soltou volta solto, onde estava)
                if (modo != Zumbi.SemPrender)
                {
                    // o preso: logo com a âncora, sem o NavMesh, no ponto exato
                    if (!podeOsPresos) continue;
                    Vector3 p = g >= 0 ? guardado.pos : PontoDaVaga(l, vaga, dados);
                    // (11/12/2026, a revisão do C2: o giro é sempre o do plano, o do poste; o guardado já vinha virado até 35° para
                    // quem ele olhava, e o próximo ±35° contava dali: o espantalho ia girando no poste a cada vez que se guardava)
                    float giro = GiroNoMundo(l, vaga.giroNoPar);
                    // (12/12/2026, a Parte C, lote 3) o preso pela vaga: o chefe acorrentado da arena (onda 2) ou um Oco
                    z = vaga.tipo == TipoDaVaga.Chefe ? NascerChefe(vaga.chefe, p, giro)
                        : Nascer(p, ModeloDoLugar(modo == Zumbi.Espantalho, ZumbisDoLugarC.Mistura(l.Semente, vaga.vaga, 77)));
                    if (z == null) continue;
                    z.Prender(modo, p, giro);
                    presos++;
                }
                else
                {
                    if (!podeOsSoltos) continue;
                    if (vaga.quando == QuandoDaVaga.NoiteOuTempoFechado && !TempoFechado) continue;
                    Vector3 alvo = g >= 0 ? guardado.pos : PontoDaVaga(l, vaga, dados);
                    // (11/12/2026, a revisão do C2) o guardado que ficou longe do lugar (seguiu alguém e desistiu lá) volta ao ponto
                    // da vaga: lá longe não há o NavMesh da âncora, e a vaga não nasceria mais
                    bool guardadoNoLugar = g >= 0 && l.Dentro(OrigemDeLakewood.NoMapa(new Vector2(alvo.x, alvo.z)), 20f);
                    if (g >= 0 && !guardadoNoLugar) alvo = PontoDaVaga(l, vaga, dados);
                    if (!AcharONavMeshDaVaga(alvo, guardadoNoLugar, out var p)) continue;
                    bool noMilho = vaga.onde == OndeDaVaga.Milharal;
                    if (AlguemVeOLugar(p, noMilho ? ZumbisDoLugarC.VistaNoMilharal : ZumbisDoLugarC.VistaQueImpede)) continue;
                    if (ProtegerDoSol && !noMilho && Exposto(p)) continue;   // de dia, fora do milho e fora de um teto
                    float giro = g >= 0 ? guardado.giro : GiroNoMundo(l, vaga.giroNoPar);
                    z = NascerNaVaga(vaga, p, giro, l.Semente);
                    if (z == null)
                    {
                        // (sem o modelo do chefe nesta cena: a vaga sai, senão o aviso do NascerChefe vinha a cada segundo)
                        if (vaga.tipo == TipoDaVaga.Chefe) r.extras.RemoveAll(x => x.vaga == vaga.vaga);
                        continue;
                    }
                    z.transform.rotation = Quaternion.Euler(0f, giro, 0f);
                }
                if (g >= 0) r.guardados.RemoveAt(g);
                z.DoLugar = (short)l.Indice;
                z.VagaNoLugar = vaga.vaga;
                z.NaJaula = vaga.onde == OndeDaVaga.Jaula;   // (16/12/2026, o conserto do Play, D2 da arena)
                z.SemTrofeu = vaga.vaga >= 0 && vaga.vaga < 64 && (r.trofeus & (1L << vaga.vaga)) != 0;
                TrofeuDoLugar(l, vaga, z);   // (12/12/2026, a Parte C, lote 3: o F12, a cabeça-troféu do chefe da arena)
                SoldadoDaVaga(vaga, z);   // (12/12/2026, a Parte C, lote 3: o F10b, o Oco de farda do forte; ZombieManager.Forte.cs)
                r.vivos.Add((z, z.Id, z.Geracao));
                vivos++;
                postos++;
                faltam--;
                PovoamentoPos++;
            }
            r.povoado = faltam == 0;
            if (postos > 0) Debug.Log($"[Zumbis do lugar] {l.NomeNaTela}: {postos} vivos postos ({presos} presos).");
        }

        static int IndiceDoGuardado(ZumbisDoLugar r, int vaga)
        {
            if (r.guardados == null) return -1;
            for (int i = 0; i < r.guardados.Count; i++)
                if (r.guardados[i].vaga == vaga) return i;
            return -1;
        }

        // o ponto do NavMesh da vaga, na altura do chão dela (o guardado volta bem no lugar dele)
        static bool AcharONavMeshDaVaga(Vector3 alvo, bool guardado, out Vector3 p)
        {
            float primeiro = guardado ? 1f : 1.2f, alto = guardado ? 0.6f : 1.5f;
            if (NavMesh.SamplePosition(alvo, out var hit, primeiro, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - alvo.y) < alto)
            {
                p = hit.position;
                return true;
            }
            if (NavMesh.SamplePosition(alvo, out hit, 3f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - alvo.y) < 1.5f)
            {
                p = hit.position;
                return true;
            }
            p = alvo;
            return false;
        }

        // a vista do lugar: só quem está a menos do limite (o milho não tem colisor; de longe, o povoamento não aparece)
        bool AlguemVeOLugar(Vector3 p, float limite)
        {
            for (int k = 0; k < QuantosJogadores; k++)
            {
                Vector3 pes = Jogadores[k].pes;
                float d2 = (p - pes).sqrMagnitude;
                if (d2 >= limite * limite) continue;
                if (d2 < 36f) return true;
                if (!Physics.Linecast(pes + Vector3.up * 1.6f, p + Vector3.up * 1.4f, Abafamento.Mascara, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        Zumbi NascerNaVaga(VagaDoLugar vaga, Vector3 p, float giro, int semente)
        {
            switch (vaga.tipo)
            {
                case TipoDaVaga.Corredor: return NascerEspecial(TipoDeZumbi.Corredor, p, giro) ?? Nascer(p);
                case TipoDaVaga.Brutamonte: return NascerEspecial(TipoDeZumbi.Brutamonte, p, giro) ?? Nascer(p);   // (fora do "um por mundo" do Enterrado)
                case TipoDaVaga.Chefe: return NascerChefe(vaga.chefe, p, giro);   // (12/12/2026, a Parte C, lote 3: o chefe pela vaga; o padrão é o Blindado)
                case TipoDaVaga.Trabalho: return Nascer(p, ModeloDoLugar(true, ZumbisDoLugarC.Mistura(semente, vaga.vaga, CicloDoDia.Dia)));
                default: return Nascer(p);
            }
        }

        // um Oco: com a roupa de trabalho (os modelos com "Lenhador" ou "Mecanico" no nome) ou qualquer Oco
        int ModeloDoLugar(bool trabalho, int sorteio)
        {
            var ocos = ModelosDoTipo(TipoDeZumbi.Oco);
            if (ocos.Length == 0) return -1;
            if (trabalho)
            {
                if (_modelosDeTrabalho == null)
                {
                    var l = new List<int>();
                    foreach (int i in ocos)
                    {
                        string nome = modelos[i] != null ? modelos[i].name : "";
                        if (nome.Contains("Lenhador") || nome.Contains("Mecanico")) l.Add(i);
                    }
                    _modelosDeTrabalho = l.ToArray();
                }
                if (_modelosDeTrabalho.Length > 0) return _modelosDeTrabalho[sorteio % _modelosDeTrabalho.Length];
            }
            return ocos[sorteio % ocos.Length];
        }

        // ninguém a 220 m: os que não estão atrás de alguém voltam ao pool; o lugar de cada um fica guardado (o preso, preso)
        void Guardar(ZumbisDoLugar r)
        {
            if (r.vivos.Count == 0) return;
            for (int i = r.vivos.Count - 1; i >= 0; i--)
            {
                var v = r.vivos[i];
                if (!Vale(v))
                {
                    r.vivos.RemoveAt(i);
                    continue;
                }
                if (v.z.Engajado) continue;   // atrás de alguém: segue (e continua do lugar)
                // (11/12/2026, a revisão do C2) o que seguiu alguém para longe do lugar e desistiu perto dele não some na frente
                // dele: fica até ninguém estar a 220 m dele também (o Recolher de sempre não leva os do lugar)
                if (PertoDeAlguem(v.z.transform.position, ZumbisDoLugarC.GuardarAlem * ZumbisDoLugarC.GuardarAlem)) continue;
                r.guardados ??= new List<(Vector3, float, sbyte, byte)>();
                r.guardados.Add((v.z.transform.position, v.z.transform.eulerAngles.y, v.z.VagaNoLugar, v.z.Preso ? v.z.ModoPreso : Zumbi.SemPrender));
                r.vivos.RemoveAt(i);
                Devolver(v.z);
            }
            r.povoado = false;
        }

        // o reforço: no dia marcado (e com o lugar vazio), 2 a 4 vagas voltam como errantes; o estado volta ao inicial do lugar
        // (12/12/2026, a Parte C, lote 3: o Hostil na fazenda e no forte, o Apagada na usina; a pedreira tem o reforço dela, o
        // F12, chamado a cada ciclo: ele confere o dia dele)
        void Reforco(LugarDaParteC l, ZumbisDoLugar r, SobreviventesDoMundo sdm)
        {
            if (l.Tipo == TipoDoLugarC.Pedreira)
            {
                ReforcoDaArena(l, r, sdm);
                return;
            }
            if (r.diaDoReforco < 0 || CicloDoDia.Dia < r.diaDoReforco || !ZumbisDoLugarC.ViraVazio(l)) return;
            if (SobreviventesDoMundo.EstadoDe(l.Indice) != EstadoDoLugar.Vazio) return;
            int dia = CicloDoDia.Dia, quer = 2 + ZumbisDoLugarC.Mistura(l.Semente, dia, 7777) % 3, n = 0;
            var base0 = ZumbisDoLugarC.De(l, l.EstadoInicial, true, dia, 0);
            long errantes = 0;
            foreach (var v in base0)
            {
                if (n >= quer) break;
                if (v.modo != Zumbi.SemPrender || v.vaga < 2 || v.vaga >= 32) continue;   // (o espantalho e o rastejante não voltam)
                errantes |= 1L << v.vaga;
                n++;
            }
            // (11/12/2026, a revisão do C2) as outras vagas ficam mortas: o plano muda com o dia (3 a 5 no milharal), e a vaga que
            // não existia no dia em que o lugar ficou vazio voltava junto, além dos 2 a 4 errantes
            r.mortos = ((r.mortos | 0xFFFFFFFFL) & ~errantes) | (errantes << ZumbisDoLugarC.BitDoErrante);
            r.diaDoReforco = -1;
            sdm.MudarOEstado(l.Indice, l.EstadoInicial);
            string quem = l.NaFrase;
            Debug.Log($"[Zumbis do lugar] {char.ToUpperInvariant(quem[0])}{quem.Substring(1)} recebeu {n} errantes (o reforço do dia {dia}).");
        }

        /// <summary>(12/12/2026, a Parte C, lote 3) F12 (onda 2, ZombieManager.Arena.cs): o reforço da arena (o chefe volta em 3 dias).</summary>
        partial void ReforcoDaArena(LugarDaParteC l, ZumbisDoLugar r, SobreviventesDoMundo sdm);
        /// <summary>(12/12/2026, a Parte C, lote 3) F12 (onda 2): a vaga v da arena morreu (o chefe e o troféu).</summary>
        partial void MorreuNaArena(LugarDaParteC l, ZumbisDoLugar r, int v);
        /// <summary>(12/12/2026, a Parte C, lote 3) F12 (onda 2): o troféu do zumbi que acabou de nascer na vaga (a cabeça só na primeira morte).</summary>
        partial void TrofeuDoLugar(LugarDaParteC l, VagaDoLugar vaga, Zumbi z);

        /// <summary>Do Zumbi.Morrer (no anfitrião): a vaga do lugar morreu; com todas as vagas mortas, o lugar fica vazio.</summary>
        internal void MorreuDoLugar(Zumbi z)
        {
            if (z == null || z.DoLugar < 0 || !_lugares.TryGetValue(z.DoLugar, out var r)) return;
            for (int i = r.vivos.Count - 1; i >= 0; i--)
                if (r.vivos[i].z == z) r.vivos.RemoveAt(i);
            int v = z.VagaNoLugar;
            if (v < 0 || v >= 32) return;
            r.mortos |= 1L << v;
            r.trofeus |= 1L << v;
            var l = ZumbisDoLugarC.LugarDe(z.DoLugar);
            if (l == null) return;
            Plano(l, r, _planoDaMorte);
            int total = _planoDaMorte.Count, mortas = 0;
            foreach (var vaga in _planoDaMorte) if (Morta(r, vaga.vaga)) mortas++;
            Debug.Log($"[Zumbis do lugar] {l.NomeNaTela}: a vaga {v} morreu ({mortas} de {total}).");
            // (12/12/2026, a Parte C, lote 3) a arena tem a morte dela (o F12); o forte e a usina ficam vazios como a fazenda, e
            // o "cheio" é o estado inicial do lugar (o Hostil; o Apagada na usina)
            if (l.Tipo == TipoDoLugarC.Pedreira)
            {
                MorreuNaArena(l, r, v);
                return;
            }
            if (!ZumbisDoLugarC.ViraVazio(l) || total == 0 || mortas < total) return;
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || SobreviventesDoMundo.EstadoDe(l.Indice) != l.EstadoInicial) return;
            sdm.MudarOEstado(l.Indice, EstadoDoLugar.Vazio);
            r.diaDoReforco = CicloDoDia.Dia + ZumbisDoLugarC.DiasDoReforco;
        }

        /// <summary>
        /// O F1 (a ação 18): os lugares se esquecem: os vivos voltam ao pool, os guardados e os mortos saem (as vagas vivas de
        /// novo; o vazio volta a Hostil) e o reforço sai. A memória dos troféus fica (o troféu é uma vez por partida).
        /// </summary>
        public void EsquecerOsLugares()
        {
            var sdm = SobreviventesDoMundo.Instancia;
            var vazios = new List<int>();
            foreach (var kv in _lugares)
            {
                var r = kv.Value;
                foreach (var v in r.vivos) if (Vale(v)) Devolver(v.z);
                r.vivos.Clear();
                r.guardados = null;
                r.mortos = 0;
                r.diaDoReforco = -1;
                r.povoado = false;
                var l = ZumbisDoLugarC.LugarDe(kv.Key);
                if (sdm != null && l != null && ZumbisDoLugarC.ViraVazio(l) && SobreviventesDoMundo.EstadoDe(kv.Key) == EstadoDoLugar.Vazio)
                    vazios.Add(kv.Key);
            }
            // (11/12/2026, a revisão do C2) fora do laço: quem ouve o AoMudarOEstado (o C5) pode mexer nos lugares
            // (12/12/2026, a Parte C, lote 3) volta ao estado inicial do lugar (a usina, Apagada)
            foreach (int i in vazios)
            {
                var l = ZumbisDoLugarC.LugarDe(i);
                sdm.MudarOEstado(i, l != null ? l.EstadoInicial : EstadoDoLugar.Hostil);
            }
        }

        // ------------------------------------------------------------------ o save (SobreviventesDoMundo.Lugares.cs)

        /// <summary>Os mortos e o dia do reforço do lugar (falso: o lugar não tem memória ainda).</summary>
        internal bool MemoriaDoLugar(int indice, out long mortos, out int diaDoReforco)
        {
            if (_lugares.TryGetValue(indice, out var r))
            {
                mortos = r.mortos;
                diaDoReforco = r.diaDoReforco;
                return true;
            }
            mortos = 0;
            diaDoReforco = -1;
            return false;
        }

        /// <summary>O save: os mortos e o reforço do lugar. As vagas mortas (e as que voltaram de errante) não dão troféu de novo.</summary>
        internal void LembrarOLugar(int indice, long mortos, int diaDoReforco)
        {
            var r = RegistroDoLugar(indice);
            r.mortos = mortos;
            r.diaDoReforco = diaDoReforco;
            r.trofeus |= (mortos & 0xFFFFFFFFL) | (long)((ulong)mortos >> ZumbisDoLugarC.BitDoErrante);
            for (int i = r.vivos.Count - 1; i >= 0; i--)
            {
                var v = r.vivos[i];
                if (!Vale(v) || !Morta(r, v.z.VagaNoLugar)) continue;
                r.vivos.RemoveAt(i);
                Devolver(v.z);
            }
        }

        // ------------------------------------------------------------------ o F1 (MenuDoDesenvolvedor.Lugares.Perigo.cs)

        /// <summary>A linha do painel: vivos, presos, guardados, âncoras (prontas).</summary>
        public string LinhaDosLugares()
        {
            if (!IsServer) return "Zumbis do lugar: só no anfitrião";
            int vivos = 0, presos = 0, guardados = 0, ancoras = 0, prontas = 0;
            foreach (var r in _lugares.Values)
            {
                foreach (var v in r.vivos)
                    if (Vale(v))
                    {
                        vivos++;
                        if (v.z.Preso) presos++;
                    }
                guardados += r.guardados?.Count ?? 0;
                if (r.ancorado) ancoras++;
                if (r.pronto) prontas++;
            }
            return $"Zumbis do lugar: vivos {vivos}, presos {presos}, guardados {guardados}; âncoras {ancoras} (prontas {prontas})";
        }

        /// <summary>A ação 10 (a parte dos zumbis): 3 presos (amarrados) no lugar de teste e a zona segura de 30 m com o recorte na torre.</summary>
        public string PedirOTeste(Vector3 centro, LugarDaParteC teste)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (teste == null) return "Sem o lugar de teste no registro.";
            ApagarOTeste(teste);
            var r = RegistroDoLugar(teste.Indice);
            r.extras.Clear();
            for (int i = 0; i < ZumbisDoLugarC.PresosDoTeste.Length; i++)
            {
                var p = ZumbisDoLugarC.PresosDoTeste[i];
                float giro = Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg;   // olhando para o meio
                r.extras.Add(new VagaDoLugar { vaga = (sbyte)(10 + i), noPar = p, giroNoPar = giro, modo = Zumbi.Amarrado, onde = OndeDaVaga.Teste, quando = QuandoDaVaga.Sempre, tipo = TipoDaVaga.Oco });
            }
            _zonaDoTeste = new AreaLivre { centro = centro, raio = ZumbisDoLugarC.ZonaDoTeste };
            ZonasSeguras.Add(_zonaDoTeste);
            _temZonaDoTeste = true;
            _testePedido = true;
            _recorteDoTestePosto = false;
            return $"Zumbis: 3 presos e a zona segura de {ZumbisDoLugarC.ZonaDoTeste:0} m (o recorte de {ZumbisDoLugarC.RecorteDoTeste:0} m na torre) no lugar de teste.";
        }

        // com o Teste ativo (o C2c põe o Centro e os eixos na mesma ação): a zona no centro certo e o recorte na torre
        void PorORecorteDoTeste(ChaoDeLakewood chao, IChaoDosZumbis dados)
        {
            if (!_testePedido || _recorteDoTestePosto) return;
            LugarDaParteC teste = null;
            foreach (var l in chao.Lugares) if (l.Tipo == TipoDoLugarC.Teste) teste = l;
            if (teste == null || !teste.Ativo) return;
            var centro = CentroNoMundo(teste, dados);
            if (_temZonaDoTeste) ZonasSeguras.Remove(_zonaDoTeste);
            _zonaDoTeste = new AreaLivre { centro = centro, raio = ZumbisDoLugarC.ZonaDoTeste };
            ZonasSeguras.Add(_zonaDoTeste);
            _temZonaDoTeste = true;
            var torre = PontoNoMundo(teste, ZumbisDoLugarC.TorreDoTeste, dados);
            _recorteDoTeste = (torre, ZumbisDoLugarC.RecorteDoTeste);
            RecortesDaZonaSegura.Add(_recorteDoTeste);
            _recorteDoTestePosto = true;
            Debug.Log($"[Zumbis do lugar] Lugar de teste: a zona segura de {ZumbisDoLugarC.ZonaDoTeste:0} m em ({centro.x:0}; {centro.z:0}), o recorte de {ZumbisDoLugarC.RecorteDoTeste:0} m na torre em ({torre.x:0}; {torre.z:0}).");
        }

        void TirarAZonaDoTeste()
        {
            if (_temZonaDoTeste) ZonasSeguras.Remove(_zonaDoTeste);
            _temZonaDoTeste = false;
            if (_recorteDoTestePosto) RecortesDaZonaSegura.Remove(_recorteDoTeste);
            _recorteDoTestePosto = false;
        }

        /// <summary>A ação 11 (a parte dos zumbis): os do teste voltam ao pool, o recorte e a zona saem, sem a âncora do Teste.</summary>
        public string ApagarOTeste(LugarDaParteC teste)
        {
            if (!IsServer) return "Só no anfitrião.";
            TirarAZonaDoTeste();
            _testePedido = false;
            int n = 0;
            if (teste != null && _lugares.TryGetValue(teste.Indice, out var r))
            {
                foreach (var v in r.vivos)
                    if (Vale(v))
                    {
                        Devolver(v.z);
                        n++;
                    }
                if (r.ancorado) Desancorar(teste, r);
                _lugares.Remove(teste.Indice);
            }
            return $"Zumbis: {n} do teste voltaram ao pool; o recorte e a zona segura saíram.";
        }

        /// <summary>A ação 13: um Oco preso (amarrado) a 12 m à frente; a posição dele vai no log a cada 2 s.</summary>
        public string PresoDeTeste(Vector3 pes, Vector3 frente)
        {
            if (!IsServer || !IsSpawned) return "Só no anfitrião.";
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 p = pes + frente * 12f;
            var dados = ChaoDosZumbis.Atual;
            if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) p = hit.position;
            else if (dados != null) p.y = dados.Altura(p.x, p.z);
            var z = Nascer(p, ModeloDoLugar(false, Random.Range(0, 1000)));
            if (z == null) return "Não nasceu (o pool cheio?).";
            z.Prender(Zumbi.Amarrado, p, Mathf.Atan2(-frente.x, -frente.z) * Mathf.Rad2Deg);
            _presoDeTeste = (z, z.Id, z.Geracao);
            _pontoDoPresoDeTeste = p;
            _proximoLogDoPreso = Time.time;
            return $"Um Oco preso a 12 m, em ({p.x:0.0}; {p.y:0.0}; {p.z:0.0}); a posição dele vai no log a cada 2 s.";
        }

        /// <summary>A ação 14: solta todos os presos (o roteiro).</summary>
        public string SoltarOsPresos()
        {
            if (!IsServer) return "Só no anfitrião.";
            int n = 0, esperando = 0;
            for (int i = _ativos.Count - 1; i >= 0; i--)
            {
                var z = _ativos[i];
                if (!z.Preso || z.Morto) continue;
                z.SoltarSePreso("roteiro");
                if (z.Preso) esperando++;
                else n++;
            }
            return esperando > 0 ? $"{n} presos soltos; {esperando} esperando o NavMesh (soltam em até 5 s)." : $"{n} presos soltos.";
        }

        /// <summary>A ação 15: um chefe do lugar (o Blindado) no lugar de teste (nasce no próximo segundo, com o NavMesh pronto).</summary>
        public string ChefeNoTeste(LugarDaParteC teste)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (teste == null || !teste.Ativo) return "O lugar de teste não está ligado (a ação 10 primeiro).";
            var r = RegistroDoLugar(teste.Indice);
            r.extras.RemoveAll(x => x.vaga == ZumbisDoLugarC.VagaDoChefeDoTeste);
            r.extras.Add(new VagaDoLugar
            {
                vaga = ZumbisDoLugarC.VagaDoChefeDoTeste, noPar = ZumbisDoLugarC.ChefeDoTeste, giroNoPar = 180f, onde = OndeDaVaga.Teste,
                quando = QuandoDaVaga.Sempre, tipo = TipoDaVaga.Chefe,
            });
            r.mortos &= ~(1L << ZumbisDoLugarC.VagaDoChefeDoTeste);
            return $"O chefe do lugar (Blindado) entra no lugar de teste no próximo segundo{(r.pronto ? "" : ", quando o NavMesh dele estiver pronto")}.";
        }

        /// <summary>A ação 19: os zumbis do lugar mais perto caem mortos (como com um tiro no corpo).</summary>
        public string MatarOsDoLugar(int indice)
        {
            if (!IsServer) return "Só no anfitrião.";
            if (!_lugares.TryGetValue(indice, out var r)) return $"{ZumbisDoLugarC.NomeDoLugar(indice)}: sem zumbis.";
            float agora = Time.time;
            var lista = new List<Zumbi>();
            foreach (var v in r.vivos) if (Vale(v)) lista.Add(v.z);
            foreach (var z in lista)
                if (!z.Morto) z.LevarTiro(RegiaoDoCorpo.Tronco, Membro.Nenhum, 1000f, z.transform.position + Vector3.up, -z.transform.forward, false, null, agora);
            return $"{ZumbisDoLugarC.NomeDoLugar(indice)}: {lista.Count} mortos.";
        }

        /// <summary>A ação 22: o dia do reforço do lugar = hoje + n.</summary>
        public string MarcarOReforco(int indice, int n)
        {
            if (!IsServer) return "Só no anfitrião.";
            var r = RegistroDoLugar(indice);
            r.diaDoReforco = CicloDoDia.Dia + Mathf.Max(0, n);
            return $"{ZumbisDoLugarC.NomeDoLugar(indice)}: o reforço no dia {r.diaDoReforco} (hoje é {CicloDoDia.Dia}; ele só vem com o lugar vazio).";
        }

        /// <summary>A ação 23: o Oco mais perto anda até 6 m do lado do jogador e segue n m para a frente (passa a 6 m dele).</summary>
        public string AndanteDeTeste(Vector3 pes, Vector3 frente, int n)
        {
            if (!IsServer) return "Só no anfitrião.";
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            var lado = new Vector3(frente.z, 0f, -frente.x);
            Zumbi melhor = null;
            float menor = 80f * 80f;
            foreach (var z in _ativos)
            {
                if (z.Morto || z.Preso || z.Petrificado || z.tipo != TipoDeZumbi.Oco || z.Engajado) continue;
                float d = (z.transform.position - pes).sqrMagnitude;
                if (d < menor) { menor = d; melhor = z; }
            }
            if (melhor == null) return "Nenhum Oco solto a menos de 80 m.";
            Engajou(melhor);   // (o nível Perto: o agente ligado)
            Vector3 primeira = pes + lado * 6f;
            if (!melhor.AndarDeTeste(primeira)) return "O Oco mais perto não está no NavMesh.";
            _andanteDeTeste = (melhor, melhor.Id, melhor.Geracao);
            _segundaPernaDoAndante = primeira + frente * Mathf.Clamp(n <= 0 ? 20 : n, 2, 80);
            _andanteNaPrimeira = true;
            return $"O Oco {melhor.Id} (a {Mathf.Sqrt(menor):0} m) vai passar a 6 m de você e seguir {Mathf.Clamp(n <= 0 ? 20 : n, 2, 80)} m.";
        }

        // a cada segundo: o log do preso da ação 13 (a cada 2 s) e a segunda perna do andante da ação 23
        void CuidarDosDeTeste(float agora)
        {
            if (_presoDeTeste.z != null)
            {
                if (!Vale(_presoDeTeste)) _presoDeTeste = default;
                else if (agora >= _proximoLogDoPreso)
                {
                    _proximoLogDoPreso = agora + 2f;
                    var p = _presoDeTeste.z.transform.position;
                    Debug.Log($"[Zumbis do lugar] O preso de teste em ({p.x:0.00}; {p.y:0.00}; {p.z:0.00}): {(_presoDeTeste.z.Preso ? "preso" : "solto")}, a {Vector3.Distance(p, _pontoDoPresoDeTeste):0.00} m do ponto.");
                }
            }
            if (_andanteDeTeste.z != null)
            {
                if (!Vale(_andanteDeTeste)) _andanteDeTeste = default;
                else if (_andanteNaPrimeira && _andanteDeTeste.z.Atual != Zumbi.Estado.Vagando)
                {
                    _andanteNaPrimeira = false;
                    if (_andanteDeTeste.z.Atual == Zumbi.Estado.Parado) _andanteDeTeste.z.AndarDeTeste(_segundaPernaDoAndante);
                    _andanteDeTeste = default;
                }
            }
        }
    }
}
