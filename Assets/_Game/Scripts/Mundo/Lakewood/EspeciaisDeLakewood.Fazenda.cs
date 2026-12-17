using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1: o módulo C3, a seção 12.2 do projeto) As fazendas no caminho dos especiais.
    /// <list type="bullet">
    /// <item>Os tipos (o Plano.Especial dos lotes "Farm N", pelo <see cref="FazendasDaParteC.TipoDoEspecial"/>): "fazenda",
    /// "celeiro", "casa da leiteira", "celeiro da leiteira", "casa do milho", "celeiro do milho", "casa do feno" e "galpao do
    /// feno".</item>
    /// <item>A casa: a da Sullivan, a <see cref="Planta"/> de 12 × 9 m, 2 andares, com a varanda larga; (11/12/2026, o C5) a da
    /// leiteira (11 × 9, 2 andares, branca), a do milho (10 × 8, 1 andar) e a do feno (8 × 7, 1 andar). Levantada pelo
    /// <see cref="Casa"/> como os outros especiais, e o que fica no lote dela vai por cima (<see cref="ExtrasDaFazenda"/>: a
    /// caixa de correio, a banca da Sullivan, os caixotes da varanda e o baú do quarto; o estado: as janelas tapadas da
    /// fortificada e o saque que some da saqueada).</item>
    /// <item>O celeiro (o 2º lote do par): um plano sem <see cref="Casa"/> (<see cref="PlanoDoCeleiro"/>), montado pelo
    /// <see cref="MontarSemCasa"/> com o kit da fazenda: o celeiro (ou o galpão do feno), o silo, o moinho (o rotor à parte, em
    /// <see cref="ObraPronta.QueGiram"/>), o curral, o cocho, os fardos, o trator, os móveis do depósito e as caixas que abrem
    /// (<see cref="ObraPronta.PontosDeCaixa"/>).</item>
    /// <item>A queimada (fora do Antes): a casa e o celeiro viram a <see cref="KitDaFazenda.Ruina"/> (no Antes, a casa sai
    /// nova e inteira).</item>
    /// </list>
    /// Tudo aqui roda na thread das obras (o kit é puro). As posições saem do <see cref="KitDaFazenda.Arranjo"/>, o mesmo da
    /// silhueta de longe e das peças dos lugares.
    /// </summary>
    public static partial class EspeciaisDeLakewood
    {
        /// <summary>O nome na tela da casa ou do celeiro queimados.</summary>
        public const string NomeDaRuina = "Ruína";

        /// <summary>O tipo é de um lote de fazenda (a lista fixa do projeto, 5.2).</summary>
        public static bool EhDaFazenda(string tipo)
        {
            switch (tipo)
            {
                case "fazenda":
                case "celeiro":
                case "casa da leiteira":
                case "celeiro da leiteira":
                case "casa do milho":
                case "celeiro do milho":
                case "casa do feno":
                case "galpao do feno":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>O tipo é do 2º lote do par (o celeiro ou o galpão do feno).</summary>
        public static bool EhCeleiroDaFazenda(string tipo) =>
            tipo == "celeiro" || tipo == "celeiro da leiteira" || tipo == "celeiro do milho" || tipo == "galpao do feno";

        /// <summary>O nome na tela: "Casa da fazenda", "Celeiro" ou "Galpão de feno" (a ruína é nomeada no <see cref="MontarSemCasa"/>).</summary>
        public static string NomeDaFazenda(string tipo) =>
            tipo == "galpao do feno" ? "Galpão de feno" : EhCeleiroDaFazenda(tipo) ? "Celeiro" : "Casa da fazenda";

        // ------------------------------------------------------------ a casa

        // a casa da fazenda (a da Sullivan; as Farm 2–8 neutras usam a mesma até o C5): 12 × 9 m, 2 andares de 2,9 m. No térreo,
        // o hall com a escada encostada na parede da direita (o molde do Sobrado), a sala na frente, a cozinha atrás, a despensa
        // e o banheiro entre a cozinha e o hall; em cima, o corredor em volta do vão da escada e os 2 quartos. A varanda larga
        // de 2,4 m na frente. O recuo sai das medidas: a parede da frente fica a 8 m da frente do lote (a varanda e os degraus
        // na frente dela), como no Arranjo da fazenda (a silhueta e as peças dos lugares contam com a casa ali).
        static Desenho DesenharCasaDaFazenda(string tipo, System.Random r)
        {
            if (EhCeleiroDaFazenda(tipo)) return null;   // (o celeiro é o PlanoDoCeleiro, sem Planta)
            // (11/12/2026, o C5) as casas dos outros desenhos; "fazenda" (a Sullivan) segue aqui
            switch (tipo)
            {
                case "casa da leiteira": return CasaDaLeiteira(r);
                case "casa do milho": return CasaDoMilho(r);
                case "casa do feno": return CasaDoFeno(r);
            }
            var m = Medidas.DoJogo;
            m.altura = 2.9f;
            var p = new Planta { W = 12f, D = 9f, andares = 2 };
            float x0 = p.X0, x1 = p.X1, z0 = p.Z0, z1 = p.Z1;
            float xH = x1 - (m.larguraEscada + 1.6f);   // o hall (a escada e a passagem ao lado dela)
            const float zM = 0.3f, xC = 0.3f, zB = 2.3f;
            var sala = p.Comodo("sala", 0, x0, z0, xH, zM);
            var coz = p.Comodo("cozinha", 0, x0, zM, xC, z1);
            var desp = p.Comodo("deposito", 0, xC, zM, xH, zB);   // (a despensa: o "deposito" das receitas da mobília)
            var ban = p.Comodo("banheiro", 0, xC, zB, xH, z1);
            var hall = p.Comodo("corredor", 0, xH, z0, x1, z1);
            // a escada sobe para o fundo, encostada na parede da direita
            float ex1 = x1 - m.esp / 2, ex0 = ex1 - m.larguraEscada, zs = z0 + 1.6f;
            p.lances.Add(new LanceDaPlanta { de = 0, x0 = ex0, x1 = ex1, zIni = zs, fechadoEmbaixo = true });
            p.xPortaFrente = xH + 0.75f;
            p.Fora(hall, 0, p.xPortaFrente);
            p.Fora(coz, 2, (x0 + xC) / 2);
            p.Passagem(hall, sala, z0 + 2.4f);
            p.Porta(hall, ban, (zB + z1) / 2);
            p.Passagem(sala, coz, (x0 + xC) / 2);
            p.Porta(coz, desp, (zM + zB) / 2);
            // em cima
            const float zM2 = 0f;
            var corr = p.Comodo("corredor", 1, xH, z0, x1, z1);
            var q1 = p.Comodo("quarto", 1, x0, z0, xH, zM2);
            var q2 = p.Comodo("quarto", 1, x0, zM2, xH, z1);
            p.Porta(corr, q1, z0 + 1.3f);
            p.Porta(corr, q2, (zM2 + z1) / 2 + 0.6f);
            Pintar(sala, "PapelVerde", "Taco");
            Pintar(coz, "Azulejo", "ConcretoClaro");
            Pintar(desp, "ParedeInterna", "Taco");
            Pintar(ban, "Azulejo", "Azulejo");
            Pintar(hall, "ParedeInterna", "Taco");
            Pintar(corr, "ParedeInterna", "Taco");
            Pintar(q1, Um(r, "PapelVerde", "ParedeInterna"), "Taco");
            Pintar(q2, Um(r, "PapelVerde", "ParedeInterna"), "Carpete");
            // a aparência (o projeto, 12.2; a foto do T3 decide entre CarroBranco e PlacaBranca)
            p.cor = "CarroBranco"; p.escura = "ParedeBegeEscura";
            p.telhado = "TelhadoEscuro"; p.telhadoEscuro = "Telhado";
            p.corDaPorta = "Madeira";
            p.varanda = true; p.varandaLarga = true; p.fundoDaVaranda = 2.4f;
            p.cumeeiraNoX = true;
            p.chamine = -1;
            p.janelas = new[] { 3, 1 };
            // o recuo: da frente do lote até a frente da construção (os degraus da varanda), com a parede a RecuoDaCasa
            var lz = Casa.Profundidade(p, m);
            float recuo = KitDaFazenda.RecuoDaCasa + (lz.x - p.Z0);
            return new Desenho { Planta = p, Medidas = m, Recuo = recuo, NaFrente = 0f };
        }

        // (11/12/2026, o C5) o desenho com o recuo das casas da fazenda: a parede da frente a RecuoDaCasa da frente do lote (a
        // varanda e os degraus na frente dela), como no Arranjo (a silhueta e as peças dos lugares contam com a casa ali)
        static Desenho ComORecuoDaFazenda(Planta p, Medidas m)
        {
            var lz = Casa.Profundidade(p, m);
            return new Desenho { Planta = p, Medidas = m, Recuo = KitDaFazenda.RecuoDaCasa + (lz.x - p.Z0), NaFrente = 0f };
        }

        // a casa da leiteira (11/12/2026, o C5; o projeto, 13.1): 11 × 9 m, 2 andares de 2,9 m, branca. O molde da Sullivan com
        // 1 m a menos de largura (a cozinha e a sala mais estreitas): no térreo, o hall com a escada na parede da direita, a
        // sala na frente, a cozinha atrás, a despensa e o banheiro; em cima, o corredor e os 2 quartos. A varanda larga de 2 m.
        static Desenho CasaDaLeiteira(System.Random r)
        {
            var m = Medidas.DoJogo;
            m.altura = 2.9f;
            var p = new Planta { W = 11f, D = 9f, andares = 2 };
            float x0 = p.X0, x1 = p.X1, z0 = p.Z0, z1 = p.Z1;
            float xH = x1 - (m.larguraEscada + 1.6f);
            const float zM = 0.3f, zB = 2.3f;
            float xC = x0 + 5.1f;
            var sala = p.Comodo("sala", 0, x0, z0, xH, zM);
            var coz = p.Comodo("cozinha", 0, x0, zM, xC, z1);
            var desp = p.Comodo("deposito", 0, xC, zM, xH, zB);
            var ban = p.Comodo("banheiro", 0, xC, zB, xH, z1);
            var hall = p.Comodo("corredor", 0, xH, z0, x1, z1);
            float ex1 = x1 - m.esp / 2, ex0 = ex1 - m.larguraEscada, zs = z0 + 1.6f;
            p.lances.Add(new LanceDaPlanta { de = 0, x0 = ex0, x1 = ex1, zIni = zs, fechadoEmbaixo = true });
            p.xPortaFrente = xH + 0.75f;
            p.Fora(hall, 0, p.xPortaFrente);
            p.Fora(coz, 2, (x0 + xC) / 2);
            p.Passagem(hall, sala, z0 + 2.4f);
            p.Porta(hall, ban, (zB + z1) / 2);
            p.Passagem(sala, coz, (x0 + xC) / 2);
            p.Porta(coz, desp, (zM + zB) / 2);
            const float zM2 = 0f;
            var corr = p.Comodo("corredor", 1, xH, z0, x1, z1);
            var q1 = p.Comodo("quarto", 1, x0, z0, xH, zM2);
            var q2 = p.Comodo("quarto", 1, x0, zM2, xH, z1);
            p.Porta(corr, q1, z0 + 1.3f);
            p.Porta(corr, q2, (zM2 + z1) / 2 + 0.6f);
            Pintar(sala, Um(r, "ParedeInterna", "PapelVerde"), "Taco");
            Pintar(coz, "Azulejo", "ConcretoClaro");
            Pintar(desp, "ParedeInterna", "Taco");
            Pintar(ban, "Azulejo", "Azulejo");
            Pintar(hall, "ParedeInterna", "Taco");
            Pintar(corr, "ParedeInterna", "Taco");
            Pintar(q1, Um(r, "PapelVerde", "ParedeInterna"), "Taco");
            Pintar(q2, "ParedeInterna", "Carpete");
            p.cor = "CarroBranco"; p.escura = "ParedeBegeEscura";
            p.telhado = Um(r, "Telhado", "TelhadoEscuro"); p.telhadoEscuro = "TelhadoEscuro";
            p.corDaPorta = Um(r, "Madeira", "PersianaVerde");
            p.varanda = true; p.varandaLarga = true; p.fundoDaVaranda = 2.0f;
            p.cumeeiraNoX = true;
            p.chamine = 1;
            p.janelas = new[] { 3, 1 };
            return ComORecuoDaFazenda(p, m);
        }

        // a casa do milho (11/12/2026, o C5): 10 × 8 m, 1 andar. A sala na frente, a cozinha atrás dela, um hall pequeno entre a
        // sala, o banheiro e o quarto de trás; os 2 quartos do lado direito. A varanda larga.
        static Desenho CasaDoMilho(System.Random r)
        {
            var m = Medidas.DoJogo;
            m.altura = 2.9f;
            var p = new Planta { W = 10f, D = 8f };
            float x0 = p.X0, x1 = p.X1, z0 = p.Z0, z1 = p.Z1;
            const float xS = 0.4f, xK = -1.2f, zS = 0.4f, zH = 2.0f, zQ = 0f;
            var sala = p.Comodo("sala", 0, x0, z0, xS, zS);
            var coz = p.Comodo("cozinha", 0, x0, zS, xK, z1);
            var hall = p.Comodo("corredor", 0, xK, zS, xS, zH);
            var ban = p.Comodo("banheiro", 0, xK, zH, xS, z1);
            var q1 = p.Comodo("quarto", 0, xS, z0, x1, zQ);
            var q2 = p.Comodo("quarto", 0, xS, zQ, x1, z1);
            p.xPortaFrente = x0 + 2.7f;
            p.Fora(sala, 0, p.xPortaFrente);
            p.Fora(coz, 2, (x0 + xK) / 2);
            p.Passagem(sala, coz, (x0 + xK) / 2);
            p.Porta(sala, hall, (xK + xS) / 2);   // (o hall tem 1,6 m: a passagem larga não cabe)
            p.Porta(hall, ban, (xK + xS) / 2);
            p.Porta(hall, q2, (zS + zH) / 2 + 0.05f);
            p.Porta(sala, q1, zQ - 0.9f);
            Pintar(sala, Um(r, "PapelVerde", "ParedeInterna"), "Taco");
            Pintar(coz, "Azulejo", "ConcretoClaro");
            Pintar(hall, "ParedeInterna", "Taco");
            Pintar(ban, "Azulejo", "Azulejo");
            Pintar(q1, "ParedeInterna", "Taco");
            Pintar(q2, Um(r, "PapelVerde", "ParedeInterna"), "Carpete");
            p.cor = Um(r, "ParedeBege", "ParedeAzul");
            p.escura = p.cor == "ParedeAzul" ? "ParedeAzulEscura" : "ParedeBegeEscura";
            p.telhado = Um(r, "TelhadoEscuro", "Telhado"); p.telhadoEscuro = "TelhadoEscuro";
            p.corDaPorta = Um(r, "Madeira", "PersianaVinho");
            p.varanda = true; p.varandaLarga = true; p.fundoDaVaranda = 2.0f;
            p.cumeeiraNoX = true;
            p.chamine = -1;
            p.janelas = new[] { 2, 1 };
            return ComORecuoDaFazenda(p, m);
        }

        // a casa do sítio de feno (11/12/2026, o C5): 8 × 7 m, 1 andar, de madeira. A sala na frente, a cozinha atrás, o quarto
        // e o banheiro do lado direito. A varanda larga.
        static Desenho CasaDoFeno(System.Random r)
        {
            var m = Medidas.DoJogo;
            m.altura = 2.9f;
            var p = new Planta { W = 8f, D = 7f };
            float x0 = p.X0, x1 = p.X1, z0 = p.Z0, z1 = p.Z1;
            const float xS = 0.6f, zS = 0.4f, zB = 1.2f;
            var sala = p.Comodo("sala", 0, x0, z0, xS, zS);
            var coz = p.Comodo("cozinha", 0, x0, zS, xS, z1);
            var qto = p.Comodo("quarto", 0, xS, z0, x1, zB);
            var ban = p.Comodo("banheiro", 0, xS, zB, x1, z1);
            p.xPortaFrente = x0 + 2.2f;
            p.Fora(sala, 0, p.xPortaFrente);
            p.Fora(coz, 2, (x0 + xS) / 2);
            p.Passagem(sala, coz, (x0 + xS) / 2);
            p.Porta(sala, qto, zS - 0.8f);
            p.Porta(coz, ban, (zB + z1) / 2);
            Pintar(sala, Um(r, "ParedeInterna", "PapelVerde"), "Taco");
            Pintar(coz, "Azulejo", "Taco");
            Pintar(qto, "ParedeInterna", "Taco");
            Pintar(ban, "Azulejo", "Azulejo");
            p.cor = Um(r, "MadeiraVelha", "Madeira"); p.escura = "TroncoEscuro";
            p.telhado = Um(r, "TelhadoEscuro", "Telhado"); p.telhadoEscuro = "TelhadoEscuro";
            p.corDaPorta = Um(r, "Madeira", "PersianaVerde");
            p.varanda = true; p.varandaLarga = true; p.fundoDaVaranda = 1.8f;
            p.cumeeiraNoX = r.NextDouble() < 0.5;
            p.chamine = 1;
            p.janelas = new[] { 2, 1 };
            return ComORecuoDaFazenda(p, m);
        }

        // ------------------------------------------------------------ o celeiro (o plano sem Casa)

        /// <summary>
        /// O plano do celeiro (o 2º lote do par): sem <see cref="Casa"/>, com a pegada e a altura do celeiro do desenho, no
        /// meio da largura do lote, a <see cref="KitDaFazenda.RecuoDoCeleiro"/> da frente; a entrada no portão. Null se não
        /// couber no lote.
        /// </summary>
        public static PlanoDaObra PlanoDoCeleiro(LoteDoMapa l, FazendaDoLote f)
        {
            if (l == null || f == null) return null;
            var md = FazendasDaParteC.Medidas(f.Desenho);
            float W = md.Celeiro.x, D = md.Celeiro.y;
            if (W <= 0f || D <= 0f) return null;
            var meio = new Vector2(0f, -l.fundo * 0.5f + KitDaFazenda.RecuoDoCeleiro + D * 0.5f);
            var pegada = Rect.MinMaxRect(meio.x - W * 0.5f, meio.y - D * 0.5f, meio.x + W * 0.5f, meio.y + D * 0.5f);
            if (pegada.xMin < -l.largura * 0.5f + 0.5f || pegada.xMax > l.largura * 0.5f - 0.5f || pegada.yMax > l.fundo * 0.5f - 0.8f) return null;
            return new PlanoDaObra
            {
                Uso = UsoDoLote.Especial,
                Especial = f.TipoDoEspecial,
                Meio = meio,
                Pegada = pegada,
                Altura = md.AlturaDoCeleiro,
                Parede = "CarroVinho",
                Telhado = "Ferrugem",
                Semente = l.semente,
                Entrada = meio + new Vector2(0f, -D * 0.5f),
                TamanhoDoLote = new Vector2(l.largura, l.fundo),
            };
        }

        /// <summary>
        /// O curral ao lado do celeiro (do lado de fora da casa, o +x), no quadro do celeiro: os 4 cantos (a parede do celeiro
        /// é o 4º lado: do canto 0 ao 3). Vazio se não couber no lote. Os pontos ficam aqui para o "reforçar" de depois (o C5).
        /// </summary>
        public static Vector3[] CurralNoCeleiro(DesenhoDaFazenda d)
        {
            var md = FazendasDaParteC.Medidas(d);
            float W = md.Celeiro.x, D = md.Celeiro.y;
            float sobra = md.LoteDoCeleiro.x * 0.5f - W * 0.5f - 0.8f;
            float largura = Mathf.Min(10f, sobra), comprimento = Mathf.Min(12f, D - 3f);
            if (W <= 0f || largura < 4f || comprimento < 4f) return new Vector3[0];
            float xa = W * 0.5f + 0.3f, xb = xa + largura, za = -D * 0.5f + 2f, zb = za + comprimento;
            return new[] { new Vector3(xa, 0f, za), new Vector3(xb, 0f, za), new Vector3(xb, 0f, zb), new Vector3(xa, 0f, zb) };
        }

        /// <summary>
        /// A obra que não é a casa do kit (o 12.1.4 do projeto): o celeiro ou o galpão do feno (sempre) e a ruína da queimada
        /// (a casa ou o celeiro, só fora do Antes). Põe o desenho, a colisão, os móveis e o o.Casa (a CasaPronta, o molde do
        /// fim do MontarGalpao). False: a casa que não é ruína (segue o MontarCasa).
        /// </summary>
        public static bool MontarSemCasa(ObraPronta o, bool antes)
        {
            var pl = o?.Plano;
            var f = pl?.Fazenda;
            if (f == null) return false;
            bool queimada = !antes && f.Estado == EstadoDaFazenda.Queimada;
            if (!f.EhCeleiro && !queimada)
            {
                PortaESangueDaCasa(pl, f, antes);   // (o C5: antes do casa.Montar, que lê os dois)
                return false;
            }
            var r = new System.Random(pl.Semente);
            var vis = o.Desenho;
            var caixas = new List<(Vector3 meio, Vector3 tam, float giro)>();
            var col = new MalhaDeObra();
            var I = Matrix4x4.identity;
            if (!f.EhCeleiro)
            {
                // a casa queimada: a ruína no lugar da casa (a chaminé de pé), sem as caixas e sem a caixa de correio
                float W = pl.Casa != null ? pl.Casa.W : 12f, D = pl.Casa != null ? pl.Casa.D : 9f;
                KitDaFazenda.Ruina(vis, caixas, I, r, W, D, true);
                KitDaFazenda.ParaMalhaDeColisao(caixas, col);
                var ruina = new MalhasDasCasas.CasaPronta { Nome = NomeDaRuina, Colisao = col, Semente = pl.Semente, Largura = W, Fundo = D };
                ruina.Zonas.Add(new MalhasDasCasas.Zona { Centro = new Vector3(0f, 0.1f, 0f), Tamanho = new Vector3(W, 1f, D), Piso = "MadeiraVelha" });
                ruina.Triangulos = vis.Triangulos;
                o.Casa = ruina;
                return true;
            }

            var a = KitDaFazenda.Arranjo(f.Desenho);
            var md = a.Medidas;
            float w = md.Celeiro.x, d = md.Celeiro.y, parede = md.AlturaDoCeleiro;
            bool saqueada = !antes && f.Estado == EstadoDaFazenda.Saqueada;
            // o celeiro (a Ruina na queimada: o Celeiro do kit já troca) ou o galpão do feno
            if (a.Galpao)
            {
                if (queimada) KitDaFazenda.Ruina(vis, caixas, I, r, w, d, false);
                else KitDaFazenda.GalpaoAberto(vis, caixas, I, r, w, d, parede, antes);
            }
            else KitDaFazenda.Celeiro(vis, caixas, I, r, w, d, parede, f.Estado, antes);
            // atrás: o silo (para fora) e o moinho (para dentro), com o rotor à parte
            foreach (var s in a.Silos)
            {
                var ps = a.NoCeleiro(s);
                KitDaFazenda.Silo(vis, caixas, Matrix4x4.Translate(new Vector3(ps.x, 0f, ps.y)), r, f.Estado, antes);
            }
            if (a.TemMoinho)
            {
                var pm = a.NoCeleiro(a.Moinho);
                var pe = new Vector3(pm.x, 0f, pm.y);
                KitDaFazenda.Moinho(vis, caixas, Matrix4x4.Translate(pe), r, f.Estado, antes);
                // (o rotor com a altura de verdade no canal do abandono, como a obra, e a origem no cubo: ele gira em volta dela).
                // (11/12/2026, o C5) Na queimada, o moinho fica sem o rotor (o projeto, 13.1).
                if (!queimada)
                {
                    var cubo = pe + KitDaFazenda.CuboDoMoinho;
                    var bruto = MalhaDeObra.Emprestar();
                    KitDaFazenda.RotorDoMoinho(bruto, Matrix4x4.Translate(Vector3.up * cubo.y), r, antes);
                    var rotor = MalhaDeObra.Emprestar();
                    rotor.Juntar(bruto, Matrix4x4.Translate(Vector3.down * cubo.y), false, altura: true);
                    MalhaDeObra.Devolver(bruto);
                    o.QueGiram.Add(new PecaQueGira { Malha = rotor, Lugar = cubo, Giro = Quaternion.identity, Nome = "o rotor do moinho" });
                }
            }
            // o trator na frente do portão, virado 20°
            if (a.TemTrator)
            {
                var pt = a.NoCeleiro(a.Trator);
                KitDaFazenda.Trator(vis, caixas, Matrix4x4.TRS(new Vector3(pt.x, 0f, pt.y), Quaternion.Euler(0f, a.GiroDoTrator, 0f), Vector3.one), r, antes);
            }
            // o curral (a parede do celeiro fecha o 4º lado; um vão de 2,4 m na frente) e o cocho dentro dele
            var curral = CurralNoCeleiro(f.Desenho);
            if (curral.Length == 4)
            {
                var vao = curral[0] + (curral[1] - curral[0]).normalized * Mathf.Max(0f, (curral[1] - curral[0]).magnitude - 2.4f);
                if ((vao - curral[0]).magnitude > 0.5f) KitDaFazenda.Cerca(vis, caixas, I, r, curral[0], vao, antes);
                KitDaFazenda.Cerca(vis, caixas, I, r, curral[1], curral[2], antes);
                KitDaFazenda.Cerca(vis, caixas, I, r, curral[2], curral[3], antes);
                var meioDoCurral = (curral[0] + curral[2]) * 0.5f;
                KitDaFazenda.Cocho(vis, caixas, Matrix4x4.TRS(new Vector3(curral[0].x + 0.7f, 0f, meioDoCurral.z), Quaternion.Euler(0f, 90f, 0f), Vector3.one), r);
                // (11/12/2026, o C5) a fortificada: 6 fardos redondos empilhados na porteira (o vão de 2,4 m), 2 fileiras de 2
                // embaixo (uma do lado de fora, outra do de dentro) e 1 em cima de cada uma, os eixos ao longo do vão
                if (!antes && f.Estado == EstadoDaFazenda.Fortificada)
                {
                    var rf = new System.Random(pl.Semente + 6006);
                    var porteira = (vao + curral[1]) * 0.5f;
                    var ao = (curral[1] - vao).normalized;
                    float giroDoVao = Mathf.Atan2(ao.z, ao.x) * -Mathf.Rad2Deg;   // (o eixo do fardo, o x dele, ao longo do vão)
                    var dentro = Vector3.Cross(Vector3.up, ao).normalized;
                    if (Vector3.Dot(dentro, meioDoCurral - porteira) < 0f) dentro = -dentro;
                    for (int fila = 0; fila < 2; fila++)
                    {
                        var meioDaFila = porteira + dentro * (fila == 0 ? -0.75f : 0.75f);
                        for (int k = 0; k < 2; k++)
                        {
                            var M = Matrix4x4.TRS(meioDaFila + ao * (k == 0 ? -0.62f : 0.62f), Quaternion.Euler(0f, giroDoVao + Entre(rf, -4f, 4f), 0f), Vector3.one);
                            KitDaFazenda.FardoRedondo(vis, caixas, M, rf, false);
                        }
                        var Mc = Matrix4x4.TRS(meioDaFila + Vector3.up * 1.26f, Quaternion.Euler(0f, giroDoVao + Entre(rf, -6f, 6f), 0f), Vector3.one);
                        KitDaFazenda.FardoRedondo(vis, caixas, Mc, rf, false);
                    }
                }
            }
            // os fardos (fora da queimada): 6 redondos numa fileira do lado da casa, 8 quadrados em 2 camadas na frente.
            // (11/12/2026, o C5) No sítio de feno (o galpão), 2 fileiras de cada: 12 redondos e 20 quadrados (5 por camada).
            if (!queimada)
            {
                int fileiras = a.Galpao ? 2 : 1, porCamada = a.Galpao ? 5 : 4;
                float xr = -w * 0.5f - 1.4f;
                for (int fila = 0; fila < fileiras; fila++)
                    for (int k = 0; k < 6; k++)
                    {
                        var M = Matrix4x4.TRS(new Vector3(xr - fila * 1.6f + Entre(r, -0.15f, 0.15f), 0f, -d * 0.5f + 1.6f + k * 1.55f),
                                              Quaternion.Euler(0f, Entre(r, -6f, 6f), 0f), Vector3.one);
                        KitDaFazenda.FardoRedondo(vis, caixas, M, r, antes);
                    }
                float xq = -w * 0.5f + 0.9f, zq = -d * 0.5f - 1.1f;
                for (int fila = 0; fila < fileiras; fila++)
                    for (int camada = 0; camada < 2; camada++)
                        for (int k = 0; k < porCamada; k++)
                        {
                            var M = Matrix4x4.TRS(new Vector3(xq + k * 0.55f + camada * 0.12f, camada * 0.45f, zq - fila * 1.15f + Entre(r, -0.05f, 0.05f)),
                                                  Quaternion.Euler(0f, Entre(r, -4f, 4f), 0f), Vector3.one);
                            KitDaFazenda.FardoQuadrado(vis, caixas, M, r);
                        }
            }
            KitDaFazenda.ParaMalhaDeColisao(caixas, col);
            caixas.Clear();

            // o depósito (o canto do fundo do lado -x): as estantes e as caixas (os móveis antigos, com o saque da fazenda),
            // os 2 baús e o caixote numa baia (as caixas que abrem). Nada disso na ruína.
            var pontos = new List<PontoDeMovel>();
            if (!queimada)
            {
                var dep = KitDaFazenda.DepositoDoCeleiro(w, d);
                float piso = a.Galpao ? 0.2f : KitDaFazenda.PisoDoCeleiro;
                void Movel(string tipo, Vector3 centro, float giro, Vector3 tam, int sala) =>
                    pontos.Add(new PontoDeMovel { tipo = tipo, centro = centro, giro = giro, tamanho = tam, saque = true, comodo = "deposito", andar = 0, unidade = PontoDeMovel.Fazenda, sala = sala });
                // as estantes ao longo da parede -x (a frente para +x)
                for (int k = 0; k < 2; k++)
                {
                    float z = dep.yMin + 0.95f + k * 1.9f;
                    if (z + 0.9f > dep.yMax - 0.7f) break;
                    Movel("estante de aco", new Vector3(dep.xMin + 0.3f, piso, z), 90f, new Vector3(1.8f, 2.2f, 0.6f), 1);
                }
                // as caixas no canto do outro lado
                Movel("caixas", new Vector3(dep.xMax - 0.4f, piso, dep.yMax - 0.35f), 0f, new Vector3(0.6f, 0.6f, 0.6f), 1);
                Movel("caixas", new Vector3(dep.xMax - 0.4f, piso, dep.yMax - 1.05f), 0f, new Vector3(0.6f, 0.6f, 0.6f), 1);
                Mobilia.Por(pontos, vis, col, pl.Semente);
                // os 2 baús na parede do fundo (a boca para -z) e o caixote numa baia (a boca para o corredor)
                for (int k = 0; k < 2; k++)
                    PorACaixa(o, vis, col, new Vector3(dep.xMin + 1.4f + k * 1.2f, piso, dep.yMax - 0.32f), Entre(r, -6f, 6f), SaqueDoLugar.Bau, saqueada, antes, 1f);
                var baias = KitDaFazenda.BaiasDoCeleiro(w, d);
                if (baias.Count > 0)
                {
                    var b = baias[r.Next(baias.Count)];
                    float lado = Mathf.Sign(b.x);
                    PorACaixa(o, vis, col, b + new Vector3(lado * 0.6f, 0f, 0f), lado > 0f ? 90f : -90f, SaqueDoLugar.Caixote, saqueada, antes, 1f);
                }
            }

            var pronta = new MalhasDasCasas.CasaPronta
            {
                Nome = queimada ? NomeDaRuina : pl.Nome,
                Colisao = col,
                Semente = pl.Semente,
                Largura = w,
                Fundo = d,
            };
            if (!queimada)
            {
                pronta.CentroDeDentro = new Vector3(0f, parede * 0.5f, 0f);
                pronta.TamanhoDeDentro = new Vector3(w - 0.6f, parede, d - 0.6f);
            }
            pronta.Moveis.AddRange(pontos);
            pronta.Zonas.Add(new MalhasDasCasas.Zona { Centro = new Vector3(0f, a.Galpao ? 0.2f : KitDaFazenda.PisoDoCeleiro, 0f), Tamanho = new Vector3(w, 1f, d), Piso = "Concreto" });
            pronta.Triangulos = vis.Triangulos;
            o.Casa = pronta;
            return true;
        }

        // um baú ou um caixote (a forma do SaqueDoLugar) no ponto e no giro dados, nas coordenadas da obra: o desenho do kit
        // (aberto na saqueada), a caixa de colisão e o ponto da caixa que abre (fora do Antes). 'sx' espelha o ponto (-1).
        static void PorACaixa(ObraPronta o, MalhaDeObra vis, MalhaDeObra col, Vector3 lugar, float giro, byte forma, bool aberta, bool antes, float sx)
        {
            var caixas = new List<(Vector3 meio, Vector3 tam, float giro)>();
            var M = Matrix4x4.TRS(lugar, Quaternion.Euler(0f, giro, 0f), Vector3.one);
            if (forma == SaqueDoLugar.Caixote)
            {
                if (aberta) KitDaFazenda.CaixoteAberto(vis, caixas, M);
                else KitDaFazenda.Caixote(vis, caixas, M);
            }
            else
            {
                if (aberta) KitDaFazenda.BauAberto(vis, caixas, M);
                else KitDaFazenda.Bau(vis, caixas, M);
            }
            KitDaFazenda.ParaMalhaDeColisao(caixas, col);
            if (antes) return;   // (no Antes, as peças aparecem; as caixas que abrem não)
            o.PontosDeCaixa.Add(new PontoDeCaixa
            {
                Lugar = new Vector3(sx * lugar.x, lugar.y, lugar.z),
                Giro = sx * giro,
                Forma = forma,
                Unidade = PontoDeMovel.Fazenda,
            });
        }

        static float Entre(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        // (11/12/2026, o C5) um número de 0 a 1 pela semente e por um índice (o mesmo em qualquer thread e em qualquer máquina)
        static float Sorte01(int semente, int i)
        {
            unchecked
            {
                uint h = (uint)semente * 0x9E3779B1u ^ ((uint)i + 0x7F4A7C15u);
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>
        /// (11/12/2026, o C5; o projeto, 13.1) A porta da frente e o sangue da casa da fazenda pelo estado, no plano, logo antes
        /// do casa.Montar (que lê os dois): fora do Antes, a fortificada tem a porta fechada (o bilhete fica nela, por fora); as
        /// outras, aberta, como os especiais. O sangue das Farms 2–8 sai da semente (0 a 3) e a saqueada tem mais 1; a
        /// Sullivan fica com o do Desenhar (ela nunca é saqueada). Tudo pela semente: montar de novo dá o mesmo.
        /// (11/12/2026, a revisão do C5) O valor não depende da época: o plano (a Planta) é o mesmo nas duas épocas e as obras
        /// montam em várias threads, e a obra do Antes e a de depois podiam escrever valores diferentes uma no meio da outra.
        /// Agora as duas escrevem o mesmo. No Antes isso não muda nada que se veja: a casa nova (o Obra.nova) não desenha o
        /// sangue, e a porta fechada da fortificada é a de uma casa com gente morando.
        /// </summary>
        static void PortaESangueDaCasa(PlanoDaObra pl, FazendaDoLote f, bool antes)
        {
            var pc = pl?.Casa;
            if (pc == null || f == null) return;
            pc.portaDaFrenteAberta = f.Estado != EstadoDaFazenda.Fortificada;
            if (f.Numero == 1) return;
            pc.sangue = Mathf.Min(3, (int)(Sorte01(pc.semente, 404) * 4f)) + (f.Estado == EstadoDaFazenda.Saqueada ? 1 : 0);
        }

        // (11/12/2026, a revisão do C5) as janelas que o AbandonoDaObra.Fortificar tapou (as mesmas: as paredes de fora acima do
        // chão, as aberturas que não são portas) entram no Obra.tapadas, para o abandono não pôr nada em cima
        static void MarcarAsTapadas(Obra obra, List<Parede> paredes)
        {
            foreach (var w in paredes)
            {
                if (!w.ext || w.baseY <= -0.5f) continue;
                foreach (var ab in w.aberturas)
                    if (!ab.EhPorta && !obra.Tapada(w, ab)) obra.tapadas.Add(new Vector4(w.a.x, w.a.y, w.baseY, ab.ini));
            }
        }

        // ------------------------------------------------------------ o lote da casa

        /// <summary>
        /// O que fica no lote da casa da fazenda (o 12.1.5 do projeto), por cima da casa montada (nas coordenadas da planta; os
        /// pontos das caixas já espelhados, se a casa for): a caixa de correio na beira da frente com o nome, a banca vazia a 4 m
        /// dela com a placa (só na Sullivan), 2 caixotes na varanda (do lado longe da porta) e 1 baú no quarto da frente (em
        /// cima, se a casa tiver 2 andares). (11/12/2026, o C5) Em todas as 8; fora do Antes, o estado: a fortificada com as
        /// janelas de fora tapadas (<see cref="AbandonoDaObra.Fortificar"/>, antes do Abandonar) e a saqueada com 70% dos
        /// móveis sem saque (a unidade 0: a mobília fica, o saque some). No Antes, as peças aparecem e as caixas não abrem.
        /// </summary>
        public static void ExtrasDaFazenda(Casa c, ObraPronta o, bool antes)
        {
            var pl = o?.Plano;
            var f = pl?.Fazenda;
            if (c == null || f == null || f.EhCeleiro) return;
            var p = c.p;
            // (11/12/2026, o C5) a fortificada: as janelas de fora tapadas (aqui, antes do Abandonar: as tapadas não quebram)
            if (!antes && f.Estado == EstadoDaFazenda.Fortificada)
            {
                AbandonoDaObra.Fortificar(c, p.semente);
                // (11/12/2026, a revisão do C5) o Fortificar prega as tábuas, mas não marca as janelas no Obra.tapadas (a casa do
                // acampamento, de onde ele vem, não passa pelo abandono depois). Sem a marca, o Abandonar punha outra tábua, o
                // vidro quebrado ou a janela que abre (com as portas vivas) atrás das tábuas.
                MarcarAsTapadas(c, c.paredes);
                MarcarAsTapadas(c, c.paredesDeFora);
            }
            var r = new System.Random(p.semente + 1010);
            var caixas = new List<(Vector3 meio, Vector3 tam, float giro)>();
            float sx = p.espelhar ? -1f : 1f;
            bool saqueada = !antes && f.Estado == EstadoDaFazenda.Saqueada;
            string nome = FazendasDaParteC.Placa(f.Numero, f.Desenho);

            // a beira da frente do lote, no quadro da obra (o meio da casa na origem; o lote é simétrico em x)
            float fundoDoLote = pl.TamanhoDoLote.y > 0f ? pl.TamanhoDoLote.y : FazendasDaParteC.Medidas(f.Desenho).LoteDaCasa.y;
            float larguraDoLote = pl.TamanhoDoLote.x > 0f ? pl.TamanhoDoLote.x : FazendasDaParteC.Medidas(f.Desenho).LoteDaCasa.x;
            float zFrente = -fundoDoLote * 0.5f - pl.Meio.y;
            // (as peças do lote vão na casa, que se espelha inteira com ela; a casa fica no meio da largura do lote)
            float xTrilha = p.xPortaFrente;

            // a caixa de correio, à direita da trilha da porta, na beira da frente; o nome dos dois lados
            var correio = new Vector3(xTrilha + 1.6f, 0f, zFrente + 0.6f);
            var Mc = Matrix4x4.Translate(correio);
            KitDaFazenda.CaixaDeCorreio(c.vis, caixas, Mc, r);
            float hc = Mathf.Min(0.075f, 0.44f / Mathf.Max(0.01f, Letras.Largura(nome, 1f)));
            c.Letreiro(nome, Mc.MultiplyPoint3x4(KitDaFazenda.NomeNaCaixaDeCorreio) - Vector3.up * (hc * 0.5f), Vector3.back, Vector3.left, hc, "Pneu", plano: true, sai: 0.004f);
            c.Letreiro(nome, Mc.MultiplyPoint3x4(KitDaFazenda.NomeNaCaixaDeCorreioDoOutroLado) - Vector3.up * (hc * 0.5f), Vector3.forward, Vector3.right, hc, "Pneu", plano: true, sai: 0.004f);

            // a banca vazia, 4 m adiante (o freguês do lado da estrada), com a placa (só na Sullivan: o C5)
            if (f.Numero == 1)
            {
                float xBanca = Mathf.Min(correio.x + 4f, larguraDoLote * 0.5f - 1.8f);
                var Mb = Matrix4x4.Translate(new Vector3(xBanca, 0f, zFrente + 1.3f));
                KitDaFazenda.BancaVazia(c.vis, caixas, Mb, r, antes);
                string placa = nome + " FARM STAND";
                float hb = Mathf.Min(0.2f, (KitDaFazenda.LarguraDaPlacaDaBanca - 0.25f) / Mathf.Max(0.01f, Letras.Largura(placa, 1f)));
                c.Letreiro(placa, Mb.MultiplyPoint3x4(KitDaFazenda.PlacaDaBanca) - Vector3.up * (hb * 0.5f), Vector3.right, Vector3.back, hb, "PlacaVermelha", plano: true, sai: 0.004f);
            }
            KitDaFazenda.ParaMalhaDeColisao(caixas, c.col);
            caixas.Clear();

            // os 2 caixotes na varanda (do lado longe da porta: na Sullivan e na leiteira, à esquerda; nas outras, à direita)
            float yVaranda = c.Base(0), zVaranda = p.Z0 - c.m.esp / 2 - 1.0f;
            float xCaixote = p.xPortaFrente >= 0f ? p.X0 + 1.0f : p.X1 - 1.9f;
            PorACaixa(o, c.vis, c.col, new Vector3(xCaixote, yVaranda, zVaranda - 0.1f), Entre(r, -8f, 8f), SaqueDoLugar.Caixote, saqueada, antes, sx);
            PorACaixa(o, c.vis, c.col, new Vector3(xCaixote + 0.9f, yVaranda, zVaranda + 0.1f), Entre(r, -8f, 8f), SaqueDoLugar.Caixote, saqueada, antes, sx);

            // o baú no quarto da frente, em cima: encostado na parede da esquerda (a boca para +x); os móveis que ficariam em
            // cima dele saem da lista
            // (o C5: nas casas de 1 andar, o quarto da frente do térreo)
            int andarDoBau = Mathf.Min(1, p.andares - 1);
            Comodo quarto = null;
            foreach (var k in p.comodos)
                if (k.andar == andarDoBau && k.tipo == "quarto" && (quarto == null || k.z0 < quarto.z0)) quarto = k;
            if (quarto != null)
            {
                var bau = new Vector3(quarto.x0 + c.m.esp / 2 + KitDaFazenda.TamanhoDoBau.z * 0.5f + 0.05f, c.Base(andarDoBau), Mathf.Min(quarto.z1 - 1.0f, quarto.z0 + 1.6f));
                // (os pontos da casa ainda sem espelhar: o mesmo quadro do baú)
                c.moveis.RemoveAll(pm => pm.andar == andarDoBau && Mathf.Abs(pm.centro.y - bau.y) < 1f
                                         && new Vector2(pm.centro.x - bau.x, pm.centro.z - bau.z).magnitude < 0.6f + 0.5f * Mathf.Max(pm.tamanho.x, pm.tamanho.z));
                PorACaixa(o, c.vis, c.col, bau, -90f, SaqueDoLugar.Bau, saqueada, antes, sx);
            }

            // (11/12/2026, o C5) a saqueada: 70% dos móveis da casa (pela semente) ficam sem saque, a unidade 0 (a casa já foi
            // revirada). Os móveis continuam lá: a mobília nova não olha a unidade.
            if (saqueada)
            {
                for (int i = 0; i < c.moveis.Count; i++)
                {
                    var pm = c.moveis[i];
                    if (pm.unidade <= 0 || Sorte01(p.semente, 7000 + i) >= 0.7f) continue;
                    pm.unidade = 0;
                    c.moveis[i] = pm;
                }
            }
        }
    }
}
