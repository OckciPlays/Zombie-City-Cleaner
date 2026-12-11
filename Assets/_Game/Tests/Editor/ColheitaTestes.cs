using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.Testes
{
    /// <summary>
    /// A chave da colheita (06/12/2026, Docs/31-A-Vegetacao-Nova.md: <see cref="ChaveDaColheita"/>), sem o Play: a mesma para
    /// pontos a menos de 0,12 m do mesmo ponto da grade (e com qualquer altura), outra a 0,25 m, sempre a mesma para o mesmo
    /// ponto, sem colisão numa grade de teste (perto da casa do teste do E e no canto nordeste do Lakewood, onde o x do mapa
    /// passa de 32.767 passos) e a ida e volta pela <see cref="ChaveDaColheita.PosicaoDe"/>.
    /// </summary>
    public class ColheitaTestes
    {
        // os pontos da grade (de 0,25 em 0,25 m, no espaço do mapa), no mundo: perto da origem do mundo (a cena do teste do E),
        // no canto sudoeste do mapa e no canto nordeste (x e z do mapa acima de 32.767 passos)
        static IEnumerable<Vector3> PontosDaGrade()
        {
            foreach (var (mx, mz) in new[] { (6000f, 5000f), (6013.25f, 4987.5f), (0.5f, 0.25f), (11990f, 9990f), (9000.75f, 8500.25f) })
                yield return OrigemDeLakewood.NoMundo(new Vector3(mx, 0f, mz));
        }

        [Test]
        public void PontosAMenosDe12CentimetrosTemAMesmaChave()
        {
            float[] desvios = { -0.11f, -0.06f, 0f, 0.05f, 0.11f };
            foreach (var p in PontosDaGrade())
            {
                uint k = ChaveDaColheita.De(p);
                foreach (float dx in desvios)
                    foreach (float dz in desvios)
                    {
                        if (dx * dx + dz * dz > 0.12f * 0.12f) continue;
                        var q = p + new Vector3(dx, 0f, dz);
                        Assert.AreEqual(k, ChaveDaColheita.De(q), $"{p} e {q} ({Mathf.Sqrt(dx * dx + dz * dz):0.000} m) deviam ter a mesma chave");
                    }
                // a altura não conta
                Assert.AreEqual(k, ChaveDaColheita.De(p + Vector3.up * 7.3f), $"{p}: a altura mudou a chave");
                Assert.AreEqual(k, ChaveDaColheita.De(p + Vector3.down * 2f), $"{p}: a altura mudou a chave");
            }
        }

        [Test]
        public void PontosA25CentimetrosTemChavesDiferentes()
        {
            foreach (var p in PontosDaGrade())
            {
                uint k = ChaveDaColheita.De(p);
                foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back, new Vector3(1f, 0f, 1f), new Vector3(-1f, 0f, 1f) })
                {
                    var q = p + d * ChaveDaColheita.Passo;
                    Assert.AreNotEqual(k, ChaveDaColheita.De(q), $"{p} e {q} deviam ter chaves diferentes");
                }
            }
        }

        [Test]
        public void AChaveEEstavel()
        {
            foreach (var p in PontosDaGrade())
            {
                uint k = ChaveDaColheita.De(p);
                for (int i = 0; i < 5; i++) Assert.AreEqual(k, ChaveDaColheita.De(new Vector3(p.x, p.y, p.z)));
            }
            // um número fixo: a conta não muda sem querer (o save guarda as chaves). O meio do mapa: x = 24.000 e z = 20.000 passos
            Assert.AreEqual((24000u << 16) | 20000u, ChaveDaColheita.De(Vector3.zero));
        }

        [Test]
        public void SemColisaoNumaGrade()
        {
            foreach (var p in PontosDaGrade())
            {
                var vistas = new Dictionary<uint, Vector3>();
                for (int i = 0; i < 160; i++)
                    for (int j = 0; j < 160; j++)
                    {
                        // os pontos de 0,25 em 0,25 m, com um desvio pequeno (como os pés sorteados perto da grade)
                        var q = p + new Vector3(i * ChaveDaColheita.Passo + 0.03f * Mathf.Sin(i * 1.7f + j), 0f,
                                                j * ChaveDaColheita.Passo - 0.03f * Mathf.Cos(j * 2.3f + i));
                        uint k = ChaveDaColheita.De(q);
                        Assert.IsFalse(vistas.TryGetValue(k, out var antes), $"{q} e {antes} têm a mesma chave {k}");
                        vistas.Add(k, q);
                    }
            }
        }

        [Test]
        public void IdaEVoltaPelaPosicao()
        {
            foreach (var p in PontosDaGrade())
                foreach (var d in new[] { Vector3.zero, new Vector3(0.1f, 3f, -0.1f), new Vector3(1.75f, 0f, 2.5f) })
                {
                    var q = p + d;
                    uint k = ChaveDaColheita.De(q);
                    var volta = ChaveDaColheita.PosicaoDe(k);
                    Assert.LessOrEqual(Mathf.Abs(volta.x - q.x), ChaveDaColheita.Passo * 0.5f + 0.001f, $"{q} voltou {volta}");
                    Assert.LessOrEqual(Mathf.Abs(volta.z - q.z), ChaveDaColheita.Passo * 0.5f + 0.001f, $"{q} voltou {volta}");
                    Assert.AreEqual(k, ChaveDaColheita.De(volta), $"a posição da chave de {q} tem outra chave");
                }
            // o x do mapa acima de 32.767 passos (o bit de cima do uint): volta inteiro
            var longe = OrigemDeLakewood.NoMundo(new Vector3(11990f, 0f, 9990f));
            uint kl = ChaveDaColheita.De(longe);
            Assert.Greater(kl >> 16, 32767u);
            Assert.AreEqual(longe.x, ChaveDaColheita.PosicaoDe(kl).x, 0.001f);
            Assert.AreEqual(longe.z, ChaveDaColheita.PosicaoDe(kl).z, 0.001f);
        }
    }
}
