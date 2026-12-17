using System;
using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.World
{
    /// <summary>As três peças de cada setor do forte: o casco (os prédios e os abrigos), o miúdo (o resto) e o "CLEAR".</summary>
    public enum ParteDoSetor : byte { Casco, Miudo, Clear }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.4 e 8.1) O arranjo dos 5 setores do Fort Crowley: onde vai cada
    /// coisa do kit do forte (o <see cref="KitDoForte"/> do K3) no quadro do setor (o u para o leste, o v para o norte, a partir
    /// do centro do setor: o setor tem o giro 0, então o noPar é o mapa menos o centro), as 20 caixas e as duas listas de pontos
    /// das vagas que o F10b lê (<see cref="PontosDoSetor"/> e <see cref="PontosDeTrabalho"/>). Puro: só contas e o kit (sem
    /// nada da cena; nenhum Matrix4x4.TRS nem Quaternion.Euler, que são nativos): roda em qualquer thread e no teste do rascunho,
    /// fora da Unity. As peças (o <see cref="LugaresNaCena"/>) põem o chão (a altura de cada ponto sobre a base da peça).
    /// <para>As regras do lugar de cada coisa (o projeto 7.4): nenhuma a menos de 4 m da Crowley Road (que atravessa o S1 pelo
    /// oeste e o S5 pelo sudoeste) nem dentro da base provisória + 6 m (o S5: o comando e o depósito nos cantos de nordeste e de
    /// noroeste, a 50 m do centro; assim os pontos de dia deles ficam a mais de 25 m da cerca dela, o que o F10b pede).</para>
    /// </summary>
    public static class ArranjoDoForte
    {
        /// <summary>O que é cada coisa (as do casco primeiro, até o <see cref="Coisa.Deposito"/>).</summary>
        public enum Coisa : byte
        {
            BarracaMedica, Faixa, BarracaoCasco, Hangar, Aviao, Galpao, Helicoptero, Tanque, Comando, Deposito,
            Maca, SacoDeCorpo, Cadeira, Gerador, Placa, BarracaoMiolo, Varal, Pista, Carrinho, Tambor, Heliponto, SacosDeAreia,
            PilhaDeMunicao, CaixaDeMunicao, CaixaArrombada, Pastas, Bau, Caixote, CaixoteDeArmas,
        }

        /// <summary>
        /// Uma coisa do setor: no quadro do setor (Pai -1: o x e o z são o u e o v, o y é a altura sobre o chão daquele ponto) ou
        /// no quadro de outra coisa (Pai: o índice dela; o y é a altura sobre o pé dela: o piso do prédio). O giro em graus, o
        /// mesmo do Quaternion.Euler(0, giro, 0) (o +z vai para o +x). N: quantos (os sacos de areia, a pilha de munição).
        /// </summary>
        public readonly struct Item
        {
            public readonly Coisa Coisa;
            public readonly int Pai;
            public readonly Vector3 Lugar;
            public readonly float Giro;
            public readonly int N;

            public Item(Coisa coisa, Vector3 lugar, float giro, int pai = -1, int n = 0)
            {
                Coisa = coisa;
                Lugar = lugar;
                Giro = giro;
                Pai = pai;
                N = n;
            }

            /// <summary>A coisa vai no casco (os prédios e os destroços grandes, com os abrigos); senão, no miúdo.</summary>
            public bool NoCasco => Coisa <= Coisa.Deposito;
        }

        /// <summary>Um abrigo (o chão coberto de um prédio): o meio no quadro da peça (o y é o piso), a meia, o giro e a altura.</summary>
        public struct Abrigo
        {
            public Vector3 Meio;
            public Vector2 Meia;
            public float Giro;
            public float Altura;
        }

        /// <summary>O que o Fazer do casco deixa para o Depois da peça (na thread principal): os abrigos e a porta da sala trancada.</summary>
        public sealed class Saidas
        {
            public readonly List<Abrigo> Abrigos = new List<Abrigo>();
            /// <summary>A sala trancada do comando (o S5): fora dos pontos de dia.</summary>
            public bool TemSala;
            public Abrigo Sala;
            public bool TemPorta;
            /// <summary>O pé da porta da sala (no meio dela), no quadro da peça; o giro; o tamanho (largura, altura, espessura).</summary>
            public Vector3 PortaLugar, PortaTamanho;
            public float PortaGiro;

            public void Limpar()
            {
                Abrigos.Clear();
                TemSala = false;
                TemPorta = false;
            }
        }

        // ------------------------------------------------------------------ os números

        /// <summary>A pista do S3 (no quadro do setor; o pátio sem árvores do ChaoDeLakewood.PatiosDoLote3 é o mesmo retângulo).</summary>
        public static Vector2 MeioDaPista => ChaoDeLakewood.PistaDoForteNoSetor;
        public static Vector2 MeiaDaPista => ChaoDeLakewood.MeiaPistaDoForte;
        /// <summary>O passo das grades das vagas (m): o pátio de noite e os abrigos de dia (o projeto 8.1).</summary>
        public const float GradeDaNoite = 12f, GradeDoDia = 2.5f;
        /// <summary>Os pontos da noite ficam a pelo menos isto de uma caixa de colisão (m); os de dia, isto.</summary>
        public const float LongeDasCaixasDeNoite = 3f, LongeDasCaixasDeDia = 0.5f;
        /// <summary>A altura em que uma caixa de colisão atrapalha quem anda (sobre o pé da peça): o piso e o teto não contam.</summary>
        const float ObstaculoDe = 0.3f, ObstaculoAte = 1.8f;
        /// <summary>O rádio do comando (no quadro do prédio: em cima da mesa da sala) e o meio e a meia do prédio (para a distância).</summary>
        public static readonly Vector3 RadioNoComando = new Vector3(6f, 1.25f, 3.4f);
        public static readonly Vector2 MeiaDoComando = new Vector2(KitDoForte.LarguraDoComando * 0.5f, KitDoForte.FundoDoComando * 0.5f);
        /// <summary>A dica da porta trancada (o projeto 7.4).</summary>
        public const string DicaDaSala = "Uma porta de aço com cadeado. Lá dentro, um rádio e mapas na parede.";

        // a meia de cada coisa grande, para a base: a média do chão no meio e nos 4 cantos (o resto pisa no chão do próprio ponto)
        static Vector2 MeiaDe(Coisa c) => c switch
        {
            Coisa.BarracaMedica => new Vector2(3f, 5f),
            Coisa.BarracaoCasco => new Vector2(15f, 4.5f),
            Coisa.Hangar => new Vector2(20f, 15f),
            Coisa.Aviao => new Vector2(4f, 9f),
            Coisa.Galpao => new Vector2(12f, 6f),
            Coisa.Helicoptero => new Vector2(2f, 6f),
            Coisa.Tanque => new Vector2(2.2f, 3.9f),
            Coisa.Comando => new Vector2(10f, 6f),
            Coisa.Deposito => new Vector2(12f, 6f),
            _ => Vector2.zero,
        };

        // o piso de cada prédio (sobre o pé dele) e a altura do abrigo
        static float PisoDe(Coisa c) => c switch
        {
            Coisa.BarracaoCasco => 0.15f,
            Coisa.Hangar => 0.1f,
            Coisa.Aviao => 0.3f,
            Coisa.Comando => 0.2f,
            _ => 0f,
        };

        static float AlturaDoAbrigo(Coisa c) => c switch
        {
            Coisa.BarracaMedica => 3.0f,
            Coisa.BarracaoCasco => 3.2f,
            Coisa.Hangar => 11.5f,
            Coisa.Aviao => 3.6f,
            Coisa.Galpao => 4.0f,
            Coisa.Comando => 3.4f,
            Coisa.Deposito => 4.4f,
            _ => 3f,
        };

        // ------------------------------------------------------------------ os 5 setores

        static readonly Item[][] _itens = { null, Setor1(), Setor2(), Setor3(), Setor4(), Setor5() };

        /// <summary>As coisas do setor n (1 a 5), na ordem (o Pai aponta para trás). O mesmo vetor sempre: só ler.</summary>
        public static IReadOnlyList<Item> Itens(int n) => _itens[Mathf.Clamp(n, 1, DesenhoDoLote3.QuantosSetores)];

        static Vector3 P(float u, float v, float y = 0f) => new Vector3(u, y, v);

        static int Por(List<Item> l, Coisa c, Vector3 lugar, float giro, int pai = -1, int n = 0)
        {
            l.Add(new Item(c, lugar, giro, pai, n));
            return l.Count - 1;
        }

        // o S1, o portão e a triagem: a Crowley Road passa no oeste (u −49 no sul, u −16 no norte); tudo a leste dela
        static Item[] Setor1()
        {
            var l = new List<Item>();
            var barracas = new int[4];
            for (int k = 0; k < 4; k++) barracas[k] = Por(l, Coisa.BarracaMedica, P(-8f + 12f * k, 16f), 0f);
            Por(l, Coisa.Faixa, P(-28f, 0f), 90f);
            // as macas: 2 em cada barraca (encostadas nos lados) e 4 na frente
            foreach (int b in barracas)
            {
                Por(l, Coisa.Maca, P(-1.7f, 1.0f), 0f, b);
                Por(l, Coisa.Maca, P(1.7f, 1.0f), 0f, b);
            }
            foreach (float u in new[] { -2f, 2f, 10f, 22f }) Por(l, Coisa.Maca, P(u, 4f), 90f);
            // os 24 sacos de corpos, em 3 fileiras de 8
            for (int f = 0; f < 3; f++)
                for (int k = 0; k < 8; k++) Por(l, Coisa.SacoDeCorpo, P(12f + 2f * k, -6f - 3f * f), 0f);
            // as cadeiras da triagem, o gerador e a placa (de frente para a estrada, a oeste)
            for (int k = 0; k < 6; k++) Por(l, Coisa.Cadeira, P(-14f + 2f * k, -4f), 180f);
            Por(l, Coisa.Gerador, P(36f, 10f), 90f);
            Por(l, Coisa.Placa, P(-27f, 20f), 90f);
            // as caixas (1011): um baú no fundo da 1ª e da 3ª barraca, um caixote ao lado do gerador
            Por(l, Coisa.Bau, P(-1.8f, 4.2f), 0f, barracas[0]);
            Por(l, Coisa.Bau, P(-1.8f, 4.2f), 0f, barracas[2]);
            Por(l, Coisa.Caixote, P(36f, 12.6f), 90f);
            return l.ToArray();
        }

        // o S2, os quartéis: 3 barracões no oeste (as portas para o sul), o varal e o pátio no leste
        static Item[] Setor2()
        {
            var l = new List<Item>();
            var barracoes = new int[3];
            float[] vs = { 28f, 6f, -16f };
            for (int k = 0; k < 3; k++) barracoes[k] = Por(l, Coisa.BarracaoCasco, P(-10f, vs[k]), 0f);
            foreach (int b in barracoes) Por(l, Coisa.BarracaoMiolo, Vector3.zero, 0f, b);
            Por(l, Coisa.Varal, P(24f, 14f), 0f);
            Por(l, Coisa.Placa, P(25f, -38f), -45f);
            for (int k = 0; k < 4; k++) Por(l, Coisa.Cadeira, P(14f + 1.6f * k, -2f), 160f + 15f * k);
            // as caixas (1011): um baú em cada barracão, no vão entre o beliche e o armário (o beliche em x, o armário em x + 2,5;
            // o beliche tombado vai até x + 0,95 e o armário começa em x + 2,2: o baú de 1 m no meio, x + 1,575), 2 caixotes no varal
            Por(l, Coisa.Bau, P(-12.5f + 1.575f, 3.95f, PisoDe(Coisa.BarracaoCasco)), 0f, barracoes[0]);
            Por(l, Coisa.Bau, P(2.5f + 1.575f, 3.95f, PisoDe(Coisa.BarracaoCasco)), 0f, barracoes[1]);
            Por(l, Coisa.Bau, P(-2.5f + 1.575f, 3.95f, PisoDe(Coisa.BarracaoCasco)), 0f, barracoes[2]);
            Por(l, Coisa.Caixote, P(21.5f, 11.5f), 20f);
            Por(l, Coisa.Caixote, P(26.5f, 11.5f), -10f);
            return l.ToArray();
        }

        // o S3, a pista e o hangar: o hangar no sudoeste (a boca para o norte, para a pista), o avião partido a leste dele
        static Item[] Setor3()
        {
            var l = new List<Item>();
            int hangar = Por(l, Coisa.Hangar, P(-25f, -22f), 180f);
            int aviao = Por(l, Coisa.Aviao, P(25f, -10f), -90f);
            Por(l, Coisa.Pista, P(MeioDaPista.x, MeioDaPista.y), 0f);
            Por(l, Coisa.Carrinho, P(-32f, 8f), 15f);
            Por(l, Coisa.Carrinho, P(-20f, 6.5f), -10f);
            Por(l, Coisa.Carrinho, P(-8f, 9f), 80f);
            var tambores = new[] { P(-50f, -40f), P(-51.2f, -40.4f), P(-50.6f, -41.2f), P(-49.4f, -41f), P(-52f, -38.8f), P(-48.5f, -39.5f) };
            foreach (var t in tambores) Por(l, Coisa.Tambor, t, 0f);
            Por(l, Coisa.Placa, P(0f, -45f), 0f);
            // as caixas (1011): 2 caixotes no fundo do hangar, um baú na fuselagem do avião
            Por(l, Coisa.Caixote, P(-12f, 11f, PisoDe(Coisa.Hangar)), 0f, hangar);
            Por(l, Coisa.Caixote, P(-10.5f, 11.3f, PisoDe(Coisa.Hangar)), 15f, hangar);
            Por(l, Coisa.Bau, P(0f, 3f, PisoDe(Coisa.Aviao)), 90f, aviao);
            return l.ToArray();
        }

        // o S4, o heliponto e os tanques: o galpão no noroeste (aberto para o sul), o helicóptero caído no nordeste, o H no meio
        static Item[] Setor4()
        {
            var l = new List<Item>();
            int galpao = Por(l, Coisa.Galpao, P(-25f, 30f), 0f);
            Por(l, Coisa.Helicoptero, P(25f, 22f), 30f);
            Por(l, Coisa.Tanque, P(-38f, -22f), 20f);
            Por(l, Coisa.Tanque, P(36f, -30f), -60f);
            Por(l, Coisa.Heliponto, P(5f, -8f), 0f);
            Por(l, Coisa.SacosDeAreia, P(-8f, 18f), 0f, -1, 12);
            Por(l, Coisa.SacosDeAreia, P(18f, -22f), 90f, -1, 12);
            Por(l, Coisa.SacosDeAreia, P(-20f, -8f), 45f, -1, 12);
            Por(l, Coisa.Tambor, P(-12f, 22f), 0f);
            Por(l, Coisa.Tambor, P(-11.3f, 22.6f), 0f);
            Por(l, Coisa.Placa, P(-10f, -46f), 0f);
            // as caixas (1011): 2 baús e um caixote no fundo do galpão
            Por(l, Coisa.Bau, P(-10.3f, 4.9f), 0f, galpao);
            Por(l, Coisa.Bau, P(2.5f, 4.9f), 0f, galpao);
            Por(l, Coisa.Caixote, P(-2.5f, 4.9f), 0f, galpao);
            return l.ToArray();
        }

        // o S5, o comando e o depósito: a provisória no meio (40 × 40, girada pela estrada), a estrada chegando pelo sudoeste;
        // o comando no nordeste (a porta para o sul) e o depósito no noroeste (aberto nas pontas)
        static Item[] Setor5()
        {
            var l = new List<Item>();
            int comando = Por(l, Coisa.Comando, P(44f, 44f), 0f);
            int deposito = Por(l, Coisa.Deposito, P(-44f, 44f), 0f);
            Por(l, Coisa.PilhaDeMunicao, P(7f, -3.8f), 0f, deposito, 8);
            Por(l, Coisa.PilhaDeMunicao, P(10f, -3.8f), 5f, deposito, 6);
            Por(l, Coisa.PilhaDeMunicao, P(-10f, -3.8f), 0f, deposito, 8);
            Por(l, Coisa.CaixaArrombada, P(-3f, -4f), 30f, deposito);
            Por(l, Coisa.CaixaDeMunicao, P(1f, 3.8f), -15f, deposito);
            Por(l, Coisa.CaixaArrombada, P(4.5f, 4.2f), 70f, deposito);
            Por(l, Coisa.Pastas, P(-8.6f, -0.6f, PisoDe(Coisa.Comando)), 10f, comando);
            Por(l, Coisa.Pastas, P(-5.2f, 3.6f, PisoDe(Coisa.Comando)), 75f, comando);
            Por(l, Coisa.Placa, P(-10f, -45f), 45f);
            // as caixas (1014): 3 caixotes de armas e um caixote no depósito; 2 baús no salão do comando (fora da sala)
            Por(l, Coisa.CaixoteDeArmas, P(-9f, 4.6f), 0f, deposito);
            Por(l, Coisa.CaixoteDeArmas, P(-6.8f, 4.6f), 0f, deposito);
            Por(l, Coisa.CaixoteDeArmas, P(-4.6f, 4.6f), 0f, deposito);
            Por(l, Coisa.Caixote, P(9f, 4.6f), 0f, deposito);
            Por(l, Coisa.Bau, P(-5.5f, 5.1f, PisoDe(Coisa.Comando)), 0f, comando);
            Por(l, Coisa.Bau, P(0.5f, 5.1f, PisoDe(Coisa.Comando)), 0f, comando);
            return l.ToArray();
        }

        /// <summary>O ponto de chegada do F1 (a ação 175) no setor n: um lugar livre perto do centro (o do S5 fora da provisória).</summary>
        public static Vector2 Chegada(int n) => n switch
        {
            2 => new Vector2(20f, -5f),
            5 => new Vector2(30f, 22f),
            _ => Vector2.zero,
        };

        /// <summary>O índice do comando e do hangar e do helicóptero (para o rádio, a silhueta e os poleiros dos urubus).</summary>
        public static int IndiceDe(int n, Coisa c)
        {
            var itens = Itens(n);
            for (int i = 0; i < itens.Count; i++)
                if (itens[i].Coisa == c) return i;
            return -1;
        }

        // ------------------------------------------------------------------ os quadros

        /// <summary>O giro em volta do y (graus; o mesmo do Quaternion.Euler(0, g, 0)), sem o Quaternion (que é nativo).</summary>
        public static Matrix4x4 GiroY(float graus)
        {
            float a = graus * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m00 = c; m.m02 = s; m.m20 = -s; m.m22 = c;
            return m;
        }

        /// <summary>O giro em volta do z (graus).</summary>
        public static Matrix4x4 GiroZ(float graus)
        {
            float a = graus * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var m = Matrix4x4.identity;
            m.m00 = c; m.m01 = -s; m.m10 = s; m.m11 = c;
            return m;
        }

        /// <summary>O quadro de um ponto com o giro em volta do y.</summary>
        public static Matrix4x4 Em(Vector3 p, float giroY) => Matrix4x4.Translate(p) * GiroY(giroY);

        /// <summary>O giro (graus, em volta do y) do quadro: para onde o +z dele aponta.</summary>
        public static float GiroDe(Matrix4x4 M)
        {
            var f = M.MultiplyVector(Vector3.forward);
            return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// O quadro de cada coisa do setor n no quadro da peça (o centro do setor; o y a partir da base da peça). 'altura'(u, v):
        /// a altura do chão sobre a base da peça (null: plano). A coisa grande fica na média do chão do meio e dos 4 cantos.
        /// </summary>
        public static Matrix4x4[] Quadros(int n, Func<Vector2, float> altura)
        {
            var itens = Itens(n);
            var q = new Matrix4x4[itens.Count];
            for (int i = 0; i < itens.Count; i++)
            {
                var it = itens[i];
                if (it.Pai >= 0)
                {
                    q[i] = q[it.Pai] * Em(it.Lugar, it.Giro);
                    continue;
                }
                var uv = new Vector2(it.Lugar.x, it.Lugar.z);
                float y = 0f;
                if (altura != null)
                {
                    var meia = MeiaDe(it.Coisa);
                    if (meia.x > 0f)
                    {
                        var G = GiroY(it.Giro);
                        float soma = altura(uv);
                        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                        {
                            var c = G.MultiplyPoint3x4(new Vector3(sx * meia.x, 0f, sz * meia.y));
                            soma += altura(uv + new Vector2(c.x, c.z));
                        }
                        y = soma / 5f;
                    }
                    else y = altura(uv);
                }
                q[i] = Em(new Vector3(uv.x, y + it.Lugar.y, uv.y), it.Giro);
            }
            return q;
        }

        // ------------------------------------------------------------------ o desenho

        /// <summary>
        /// Desenha a parte do setor n (o casco, o miúdo ou o "CLEAR") no quadro da peça, com as caixas de colisão em 'col' (pode ser
        /// null). 'quadros': os do <see cref="Quadros"/> com o mesmo chão. 'saidas' (pode ser null): os abrigos e a porta, só no
        /// casco. Devolve os triângulos.
        /// </summary>
        public static int Fazer(int n, ParteDoSetor parte, MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col,
                                Matrix4x4[] quadros, Func<Vector2, float> altura, Saidas saidas, System.Random r)
        {
            int t0 = vis.Triangulos;
            r ??= new System.Random(1);
            saidas?.Limpar();
            altura ??= _ => 0f;
            var itens = Itens(n);
            for (int i = 0; i < itens.Count; i++)
            {
                var it = itens[i];
                var M = quadros[i];
                if (parte == ParteDoSetor.Clear)
                {
                    if (it.Coisa == Coisa.Placa)
                        KitDoForte.Clear(vis, M * Matrix4x4.Translate(KitDoForte.ClearNaPlaca) * GiroZ(KitDoForte.GiroDoClearNaPlaca), r);
                    continue;
                }
                if (it.NoCasco != (parte == ParteDoSetor.Casco)) continue;
                Rect abrigo = default;
                bool temAbrigo = false;
                switch (it.Coisa)
                {
                    case Coisa.BarracaMedica: KitDoForte.BarracaMedica(vis, col, M, out abrigo, r); temAbrigo = true; break;
                    case Coisa.Faixa: KitDoForte.Faixa(vis, col, M, "EVACUATION CENTER", r); break;
                    case Coisa.BarracaoCasco: KitDoForte.BarracaoCasco(vis, col, M, out abrigo, r); temAbrigo = true; break;
                    case Coisa.Hangar: KitDoForte.Hangar(vis, col, M, out abrigo, r); temAbrigo = true; break;
                    case Coisa.Aviao: KitDoForte.AviaoPartido(vis, col, M, out abrigo, r); temAbrigo = true; break;
                    case Coisa.Galpao: KitDoForte.GalpaoDeManutencao(vis, col, M, out abrigo, r); temAbrigo = true; break;
                    case Coisa.Helicoptero: KitDoForte.Helicoptero(vis, col, M, r); break;
                    case Coisa.Tanque: KitDoForte.TanqueQueimado(vis, col, M, r); break;
                    case Coisa.Comando:
                    {
                        KitDoForte.PredioDoComando(vis, col, M, out var porta, out _, out var sala, out abrigo, r);
                        temAbrigo = true;
                        if (saidas != null)
                        {
                            saidas.TemPorta = true;
                            saidas.PortaLugar = M.MultiplyPoint3x4(new Vector3(porta.Meio.x, porta.Meio.y - porta.Tamanho.y * 0.5f, porta.Meio.z));
                            saidas.PortaGiro = GiroDe(M) + porta.Giro;
                            saidas.PortaTamanho = porta.Tamanho;
                            saidas.TemSala = true;
                            saidas.Sala = AbrigoDe(M, sala, PisoDe(it.Coisa), AlturaDoAbrigo(it.Coisa));
                        }
                        break;
                    }
                    case Coisa.Deposito: KitDoForte.Deposito(vis, col, M, out abrigo, r); temAbrigo = true; break;
                    case Coisa.Maca: KitDoForte.Maca(vis, col, M, r); break;
                    case Coisa.SacoDeCorpo: KitDoForte.SacoDeCorpo(vis, M * GiroY(Entre(r, -8f, 8f)), r); break;
                    case Coisa.Cadeira: Cadeira(vis, col, M * GiroY(Entre(r, -12f, 12f)), r); break;
                    case Coisa.Gerador: Gerador(vis, col, M); break;
                    case Coisa.Placa: KitDoForte.PlacaDoSetor(vis, col, M, n, r); break;
                    case Coisa.BarracaoMiolo: KitDoForte.BarracaoMiolo(vis, col, M, r); break;
                    case Coisa.Varal: KitDaCidadeDoCla.Varal(vis, col, M, r); break;
                    case Coisa.Pista: Pista(vis, it, altura, r); break;
                    case Coisa.Carrinho: Carrinho(vis, col, M, r); break;
                    case Coisa.Tambor: Tambor(vis, col, M, r); break;
                    case Coisa.Heliponto: Heliponto(vis, it, altura); break;
                    case Coisa.SacosDeAreia: KitDoForte.SacosDeAreia(vis, col, M, Mathf.Max(1, it.N), r); break;
                    case Coisa.PilhaDeMunicao: KitDoForte.PilhaDeMunicao(vis, col, M, Mathf.Max(1, it.N), r); break;
                    case Coisa.CaixaDeMunicao: KitDoForte.CaixaDeMunicao(vis, col, M, r, false); break;
                    case Coisa.CaixaArrombada: KitDoForte.CaixaDeMunicao(vis, col, M, r, true); break;
                    case Coisa.Pastas: Pastas(vis, M, r); break;
                    case Coisa.Bau: KitDaFazenda.Bau(vis, col, M, r); break;
                    case Coisa.Caixote: KitDaFazenda.Caixote(vis, col, M, r); break;
                    case Coisa.CaixoteDeArmas: break;   // (o desenho e a caixa dele são do F10b, no CaixasDasPecas: o projeto 8.5)
                }
                if (temAbrigo && saidas != null) saidas.Abrigos.Add(AbrigoDe(M, abrigo, PisoDe(it.Coisa), AlturaDoAbrigo(it.Coisa)));
            }
            return vis.Triangulos - t0;
        }

        static Abrigo AbrigoDe(Matrix4x4 M, Rect r, float piso, float alto) => new Abrigo
        {
            Meio = M.MultiplyPoint3x4(new Vector3(r.center.x, piso, r.center.y)),
            Meia = r.size * 0.5f,
            Giro = GiroDe(M),
            Altura = alto,
        };

        /// <summary>
        /// As caixas do setor n (os baús, os caixotes e os caixotes de armas), no quadro da peça: para o PecaDoLugar.Caixas do
        /// miúdo. A unidade é a do setor (1011; no S5, 1014). 20 nos 5 setores.
        /// </summary>
        public static List<PontoDeCaixa> Caixas(int n, Matrix4x4[] quadros)
        {
            var itens = Itens(n);
            int unidade = DesenhoDoLote3.Setor(n).Unidade;
            var lista = new List<PontoDeCaixa>();
            for (int i = 0; i < itens.Count; i++)
            {
                byte forma;
                switch (itens[i].Coisa)
                {
                    case Coisa.Bau: forma = 0; break;
                    case Coisa.Caixote: forma = 1; break;
                    case Coisa.CaixoteDeArmas: forma = 2; break;
                    default: continue;
                }
                lista.Add(new PontoDeCaixa { Lugar = quadros[i].MultiplyPoint3x4(Vector3.zero), Giro = GiroDe(quadros[i]), Forma = forma, Unidade = unidade });
            }
            return lista;
        }

        // ------------------------------------------------------------------ as vagas (o F10b)

        static readonly object _trava = new object();
        static readonly Dictionary<int, List<Vector2>> _pontos = new Dictionary<int, List<Vector2>>();
        static readonly Dictionary<int, List<(Vector2, float)>> _trabalho = new Dictionary<int, List<(Vector2, float)>>();

        /// <summary>
        /// Os pontos das vagas do setor n (o projeto 8.1), no quadro do par do setor (o noPar: o mapa menos o centro do setor, que
        /// tem o giro 0). De noite (<paramref name="noite"/>): a grade de 12 m dentro da caixa do setor, sem os pontos a menos de
        /// 3 m de uma caixa de colisão das peças (o casco e o miúdo; só as que atrapalham quem anda, de 0,3 a 1,8 m do chão) e
        /// sem os de dentro dos abrigos. De dia: a grade de 2,5 m dentro do abrigo de cada casco, sem os pontos a menos de 0,5 m
        /// de uma caixa e sem a sala trancada. No S5, o F10b ainda tira os pontos a menos de 25 m da cerca da provisória (a
        /// planta dela só existe na cena). Feitos uma vez por setor (o kit desenhado no chão plano: uns ms na primeira chamada),
        /// guardados; qualquer thread. A lista é a mesma sempre: só ler.
        /// </summary>
        public static IReadOnlyList<Vector2> PontosDoSetor(int n, bool noite)
        {
            n = Mathf.Clamp(n, 1, DesenhoDoLote3.QuantosSetores);
            int chave = n * 2 + (noite ? 1 : 0);
            lock (_trava)
            {
                if (_pontos.TryGetValue(chave, out var feitos)) return feitos;
                FazerOsPontos(n);
                return _pontos[chave];
            }
        }

        /// <summary>
        /// Os pontos do "Trabalho" de noite (as vagas 20–23: o projeto 8.1), no mesmo quadro do <see cref="PontosDoSetor"/>, com o
        /// giro (graus, para onde a pessoa olha): ao lado das macas no S1 e dos beliches no S2; vazio nos outros (lá, o pátio).
        /// </summary>
        public static IReadOnlyList<(Vector2 noPar, float giroNoPar)> PontosDeTrabalho(int n)
        {
            n = Mathf.Clamp(n, 1, DesenhoDoLote3.QuantosSetores);
            lock (_trava)
            {
                if (_trabalho.TryGetValue(n, out var feitos)) return feitos;
                var lista = new List<(Vector2, float)>();
                var itens = Itens(n);
                var q = Quadros(n, null);
                for (int i = 0; i < itens.Count; i++)
                {
                    var it = itens[i];
                    if (it.Coisa == Coisa.Maca)
                    {
                        // do lado de dentro da barraca (a maca encostada à esquerda: o ponto à direita dela) ou à direita, na frente
                        float lado = it.Pai >= 0 && it.Lugar.x > 0f ? -0.75f : 0.75f;
                        var p = q[i].MultiplyPoint3x4(new Vector3(lado, 0f, 0f));
                        var olhar = q[i].MultiplyPoint3x4(Vector3.zero) - p;
                        lista.Add((new Vector2(p.x, p.z), Mathf.Atan2(olhar.x, olhar.z) * Mathf.Rad2Deg));
                    }
                    else if (it.Coisa == Coisa.BarracaoMiolo)
                    {
                        // no corredor do meio, na frente de cada beliche (os 6 de cada lado, em x = ±2,5, ±7,5, ±12,5)
                        foreach (float x in new[] { -12.5f, -7.5f, -2.5f, 2.5f, 7.5f, 12.5f })
                            foreach (float z in new[] { -1.6f, 1.6f })
                            {
                                var p = q[i].MultiplyPoint3x4(new Vector3(x, 0f, z));
                                var olhar = q[i].MultiplyPoint3x4(new Vector3(x, 0f, z * 2f)) - p;
                                lista.Add((new Vector2(p.x, p.z), Mathf.Atan2(olhar.x, olhar.z) * Mathf.Rad2Deg));
                            }
                    }
                }
                _trabalho[n] = lista;
                return lista;
            }
        }

        // as duas listas do setor n, pelo kit desenhado no chão plano (chamado com a trava)
        static void FazerOsPontos(int n)
        {
            var q = Quadros(n, null);
            var col = new List<(Vector3 meio, Vector3 tam, float giro)>();
            var saidas = new Saidas();
            var vis = MalhaDeObra.Emprestar(TamanhoDaMalha.Pequena);
            try
            {
                Fazer(n, ParteDoSetor.Casco, vis, col, q, null, saidas, new System.Random(1));
                Fazer(n, ParteDoSetor.Miudo, vis, col, q, null, null, new System.Random(1));
            }
            finally { MalhaDeObra.Devolver(vis); }
            // as caixas que atrapalham quem anda (o piso, a laje e o teto não)
            var obstaculos = new List<(Vector3 meio, Vector3 tam, float giro)>();
            foreach (var c in col)
                if (c.meio.y - c.tam.y * 0.5f < ObstaculoAte && c.meio.y + c.tam.y * 0.5f > ObstaculoDe) obstaculos.Add(c);
            var s = DesenhoDoLote3.Setor(n);
            // de noite: a grade de 12 m na caixa do setor
            var noite = new List<Vector2>();
            for (float u = -s.Meia.x + GradeDaNoite * 0.5f; u <= s.Meia.x - GradeDaNoite * 0.5f + 0.01f; u += GradeDaNoite)
                for (float v = -s.Meia.y + GradeDaNoite * 0.5f; v <= s.Meia.y - GradeDaNoite * 0.5f + 0.01f; v += GradeDaNoite)
                {
                    var p = new Vector2(u, v);
                    bool fora = true;
                    foreach (var a in saidas.Abrigos)
                        if (NoAbrigo(a, p, 1f)) { fora = false; break; }
                    if (!fora || PertoDeUmaCaixa(obstaculos, p, LongeDasCaixasDeNoite)) continue;
                    noite.Add(p);
                }
            // de dia: a grade de 2,5 m em cada abrigo
            var dia = new List<Vector2>();
            foreach (var a in saidas.Abrigos)
            {
                int nx = Mathf.Max(1, Mathf.FloorToInt((2f * a.Meia.x - 1f) / GradeDoDia) + 1);
                int nz = Mathf.Max(1, Mathf.FloorToInt((2f * a.Meia.y - 1f) / GradeDoDia) + 1);
                var G = Em(a.Meio, a.Giro);
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        float x = (i - (nx - 1) * 0.5f) * GradeDoDia, z = (j - (nz - 1) * 0.5f) * GradeDoDia;
                        var w = G.MultiplyPoint3x4(new Vector3(x, 0f, z));
                        var p = new Vector2(w.x, w.z);
                        if (saidas.TemSala && NoAbrigo(saidas.Sala, p, 0.3f)) continue;
                        if (PertoDeUmaCaixa(obstaculos, p, LongeDasCaixasDeDia)) continue;
                        dia.Add(p);
                    }
            }
            // poucos pontos de dia (o S1: 4 barracas de 6 × 10 m com as macas): a mesma grade de 2,5 m deslocada de meio passo
            // (1,25 m) entra também, até dar as vagas do dia (as que não são Corredores: 26 nos setores 1–4, 16 no S5)
            if (dia.Count < VagasDeDia(n))
                foreach (var a in saidas.Abrigos)
                {
                    int nx = Mathf.Max(0, Mathf.FloorToInt((2f * a.Meia.x - 1f - GradeDoDia) / GradeDoDia) + 1);
                    int nz = Mathf.Max(0, Mathf.FloorToInt((2f * a.Meia.y - 1f - GradeDoDia) / GradeDoDia) + 1);
                    var G = Em(a.Meio, a.Giro);
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                        {
                            float x = (i - (nx - 1) * 0.5f) * GradeDoDia, z = (j - (nz - 1) * 0.5f) * GradeDoDia;
                            var w = G.MultiplyPoint3x4(new Vector3(x, 0f, z));
                            var p = new Vector2(w.x, w.z);
                            if (saidas.TemSala && NoAbrigo(saidas.Sala, p, 0.3f)) continue;
                            if (PertoDeUmaCaixa(obstaculos, p, LongeDasCaixasDeDia)) continue;
                            bool perto = false;
                            foreach (var ja in dia) if ((ja - p).sqrMagnitude < 1f) { perto = true; break; }
                            if (!perto) dia.Add(p);
                        }
                }
            _pontos[n * 2 + 1] = noite;
            _pontos[n * 2] = dia;
        }

        /// <summary>As vagas do plano de dia do setor (sem os Corredores 24–27, a seção 8.1): 26 nos setores 1–4, 16 no S5.</summary>
        public static int VagasDeDia(int n) => n == 5 ? 16 : 26;

        /// <summary>O ponto (no quadro da peça, u e v) está no abrigo (com a folga).</summary>
        public static bool NoAbrigo(Abrigo a, Vector2 p, float folga)
        {
            float g = -a.Giro * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g);
            float dx = p.x - a.Meio.x, dz = p.y - a.Meio.z;
            // (o giro inverso: o x local = c·dx + s·dz com o giro -g no sentido do Quaternion.Euler)
            float lx = c * dx + s * dz, lz = -s * dx + c * dz;
            return Mathf.Abs(lx) <= a.Meia.x + folga && Mathf.Abs(lz) <= a.Meia.y + folga;
        }

        /// <summary>A distância (no plano) do ponto até a caixa girada (0 dentro).</summary>
        public static float DistanciaDaCaixa((Vector3 meio, Vector3 tam, float giro) c, Vector2 p)
        {
            float g = -c.giro * Mathf.Deg2Rad, co = Mathf.Cos(g), si = Mathf.Sin(g);
            float dx = p.x - c.meio.x, dz = p.y - c.meio.z;
            float lx = co * dx + si * dz, lz = -si * dx + co * dz;
            float ox = Mathf.Max(0f, Mathf.Abs(lx) - c.tam.x * 0.5f), oz = Mathf.Max(0f, Mathf.Abs(lz) - c.tam.z * 0.5f);
            return Mathf.Sqrt(ox * ox + oz * oz);
        }

        static bool PertoDeUmaCaixa(List<(Vector3 meio, Vector3 tam, float giro)> caixas, Vector2 p, float ate)
        {
            foreach (var c in caixas)
                if (DistanciaDaCaixa(c, p) < ate) return true;
            return false;
        }

        // ------------------------------------------------------------------ as coisas pequenas (fora do kit)

        static float Entre(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        static void Colide(List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, Vector3 meio, Vector3 tam)
        {
            if (col == null) return;
            col.Add((M.MultiplyPoint3x4(meio), tam, Mathf.Repeat(GiroDe(M) + 180f, 360f) - 180f));
        }

        static void Bloco(MalhaDeObra vis, Matrix4x4 M, Vector3 meio, Vector3 tam, Cor cor) => vis.Caixa(M * Matrix4x4.Translate(meio), tam, cor);

        // a cadeira dobrável de metal (o assento e o encosto de plástico verde), a frente em -z; uma caixa
        static void Cadeira(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r)
        {
            Bloco(vis, M, new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.035f, 0.42f), "PlasticoVerde");
            Bloco(vis, M, new Vector3(0f, 0.7f, 0.2f), new Vector3(0.44f, 0.36f, 0.035f), "PlasticoVerde");
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                Bloco(vis, M, new Vector3(x, 0.22f, -0.17f), new Vector3(0.025f, 0.45f, 0.025f), "Metal");
                Bloco(vis, M, new Vector3(x, 0.44f, 0.2f), new Vector3(0.025f, 0.88f, 0.025f), "Metal");
            }
            Colide(col, M, new Vector3(0f, 0.44f, 0f), new Vector3(0.48f, 0.88f, 0.46f));
        }

        // o gerador sobre rodas (o corpo verde, o painel, o tanque, o escapamento enferrujado); uma caixa
        static void Gerador(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M)
        {
            Bloco(vis, M, new Vector3(0f, 0.62f, 0f), new Vector3(1.4f, 0.7f, 0.75f), "CarroVerde");
            Bloco(vis, M, new Vector3(0f, 1.02f, 0f), new Vector3(1.2f, 0.1f, 0.6f), "Metal");
            Bloco(vis, M, new Vector3(-0.71f, 0.7f, 0f), new Vector3(0.03f, 0.35f, 0.45f), "Poste");
            Bloco(vis, M, new Vector3(0.5f, 1.2f, 0.18f), new Vector3(0.06f, 0.3f, 0.06f), "Ferrugem");
            foreach (float x in new[] { -0.45f, 0.45f })
                foreach (float z in new[] { -0.42f, 0.42f })
                    vis.Cilindro(M * Matrix4x4.Translate(new Vector3(x, 0.14f, z)) * GiroZ(90f) * Matrix4x4.Translate(new Vector3(0f, -0.05f, 0f)), 0.14f, 0.14f, 0.1f, 8, "Pneu", true);
            Colide(col, M, new Vector3(0f, 0.55f, 0f), new Vector3(1.45f, 1.1f, 0.95f));
        }

        // o tambor de 200 l (verde, enferrujado ou azul), em pé; uma caixa
        static void Tambor(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r)
        {
            int k = r.Next(3);
            vis.Cilindro(M, 0.29f, 0.29f, 0.88f, 8, k == 0 ? "CarroVerde" : k == 1 ? "Ferrugem" : "PlasticoAzul", true);
            vis.Cilindro(M * Matrix4x4.Translate(new Vector3(0f, 0.3f, 0f)), 0.3f, 0.3f, 0.04f, 8, "FerrugemEscura", false);
            Colide(col, M, new Vector3(0f, 0.44f, 0f), new Vector3(0.6f, 0.88f, 0.6f));
        }

        // o carrinho de bagagem da pista (o estrado, as 4 rodas, o cabo); uma caixa
        static void Carrinho(MalhaDeObra vis, List<(Vector3 meio, Vector3 tam, float giro)> col, Matrix4x4 M, System.Random r)
        {
            Bloco(vis, M, new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 0.08f, 3f), "Metal");
            foreach (float x in new[] { -0.72f, 0.72f })
            {
                Bloco(vis, M, new Vector3(x, 0.62f, 0f), new Vector3(0.05f, 0.2f, 3f), "PlacaAmarela");
                foreach (float z in new[] { -1.1f, 1.1f })
                    vis.Cilindro(M * Matrix4x4.Translate(new Vector3(x, 0.22f, z)) * GiroZ(90f) * Matrix4x4.Translate(new Vector3(0f, -0.06f, 0f)), 0.22f, 0.22f, 0.12f, 8, "Pneu", true);
            }
            Bloco(vis, M, new Vector3(0f, 0.5f, -1.75f), new Vector3(0.06f, 0.06f, 0.6f), "Metal");
            if (r.Next(2) == 0) Bloco(vis, M, new Vector3(0.2f, 0.75f, 0.6f), new Vector3(0.6f, 0.42f, 0.8f), "Papelao");
            Colide(col, M, new Vector3(0f, 0.4f, 0f), new Vector3(1.6f, 0.8f, 3.2f));
        }

        // as pastas e os papéis largados no chão (sem caixa)
        static void Pastas(MalhaDeObra vis, Matrix4x4 M, System.Random r)
        {
            for (int k = 0; k < 4; k++)
            {
                var L = M * Em(new Vector3(Entre(r, -0.5f, 0.5f), 0.012f + 0.02f * k, Entre(r, -0.4f, 0.4f)), Entre(r, -40f, 40f));
                Bloco(vis, L, Vector3.zero, new Vector3(0.32f, 0.02f, 0.24f), k % 2 == 0 ? "Papelao" : "PlacaBranca");
            }
        }

        // um quadrilátero no chão (os cantos em u, v no quadro da peça), cada canto na altura do chão + 'acima'
        static void NoChao(MalhaDeObra vis, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Func<Vector2, float> altura, float acima, Cor cor)
        {
            vis.Face(new[]
            {
                new Vector3(a.x, altura(a) + acima, a.y), new Vector3(b.x, altura(b) + acima, b.y),
                new Vector3(c.x, altura(c) + acima, c.y), new Vector3(d.x, altura(d) + acima, d.y),
            }, Vector3.up, cor);
        }

        // um retângulo no chão em células de até 'passo' m (o meio e o giro no quadro da peça, a meia no quadro dele)
        static void Tapete(MalhaDeObra vis, Vector2 meio, float giro, Vector2 meia, float passo, Func<Vector2, float> altura, float acima, Cor cor)
        {
            float g = giro * Mathf.Deg2Rad;
            var eu = new Vector2(Mathf.Cos(g), -Mathf.Sin(g));
            var ev = new Vector2(Mathf.Sin(g), Mathf.Cos(g));
            int nu = Mathf.Max(1, Mathf.CeilToInt(2f * meia.x / passo)), nv = Mathf.Max(1, Mathf.CeilToInt(2f * meia.y / passo));
            Vector2 Ponto(int i, int j) => meio + eu * Mathf.Lerp(-meia.x, meia.x, i / (float)nu) + ev * Mathf.Lerp(-meia.y, meia.y, j / (float)nv);
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                    NoChao(vis, Ponto(i, j), Ponto(i + 1, j), Ponto(i + 1, j + 1), Ponto(i, j + 1), altura, acima, cor);
        }

        // a pista: o asfalto de 180 × 30 m seguindo o chão (6 m por célula), os remendos das rachaduras, a faixa do meio
        // tracejada, as linhas brancas das beiras e as listras das cabeceiras. Sem colisão (é chão). ~600 triângulos
        static void Pista(MalhaDeObra vis, Item it, Func<Vector2, float> altura, System.Random r)
        {
            var meio = new Vector2(it.Lugar.x, it.Lugar.z);
            var meia = MeiaDaPista;
            Tapete(vis, meio, it.Giro, meia, 6f, altura, 0.06f, "Asfalto");
            float g = it.Giro * Mathf.Deg2Rad;
            var eu = new Vector2(Mathf.Cos(g), -Mathf.Sin(g));
            var ev = new Vector2(Mathf.Sin(g), Mathf.Cos(g));
            for (int k = 0; k < 26; k++)
            {
                var c = meio + eu * Entre(r, -meia.x + 3f, meia.x - 3f) + ev * Entre(r, -meia.y + 2f, meia.y - 2f);
                Tapete(vis, c, it.Giro + Entre(r, -60f, 60f), new Vector2(Entre(r, 0.6f, 2.2f), Entre(r, 0.12f, 0.5f)), 9f, altura, 0.08f, "AsfaltoRemendo");
            }
            for (float x = -meia.x + 12f; x <= meia.x - 12f; x += 12f)
                Tapete(vis, meio + eu * x, it.Giro, new Vector2(3f, 0.25f), 3f, altura, 0.09f, "Faixa");
            foreach (float s in new[] { -1f, 1f })
                Tapete(vis, meio + ev * (s * (meia.y - 0.8f)), it.Giro, new Vector2(meia.x - 1f, 0.25f), 6f, altura, 0.09f, "ListraBranca");
            foreach (float s in new[] { -1f, 1f })
                for (int k = 0; k < 6; k++)
                    Tapete(vis, meio + eu * (s * (meia.x - 6f)) + ev * (-meia.y + 4f + k * ((2f * meia.y - 8f) / 5f)), it.Giro, new Vector2(4f, 0.6f), 4f, altura, 0.09f, "ListraBranca");
        }

        // o heliponto: a laje de concreto de 20 × 20 m seguindo o chão, o anel e o H brancos. Sem colisão (é chão)
        static void Heliponto(MalhaDeObra vis, Item it, Func<Vector2, float> altura)
        {
            var meio = new Vector2(it.Lugar.x, it.Lugar.z);
            Tapete(vis, meio, it.Giro, new Vector2(10f, 10f), 5f, altura, 0.06f, "Concreto");
            const int lados = 20;
            for (int k = 0; k < lados; k++)
            {
                float a0 = k * Mathf.PI * 2f / lados, a1 = (k + 1) * Mathf.PI * 2f / lados;
                Vector2 Em2(float a, float raio) => meio + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * raio;
                NoChao(vis, Em2(a0, 7.5f), Em2(a1, 7.5f), Em2(a1, 8.1f), Em2(a0, 8.1f), altura, 0.08f, "PlacaBranca");
            }
            float g = it.Giro * Mathf.Deg2Rad;
            var eu = new Vector2(Mathf.Cos(g), -Mathf.Sin(g));
            Tapete(vis, meio - eu * 1.6f, it.Giro, new Vector2(0.45f, 2.8f), 3f, altura, 0.08f, "PlacaBranca");
            Tapete(vis, meio + eu * 1.6f, it.Giro, new Vector2(0.45f, 2.8f), 3f, altura, 0.08f, "PlacaBranca");
            Tapete(vis, meio, it.Giro, new Vector2(1.2f, 0.4f), 3f, altura, 0.08f, "PlacaBranca");
        }
    }
}
