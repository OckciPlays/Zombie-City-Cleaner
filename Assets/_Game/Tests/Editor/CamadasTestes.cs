using NUnit.Framework;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Testes
{
    /// <summary>
    /// As camadas do chão da mata (06/12/2026, Docs/31-A-Vegetacao-Nova.md, a <see cref="CamadasDoChao"/>): a célula montada
    /// é a mesma com a mesma semente e muda com outro sal; nenhuma folha (camada que sobe do chão) fica abaixo do chão mais
    /// o ergue mínimo, nem num chão inclinado (a correção do piscar), e a folha deitada fica na normal; sem a correção, no
    /// plano do chão; a contagem segue a densidade, o fator da qualidade e o mínimo da fonte. Sem cena e sem malhas: a
    /// montagem é pura.
    /// </summary>
    public class CamadasTestes
    {
        // um chão plano inclinado (y = a x + b z), a fonte cheia em tudo
        sealed class ChaoInclinado : IChaoDasCamadas
        {
            public float A, B, Folha = 1f, Aberto = 0.5f;
            public int Semente { get; set; } = 42;
            public Rect Limites => new Rect(-1000f, -1000f, 2000f, 2000f);
            public bool SeguroEmThreads => true;
            public float Grama(float x, float z) => 1f;
            public float Clareira(float x, float z) => Aberto;
            public float Altura(float x, float z) => A * x + B * z;
            public float Folhas(float x, float z) => Folha;
            public Vector3 Normal => new Vector3(-A, 1f, -B).normalized;
            public void AlturaENormal(float x, float z, out float altura, out Vector3 normal)
            {
                altura = Altura(x, z);
                normal = Normal;
            }
        }

        static CamadaRasteira Folhas(int sal = 1, float densidade = 6f) => new CamadaRasteira
        {
            nome = "Folhas",
            pecas = new[] { new PecaRasteira { peso = 1f }, new PecaRasteira { peso = 2f, escala = new Vector2(0.6f, 1.4f) } },
            densidade = densidade,
            fonte = FonteDaCamada.Folhas,
            alcance = 22f,
            deitaNaNormal = 1f,
            ergue = new Vector2(0.012f, 0.024f),
            degrau = 0.004f,
            sal = sal,
        };

        static CamadaRasteira Flores(int sal = 3) => new CamadaRasteira
        {
            nome = "Flores",
            pecas = new[] { new PecaRasteira(), new PecaRasteira() },
            densidade = 1.5f,
            fonte = FonteDaCamada.Clareira,
            manchas = true,
            tamanhoDaMancha = 5f,
            alcance = 35f,
            sal = sal,
        };

        static void Iguais(CamadasDoChao.CelulaMontada a, CamadasDoChao.CelulaMontada b, string onde)
        {
            Assert.AreEqual(a.Listas.Length, b.Listas.Length, onde);
            for (int l = 0; l < a.Listas.Length; l++)
            {
                Assert.AreEqual(a.Listas[l].Count, b.Listas[l].Count, $"{onde}, lugar {l}");
                for (int i = 0; i < a.Listas[l].Count; i++)
                    Assert.AreEqual(a.Listas[l][i], b.Listas[l][i], $"{onde}, lugar {l}, peça {i}");
            }
        }

        [Test]
        public void AMesmaSementeDaAMesmaCelula()
        {
            var chao = new ChaoInclinado { A = 0.1f, B = -0.05f };
            var camadas = new[] { Folhas(), Flores() };
            int total = 0;
            for (int cz = -2; cz <= 2; cz++)
            for (int cx = -2; cx <= 2; cx++)
            {
                var a = CamadasDoChao.MontarCelula(chao, camadas, cx, cz);
                var b = CamadasDoChao.MontarCelula(new ChaoInclinado { A = 0.1f, B = -0.05f }, new[] { Folhas(), Flores() }, cx, cz);
                Iguais(a, b, $"célula ({cx}, {cz})");
                total += a.Total;
            }
            Assert.Greater(total, 0, "nenhuma peça montada");
        }

        [Test]
        public void OutroSalMudaACelula()
        {
            var chao = new ChaoInclinado();
            var a = CamadasDoChao.MontarCelula(chao, new[] { Folhas(sal: 1) }, 3, -4);
            var b = CamadasDoChao.MontarCelula(chao, new[] { Folhas(sal: 2) }, 3, -4);
            Assert.Greater(a.Total, 0);
            Assert.Greater(b.Total, 0);
            int iguais = 0, comparadas = 0;
            for (int l = 0; l < a.Listas.Length; l++)
                for (int i = 0; i < Mathf.Min(a.Listas[l].Count, b.Listas[l].Count); i++)
                {
                    comparadas++;
                    if (a.Listas[l][i].GetColumn(3) == b.Listas[l][i].GetColumn(3)) iguais++;
                }
            Assert.Greater(comparadas, 0);
            Assert.Less(iguais, comparadas / 10 + 1, "o outro sal repetiu as posições");
            // e outra semente do chão também muda
            var c = CamadasDoChao.MontarCelula(new ChaoInclinado { Semente = 7 }, new[] { Folhas(sal: 1) }, 3, -4);
            Assert.AreNotEqual(a.Listas[0].Count > 0 ? a.Listas[0][0] : a.Listas[1][0], c.Listas[0].Count > 0 ? c.Listas[0][0] : c.Listas[1][0]);
        }

        [Test]
        public void AsFolhasNuncaFicamAbaixoDoChao()
        {
            var chao = new ChaoInclinado { A = 0.35f, B = -0.25f };
            var folhas = Folhas();
            var n = chao.Normal;
            int contadas = 0;
            for (int cz = -2; cz <= 1; cz++)
            for (int cx = -1; cx <= 2; cx++)
            {
                var cel = CamadasDoChao.MontarCelula(chao, new[] { folhas }, cx, cz);
                foreach (var lista in cel.Listas)
                    foreach (var m in lista)
                    {
                        Vector3 p = m.GetColumn(3);
                        float chaoAli = chao.Altura(p.x, p.z);
                        Assert.GreaterOrEqual(p.y, chaoAli + folhas.ergue.x - 1e-4f, $"a folha em {p} afundou (chão a {chaoAli})");
                        // a distância ao plano do chão (pela normal): do ergue mínimo ao máximo mais os 3 degraus
                        float distancia = (p.y - chaoAli) * n.y;
                        Assert.GreaterOrEqual(distancia, folhas.ergue.x - 1e-4f, $"a folha em {p} perto demais do plano");
                        Assert.LessOrEqual(distancia, folhas.ergue.y + folhas.degrau * 3f + 1e-4f, $"a folha em {p} subiu demais");
                        // deitada na normal (só a inclinação pequena sorteada)
                        Vector3 cima = ((Vector3)m.GetColumn(1)).normalized;
                        Assert.Greater(Vector3.Dot(cima, n), 0.99f, $"a folha em {p} não deitou na normal");
                        contadas++;
                    }
            }
            Assert.Greater(contadas, 100, "poucas folhas para conferir");
        }

        [Test]
        public void SemACorrecaoAsFolhasFicamNoPlanoDoChao()
        {
            var chao = new ChaoInclinado { A = 0.2f, B = 0.1f };
            var cel = CamadasDoChao.MontarCelula(chao, new[] { Folhas() }, 0, 0, 1f, semCorrecao: true);
            Assert.Greater(cel.Total, 0);
            foreach (var lista in cel.Listas)
                foreach (var m in lista)
                {
                    Vector3 p = m.GetColumn(3);
                    Assert.AreEqual(chao.Altura(p.x, p.z), p.y, 1e-3f, $"a peça em {p} saiu do plano do chão");
                }
        }

        [Test]
        public void AContagemSegueADensidade()
        {
            var chao = new ChaoInclinado();
            // 6 por m² em células de 8 m: 384 por célula com a fonte cheia
            float esperado = 6f * CamadasDoChao.LadoDaCelula * CamadasDoChao.LadoDaCelula;
            int celulas = 0, cheia = 0, metade = 0;
            for (int cz = 0; cz < 4; cz++)
            for (int cx = 0; cx < 4; cx++)
            {
                cheia += CamadasDoChao.MontarCelula(chao, new[] { Folhas() }, cx, cz).Total;
                metade += CamadasDoChao.MontarCelula(chao, new[] { Folhas() }, cx, cz, 0.5f).Total;
                celulas++;
            }
            Assert.AreEqual(esperado, cheia / (float)celulas, esperado * 0.05f, "a densidade cheia");
            Assert.AreEqual(esperado * 0.5f, metade / (float)celulas, esperado * 0.08f, "o fator 0,5 da qualidade");
            // a fonte pela metade: a metade das peças
            var meio = new ChaoInclinado { Folha = 0.5f };
            int pelaFonte = 0;
            for (int cx = 0; cx < 16; cx++) pelaFonte += CamadasDoChao.MontarCelula(meio, new[] { Folhas() }, cx, 7).Total;
            Assert.AreEqual(esperado * 0.5f, pelaFonte / 16f, esperado * 0.08f, "a fonte pela metade");
            // a fonte abaixo do mínimo: nada
            var rala = Folhas();
            rala.minimo = 0.6f;
            Assert.AreEqual(0, CamadasDoChao.MontarCelula(meio, new[] { rala }, 1, 1).Total, "o mínimo da fonte");
            // as manchas: só uma parte do chão
            var aberto = new ChaoInclinado { Aberto = 1f };
            int flores = 0;
            for (int cx = 0; cx < 16; cx++) flores += CamadasDoChao.MontarCelula(aberto, new[] { Flores() }, cx, 2).Total;
            float semManchas = 1.5f * CamadasDoChao.LadoDaCelula * CamadasDoChao.LadoDaCelula * 16f;
            Assert.Greater(flores, semManchas * 0.05f, "as manchas apagaram as flores");
            Assert.Less(flores, semManchas * 0.8f, "as manchas não agruparam as flores");
        }

        [Test]
        public void ABaixaEUmaParteDaAlta()
        {
            // a densidade menor só tira peças: cada peça da metade está na cheia, no mesmo lugar
            var chao = new ChaoInclinado();
            var cheia = CamadasDoChao.MontarCelula(chao, new[] { FolhasSemDegrau() }, 2, 2);
            var metade = CamadasDoChao.MontarCelula(chao, new[] { FolhasSemDegrau() }, 2, 2, 0.5f);
            for (int l = 0; l < metade.Listas.Length; l++)
                foreach (var m in metade.Listas[l])
                {
                    bool achou = false;
                    foreach (var o in cheia.Listas[l])
                        if (o == m) { achou = true; break; }
                    Assert.IsTrue(achou, $"a peça {m.GetColumn(3)} da densidade menor não está na cheia");
                }
        }

        // o degrau segue a ordem das postas, que muda quando a densidade tira peças: sem ele, a mesma matriz
        static CamadaRasteira FolhasSemDegrau()
        {
            var c = Folhas();
            c.degrau = 0f;
            return c;
        }
    }
}
