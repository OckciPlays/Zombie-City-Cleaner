using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F11a, o projeto 9.4 a 9.6) As peças da cidade do clã no Degrau da cidade da cava da
    /// pedreira (as casas são as obras dos 8 lotes do <see cref="LotesDaCidadeDoCla"/>, pelo LakewoodNaCena): a rua de cascalho
    /// com os postes, os varais e a placa; as 2 escadas da praça (a funda, que desce à faixa do fosso, e a rasa, que sobe ao pátio
    /// do clã); o rombo do alambrado norte com a escada de serviço; e a lamparina acesa na varanda de cada casa com gente, à
    /// noite. Todas só com a Parte C ligada (o Vale), no quadro do par da pedreira (x = u, z = v). E a porta da frente da casa
    /// do chefe (a Casa 4): trancada e com a dica, pelo gancho da obra (<see cref="PortaDoChefe"/>).
    /// </summary>
    public sealed partial class LugaresNaCena
    {
        /// <summary>A rua e as luzes das casas: montam e saem mais perto que o casco (são miúdas).</summary>
        public const float RaioDeMontarDaCidade = 250f, RaioDeSairDaCidade = 300f;
        /// <summary>A lamparina das casas: das 18 h às 6 h.</summary>
        public const float NoiteDaCidadeDe = 18f, NoiteDaCidadeAte = 6f;

        // os postes da rua (u, v no quadro, o giro: o braço sempre para o meio da rua)
        static readonly (float u, float v, float giro)[] PostesDaCidade =
        {
            (-45f, -0.3f, 0f), (-25f, -5.7f, 180f), (-5f, -0.3f, 0f), (15f, -5.7f, 180f), (35f, -0.3f, 0f), (50f, -5.7f, 180f),
        };
        // as casas com o varal no quintal dos fundos
        static readonly int[] VaraisDaCidade = { 0, 2, 5, 7 };
        // a lamparina ao lado da porta da frente: do lado contrário ao da luminária apagada da casa, 0,4 m além do vão; o suporte
        // 0,25 m acima do vão e 0,22 m para fora da parede
        const float LadoDaLamparina = 0.4f, AcimaDaPorta = 0.25f, ForaDaParede = 0.22f, CorrenteDaLamparina = 0.2f;

        partial void PecasDaCidadeDoCla(LugarDaParteC l, MontadorDeLugar m)
        {
            if (l == null || m == null || l.Tipo != TipoDoLugarC.Pedreira) return;
            var lw = LakewoodNaCena.Instancia;
            var chao = lw != null ? lw.ChaoNoMapa : null;
            if (chao == null) return;
            int antes = m.Pecas.Count;
            float AlturaNoPar(Vector2 uv)
            {
                var q = l.DoPar(uv);
                return chao.Altura(q.x, q.y);
            }

            // ------------------------------------------------ a rua: o cascalho, os 6 postes, os 4 varais e a placa
            {
                var meio = new Vector2(0f, (LotesDaCidadeDoCla.RuaDeV + LotesDaCidadeDoCla.RuaAteV) * 0.5f);
                var p = NovaPecaDaPedreira(l, chao, "Rua", meio, 100, out float baseY);
                p.RaioDeMontar = RaioDeMontarDaCidade;
                p.RaioDeSair = RaioDeSairDaCidade;
                float comprimento = LotesDaCidadeDoCla.FaixaAteU - LotesDaCidadeDoCla.FaixaDeU;
                float largura = LotesDaCidadeDoCla.RuaAteV - LotesDaCidadeDoCla.RuaDeV;
                var postes = new List<(Vector3 noPar, float giro)>();
                foreach (var (u, v, giro) in PostesDaCidade) postes.Add((new Vector3(u, AlturaNoPar(new Vector2(u, v)), v), giro));
                var varais = new List<(Vector3 noPar, float giro)>();
                foreach (var lote in chao.Lotes)
                {
                    int h = LotesDaCidadeDoCla.CasaDe(lote.Lote);
                    if (h < 0 || Array.IndexOf(VaraisDaCidade, h) < 0 || lote.Plano == null) continue;
                    if (VaralNoQuintal(l, lote, out var noPar, out float giro))
                        varais.Add((new Vector3(noPar.x, lote.Altura, noPar.y), giro));
                }
                var placa = LotesDaCidadeDoCla.PlacaDaCidade;
                var naPlaca = new Vector3(placa.x, AlturaNoPar(placa), placa.y);
                var M0 = Matrix4x4.Translate(new Vector3(-meio.x, -baseY, -meio.y));
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    // o cascalho ao longo de u (o giro 90 leva o z do kit para +u), na altura do degrau
                    KitDaCidadeDoCla.RuaDeCascalho(vis, M0 * EmDaPedreira(new Vector3(meio.x, baseY, meio.y), 90f), comprimento, largura, r);
                    // os postes sem a lamparina: a lamparina acesa é o sinal de gente em casa (as das varandas)
                    foreach (var (noPar, giro) in postes)
                        KitDaCidadeDoCla.PosteDoCla(vis, col, M0 * EmDaPedreira(noPar, giro), r, comLamparina: false);
                    foreach (var (noPar, giro) in varais)
                        KitDaCidadeDoCla.Varal(vis, col, M0 * EmDaPedreira(noPar, giro), r);
                    // a placa na entrada da praça, o texto para +u (para quem desce pela escada do rombo e anda para o sul)
                    KitDaCidadeDoCla.PlacaDaCidade(vis, col, M0 * EmDaPedreira(naPlaca, -90f), r);
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // ------------------------------------------------ as 2 escadas da praça (u 47): sobem para -v
            {
                var meio = new Vector2(LotesDaCidadeDoCla.EscadasEmU, 0f);
                var p = NovaPecaDaPedreira(l, chao, "Escadas", meio, 101, out float baseY);
                var funda = LotesDaCidadeDoCla.PeDaEscadaFunda;
                var rasa = LotesDaCidadeDoCla.PeDaEscadaRasa;
                var peFunda = new Vector3(funda.x, AlturaNoPar(funda), funda.y);
                var peRasa = new Vector3(rasa.x, AlturaNoPar(rasa), rasa.y);
                var M0 = Matrix4x4.Translate(new Vector3(-meio.x, -baseY, -meio.y));
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    // (16/12/2026, o conserto do Play, TD1-1) com o patamar no topo (2,6 m): a vala da malha do chão logo depois do degrau
                    KitDaCidadeDoCla.Escada(vis, col, M0 * EmDaPedreira(peFunda, 180f), LotesDaCidadeDoCla.AlturaDasEscadas, LotesDaCidadeDoCla.LarguraDasEscadas, out _, r, LotesDaCidadeDoCla.PatamarDasEscadas);
                    KitDaCidadeDoCla.Escada(vis, col, M0 * EmDaPedreira(peRasa, 180f), LotesDaCidadeDoCla.AlturaDasEscadas, LotesDaCidadeDoCla.LarguraDasEscadas, out _, r, LotesDaCidadeDoCla.PatamarDasEscadas);
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // ------------------------------------------------ o rombo do alambrado norte e a escada de serviço
            float queda = 0f;
            {
                float vm = (KitDaPedreira.RomboDoAlambradoDe + KitDaPedreira.RomboDoAlambradoAte) * 0.5f;
                MedirAEscadaDoRombo(l, chao, out queda, out float piso, out float peU);
                var meio = new Vector2((peU + LotesDaCidadeDoCla.UDoAlambrado) * 0.5f, vm);
                var p = NovaPecaDaPedreira(l, chao, "Rombo do alambrado", meio, 102, out float baseY, piso);
                var noRombo = new Vector3(LotesDaCidadeDoCla.UDoAlambrado, AlturaNoPar(new Vector2(LotesDaCidadeDoCla.UDoAlambrado, vm)), vm);
                var pe = new Vector3(peU, piso, LotesDaCidadeDoCla.VDaEscadaDeServico);
                float alt = queda, largura = KitDaPedreira.RomboDoAlambradoAte - KitDaPedreira.RomboDoAlambradoDe;
                var M0 = Matrix4x4.Translate(new Vector3(-meio.x, -baseY, -meio.y));
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    // o giro 90: o x do kit ao longo de v (o vão), o +z (a cerca caída) para +u, o lado de fora (o norte)
                    KitDoForte.Rombo(vis, M0 * EmDaPedreira(noRombo, 90f), largura, r);
                    // a escada sobe para +u: o pé dentro da cidade, o topo no chão de fora em u = 61
                    if (alt > 0.1f)
                        KitDaCidadeDoCla.Escada(vis, col, M0 * EmDaPedreira(pe, 90f), alt, LotesDaCidadeDoCla.LarguraDaEscadaDeServico, out _, r);
                };
                LogDoCasco(p);
                m.Por(p);
            }

            // ------------------------------------------------ a lamparina na varanda de cada casa com gente (não na do chefe)
            int luzes = 0;
            foreach (var lote in chao.Lotes)
            {
                int h = LotesDaCidadeDoCla.CasaDe(lote.Lote);
                if (h < 0 || h == LotesDaCidadeDoCla.CasaDoChefe) continue;
                if (!LamparinaDaCasa(l, lote, out var noPar, out float y, out float giro)) continue;
                int bit = 1 << h;
                var p = NovaPecaDaPedreira(l, chao, $"Luz da casa {h + 1}", noPar, 110 + h, out _, y);
                p.RaioDeMontar = RaioDeMontarDaCidade;
                p.RaioDeSair = RaioDeSairDaCidade;
                p.Vale = () => RegrasDaParteC.Ligada && NoiteNaCidade() && (SobreviventesDoMundo.Lote3.casasVivas & bit) != 0;
                float g = giro;
                p.Fazer = (vis, col, s) =>
                {
                    var r = new System.Random(s);
                    var M = EmDaPedreira(Vector3.zero, g);
                    float topo = CorrenteDaLamparina + 0.3f;
                    // o suporte de ferro da parede (o +z da peça) até em cima da lamparina, a corrente e a lamparina
                    vis.Caixa(M * Matrix4x4.Translate(new Vector3(0f, topo, ForaDaParede * 0.5f)), new Vector3(0.035f, 0.035f, ForaDaParede + 0.02f), "Metal");
                    vis.Caixa(M * Matrix4x4.Translate(new Vector3(0f, topo - 0.04f, ForaDaParede + 0.005f)), new Vector3(0.1f, 0.16f, 0.015f), "Ferrugem");
                    vis.Caixa(M * Matrix4x4.Translate(new Vector3(0f, 0.3f + CorrenteDaLamparina * 0.5f, 0f)), new Vector3(0.012f, CorrenteDaLamparina, 0.012f), "Metal");
                    KitDaCidadeDoCla.Lamparina(vis, M, r);
                };
                m.Por(p);
                luzes++;
            }

            Debug.Log($"[Cidade] {m.Pecas.Count - antes} peças da cidade do clã na lista (a rua, as escadas, o rombo com a escada de {queda:0.0} m e "
                      + $"{luzes} luzes de casa; só com a Parte C ligada).");
        }

        // a lamparina acende das 18 h às 6 h (o relógio do jogo, o mesmo nas duas máquinas)
        static bool NoiteNaCidade()
        {
            float hora = CicloDoDia.Hora;
            return hora >= NoiteDaCidadeDe || hora < NoiteDaCidadeAte;
        }

        // o ponto do lote (x, z: as coordenadas do LoteDoMapa) no quadro do par
        static Vector2 NoParDoLote(LugarDaParteC l, LoteDoMapa lote, float x, float z) => l.NoPar(lote.NoMapa(x, z));

        // o giro no par que leva o +z da peça para a direção (no par) do +z do lote (do ponto (x, z) para (x, z + 1))
        static float GiroDoFundoDoLote(LugarDaParteC l, LoteDoMapa lote, float x, float z)
        {
            var d = NoParDoLote(l, lote, x, z + 1f) - NoParDoLote(l, lote, x, z);
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;   // (o Euler(0, g) leva o (0, 0, 1) para (sen g; cos g) em (u; v))
        }

        /// <summary>
        /// O varal no quintal dos fundos do lote (o meio entre os fundos da casa e o fundo do lote, no meio da largura), ao longo
        /// da largura (6 m), no quadro do par; falso sem o plano ou sem 1 m de quintal.
        /// </summary>
        public static bool VaralNoQuintal(LugarDaParteC l, ChaoDeLakewood.LoteNoChao lote, out Vector2 noPar, out float giro)
        {
            noPar = default;
            giro = 0f;
            if (l == null || lote == null || lote.Plano == null) return false;
            var lm = lote.Lote;
            float fundos = lm.fundo * 0.5f, z = (lote.Plano.Pegada.yMax + fundos) * 0.5f;
            if (fundos - lote.Plano.Pegada.yMax < 1f) return false;
            noPar = NoParDoLote(l, lm, 0f, z);
            // o x do kit (o varal) ao longo do x do lote: o +z do kit para o +z do lote
            giro = GiroDoFundoDoLote(l, lm, 0f, z);
            return true;
        }

        /// <summary>
        /// A lamparina da varanda: ao lado da porta da frente da casa (do lado contrário ao da luminária apagada do kit), pendurada
        /// num suporte na parede; o ponto no quadro do par (o da lamparina, embaixo dela), a altura no mundo (a base) e o giro no
        /// par (o +z da peça para a parede). Falso sem a planta da casa.
        /// </summary>
        public static bool LamparinaDaCasa(LugarDaParteC l, ChaoDeLakewood.LoteNoChao lote, out Vector2 noPar, out float y, out float giro)
        {
            noPar = default;
            y = giro = 0f;
            var plano = lote != null ? lote.Plano : null;
            var casa = plano != null ? plano.Casa : null;
            if (l == null || casa == null) return false;
            var med = plano.Medidas ?? Medidas.DoJogo;
            float sx = casa.espelhar ? -1f : 1f;
            // na casa (sem o espelho): o x da lamparina e o z dela (fora da face da parede da frente, no Z0)
            float xc = casa.xPortaFrente - (med.portaFrente * 0.5f + LadoDaLamparina);
            float zc = casa.Z0 - med.esp * 0.5f - ForaDaParede;
            float x = plano.Meio.x + sx * xc, z = plano.Meio.y + zc;
            noPar = NoParDoLote(l, lote.Lote, x, z);
            y = lote.Altura + Casa.PisoDe(casa) + med.alturaPortaFrente + AcimaDaPorta - CorrenteDaLamparina - 0.3f;
            giro = GiroDoFundoDoLote(l, lote.Lote, x, z);
            return true;
        }

        /// <summary>
        /// A escada de serviço do rombo (o projeto 9.5): a queda (o chão mais alto de fora, em u = 61, em v 13, 14 e 15, menos o
        /// chão da cidade em (50; 14)), o chão da cidade (o pé) e o u do pé (61 menos o comprimento da escada). Sem estado: a peça
        /// e a ação 191 medem igual.
        /// </summary>
        public static void MedirAEscadaDoRombo(LugarDaParteC l, ChaoDeLakewood chao, out float queda, out float piso, out float peU)
        {
            float Altura(float u, float v)
            {
                var q = l.DoPar(new Vector2(u, v));
                return chao.Altura(q.x, q.y);
            }
            float vm = LotesDaCidadeDoCla.VDaEscadaDeServico, meia = LotesDaCidadeDoCla.LarguraDaEscadaDeServico * 0.5f, ua = LotesDaCidadeDoCla.UDoAlambrado;
            piso = Altura(50f, vm);
            float fora = Mathf.Max(Altura(ua, vm - meia), Mathf.Max(Altura(ua, vm), Altura(ua, vm + meia)));
            queda = Mathf.Max(0f, fora - piso);
            peU = ua - KitDaCidadeDoCla.ComprimentoDaEscada(queda);
        }
    }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F11a, o projeto 9.1) A porta da frente da casa do chefe (a Casa 4): a folha já nasce
    /// fechada e trancada (o PlanoDaObra.FrenteTrancada, no ObrasDeLakewood.MontarCasa); aqui, quando a obra entra na cena, o
    /// gatilho "Trancada" com a dica (o <see cref="PortaTrancadaNaMira"/>) em volta da folha: a mira na porta mostra a dica antes
    /// da folha. Sem rede: o mesmo em toda máquina.
    /// </summary>
    static class PortaDoChefe
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Inscrever()
        {
            GanchosDaParteC.AoMontarAObra -= AoMontarAObra;
            GanchosDaParteC.AoMontarAObra += AoMontarAObra;
        }

        static void AoMontarAObra(int lote, GameObject go, ObraPronta p)
        {
            if (go == null || p == null || p.Plano == null || !p.Plano.FrenteTrancada || p.Casa == null) return;
            foreach (var d in p.Casa.Portas)
            {
                if (d.tipo != PortaDaObra.Tipo.Frente) continue;
                var f = new Vector3(d.fechada.x, 0f, d.fechada.y);
                var meio = d.dobradica + f * (d.largura * 0.5f);
                // o +x do gatilho ao longo da folha fechada (o Euler(0, g) leva o +x para (cos g; -sen g))
                float giro = Mathf.Atan2(-d.fechada.y, d.fechada.x) * Mathf.Rad2Deg;
                PortaTrancadaNaMira.Por(go.transform, meio, giro, new Vector3(d.largura, d.altura, 0.25f), LotesDaCidadeDoCla.DicaDaCasaDoChefe);
                Debug.Log($"[Cidade] a porta da casa do chefe (o lote {lote}): trancada, com a dica.");
                return;
            }
            Debug.LogWarning($"[Cidade] a casa do chefe (o lote {lote}) sem a porta da frente: sem a dica.");
        }
    }
}
