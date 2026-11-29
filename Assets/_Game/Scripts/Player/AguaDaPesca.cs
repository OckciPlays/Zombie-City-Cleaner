using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Onde a boia caiu e o que morde ali (28/11/2026, a etapa 2 do Docs/25-Os-Peixes.md): a água (o lago raso ou fundo, o rio,
    /// o riacho, abaixo da barragem, a zona contaminada) e o nome dela (a represa, o Pine Ridge Lake, o Pine River, o Lakewood
    /// River, o Lookout Creek, junto da barragem), a hora (o dia, a noite, o amanhecer, o entardecer), o tempo (o sol, o
    /// chuvisco, a chuva, a tempestade, os raios) e o dia do tornado. Tudo num <see cref="AguaDoPeixe"/>, que a ficha do peixe
    /// também usa.
    /// <para>
    /// <b>Como a ficha é lida</b> (<see cref="Combina"/>): os tipos (LagoRaso, LagoFundo, Rio, Riacho, AbaixoDaBarragem,
    /// Contaminada) dizem onde ele vive; os nomes ("Só...") restringem o tipo do mesmo jeito: o SoPineRidge e o SoRepresa, os
    /// lagos; o SoPineRiver e o SoLakewoodRiver, os rios; o SoLookoutCreek, os riachos. Um nome sem o tipo dele já põe aquele
    /// tipo (a carpa: os lagos e o Lakewood River; a truta-dourada: o Lookout Creek e o Pine Ridge Lake). O JuntoDaBarragem é
    /// mais uma condição. Na zona contaminada, só os mutantes.
    /// </para>
    /// No mundo sorteado (sem os rios do Lakewood), toda água é lago, raso ou fundo pela fundura.
    /// </summary>
    public static class AguaDaPesca
    {
        /// <summary>Daqui (m de fundura) para baixo, o lago é fundo.</summary>
        public const float FundoDoLago = 5f;
        /// <summary>
        /// O Pine Ridge Lake é raso (o mais fundo tem 2,3 m, medido no teste de 28/11/2026): a parte funda dele (a da Anciã)
        /// começa aqui, no meio do lago.
        /// </summary>
        public const float FundoDoPineRidge = 1.8f;
        /// <summary>O Lakewood River até esta distância da barragem (m) é o "abaixo da barragem" (a água revolta das comportas).</summary>
        public const float AbaixoDaBarragemAte = 700f;
        /// <summary>A represa até esta distância da barragem (m) é o "junto da barragem" (a parte mais funda).</summary>
        public const float JuntoDaBarragemAte = 600f;
        /// <summary>A água da represa até esta distância da Ilha Central (m) é a zona contaminada.</summary>
        public const float ContaminadaAte = 500f;
        /// <summary>O mais longe da margem do rio (m, fora da água dele) em que a boia ainda conta como no rio.</summary>
        const float FolgaDoRio = 4f;

        const AguaDoPeixe Lagos = AguaDoPeixe.LagoRaso | AguaDoPeixe.LagoFundo;
        const AguaDoPeixe NomesDeLago = AguaDoPeixe.SoPineRidge | AguaDoPeixe.SoRepresa;
        const AguaDoPeixe NomesDeRio = AguaDoPeixe.SoPineRiver | AguaDoPeixe.SoLakewoodRiver;

        /// <summary>A água onde o ponto está (o tipo e o nome).</summary>
        public static AguaDoPeixe Onde(Vector3 ponto)
        {
            var tipoDoLago = Agua.Fundura(ponto) >= FundoDoLago ? AguaDoPeixe.LagoFundo : AguaDoPeixe.LagoRaso;
            var lw = LakewoodNaCena.Instancia;
            var vista = lw != null ? lw.ChaoNoMundo : null;
            if (vista == null || vista.NoMapa == null) return tipoDoLago;
            var chao = vista.NoMapa;
            var mapa = chao.Mapa;
            var p = OrigemDeLakewood.NoMapa(ponto);
            var p2 = new Vector2(p.x, p.z);
            // os rios e os riachos (fora da água dos lagos)
            if (!chao.NoLago(p.x, p.z) && chao.RioMaisPerto(p.x, p.z, FolgaDoRio, out var r) && r.Rio >= 0 && r.Rio < mapa.rios.Count)
            {
                string nome = mapa.rios[r.Rio].nome;
                if (nome == "Pine River") return AguaDoPeixe.Rio | AguaDoPeixe.SoPineRiver;
                if (nome == "Lakewood River")
                {
                    var a = AguaDoPeixe.Rio | AguaDoPeixe.SoLakewoodRiver;
                    if (DaBarragem(mapa, p2) <= AbaixoDaBarragemAte) a |= AguaDoPeixe.AbaixoDaBarragem;
                    return a;
                }
                return AguaDoPeixe.Riacho | (nome == "Lookout Creek" ? AguaDoPeixe.SoLookoutCreek : (AguaDoPeixe)0);
            }
            // os lagos: qual deles
            for (int i = 0; i < mapa.lagos.Count; i++)
            {
                var lago = mapa.lagos[i];
                if (lago == null || lago.contorno == null || lago.contorno.Count < 3 || !Linhas.Dentro(p2, lago.contorno)) continue;
                if (lago.nome == "Pine Ridge Lake")
                    return (Agua.Fundura(ponto) >= FundoDoPineRidge ? AguaDoPeixe.LagoFundo : AguaDoPeixe.LagoRaso) | AguaDoPeixe.SoPineRidge;
                if (lago.nome == "Lakewood Reservoir")
                {
                    if (DaIlhaCentral(mapa, p2) <= ContaminadaAte) return AguaDoPeixe.Contaminada;
                    var a = tipoDoLago | AguaDoPeixe.SoRepresa;
                    if (DaBarragem(mapa, p2) <= JuntoDaBarragemAte) a |= AguaDoPeixe.JuntoDaBarragem;
                    return a;
                }
                return tipoDoLago;
            }
            return tipoDoLago;
        }

        // a distância (m, no mapa) até a crista da barragem
        static float DaBarragem(MapaDeLakewood mapa, Vector2 p)
        {
            var b = mapa.represa;
            if (b == null || b.a == b.b) return float.MaxValue;
            return DoSegmento(p, b.a, b.b);
        }

        // a distância (m, no mapa) até a margem da Ilha Central (0 dentro dela); sem a ilha, até o laboratório menos o raio dele
        static float DaIlhaCentral(MapaDeLakewood mapa, Vector2 p)
        {
            if (mapa.ilhas != null)
                foreach (var ilha in mapa.ilhas)
                {
                    if (ilha == null || ilha.tipo != TipoDeIlha.Central || ilha.contorno == null || ilha.contorno.Count < 3) continue;
                    if (Linhas.Dentro(p, ilha.contorno)) return 0f;
                    float melhor = float.MaxValue;
                    for (int k = 0; k < ilha.contorno.Count; k++)
                        melhor = Mathf.Min(melhor, DoSegmento(p, ilha.contorno[k], ilha.contorno[(k + 1) % ilha.contorno.Count]));
                    return melhor;
                }
            if (mapa.lugares != null)
                foreach (var l in mapa.lugares)
                    if (l != null && l.tipo == TipoDeLugarDoMapa.Laboratorio) return Mathf.Max(0f, Vector2.Distance(p, l.ponto) - l.raio);
            return float.MaxValue;
        }

        static float DoSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>A hora agora: o dia ou a noite, mais o amanhecer (5 h às 8 h) ou o entardecer (17 h às 20 h).</summary>
        public static HoraDoPeixe HoraAgora()
        {
            float h = CicloDoDia.Hora;
            var x = CicloDoDia.Noite > 0.5f ? HoraDoPeixe.Noite : HoraDoPeixe.Dia;
            if (h >= 5f && h < 8f) x |= HoraDoPeixe.Amanhecer;
            else if (h >= 17f && h < 20f) x |= HoraDoPeixe.Entardecer;
            return x;
        }

        /// <summary>O tempo agora (o nível do <see cref="Tempo"/>).</summary>
        public static TempoDoPeixe TempoAgora() => (TempoDoPeixe)(1 << Mathf.Clamp((int)Tempo.Nivel, 0, 4));

        static int _diaDoTornado = int.MinValue;

        /// <summary>A cada quadro (o dono da vara): anota o dia em que um tornado passou pelo mapa.</summary>
        public static void Acompanhar()
        {
            if (Tempo.Tornado) _diaDoTornado = CicloDoDia.Dia;
        }

        /// <summary>Um tornado passou pelo mapa hoje (o Guardião).</summary>
        public static bool TornadoHoje => _diaDoTornado == CicloDoDia.Dia;

        /// <summary>O teste (o menu do desenvolvedor e o roteiro): finge que o tornado passou hoje, ou apaga.</summary>
        public static void TornadoNoTeste(bool passou) => _diaDoTornado = passou ? CicloDoDia.Dia : int.MinValue;

        /// <summary>O peso de cada raridade no sorteio (o Docs/25: 100, 30, 8, 2 e 0,6).</summary>
        public static float PesoDa(RaridadeDoPeixe r) => r switch
        {
            RaridadeDoPeixe.Comum => 100f,
            RaridadeDoPeixe.Raro => 30f,
            RaridadeDoPeixe.Epico => 8f,
            RaridadeDoPeixe.Lendario => 2f,
            _ => 0.6f,
        };

        /// <summary>O peixe vive nesta água, morde nesta hora e neste tempo (e o Mestre pescador e o tornado, se ele pede)?</summary>
        public static bool Combina(JeitoDoPeixe j, AguaDoPeixe lugar, HoraDoPeixe hora, TempoDoPeixe tempo, bool mestre, bool tornadoHoje)
        {
            if (j == null || (j.mestre && !mestre) || (j.soNoTornado && !tornadoHoje)) return false;
            bool naChuva = j.tambemNaChuva && (tempo & (TempoDoPeixe.Molhado | TempoDoPeixe.Tormenta)) != 0;
            if (((j.hora & hora) == 0 && !naChuva) || (j.tempo & tempo) == 0) return false;
            return Mora(j.agua, lugar);
        }

        /// <summary>A água da ficha (<paramref name="peixe"/>) inclui o lugar? (a regra no resumo da classe)</summary>
        public static bool Mora(AguaDoPeixe peixe, AguaDoPeixe lugar)
        {
            if ((lugar & AguaDoPeixe.Contaminada) != 0) return (peixe & AguaDoPeixe.Contaminada) != 0;
            if ((peixe & AguaDoPeixe.JuntoDaBarragem) != 0 && (lugar & AguaDoPeixe.JuntoDaBarragem) == 0) return false;
            bool ok = false;
            if ((lugar & Lagos) != 0)
            {
                var tipos = peixe & Lagos;
                var nomes = peixe & NomesDeLago;
                bool tipoOk = tipos != 0 ? (tipos & lugar) != 0 : nomes != 0;
                ok |= tipoOk && (nomes == 0 || (nomes & lugar) != 0);
            }
            if ((lugar & AguaDoPeixe.Rio) != 0)
            {
                var nomes = peixe & NomesDeRio;
                bool tipoOk = (peixe & AguaDoPeixe.Rio) != 0 || nomes != 0;
                ok |= tipoOk && (nomes == 0 || (nomes & lugar) != 0);
            }
            if ((lugar & AguaDoPeixe.Riacho) != 0)
            {
                var nomes = peixe & AguaDoPeixe.SoLookoutCreek;
                bool tipoOk = (peixe & AguaDoPeixe.Riacho) != 0 || nomes != 0;
                ok |= tipoOk && (nomes == 0 || (nomes & lugar) != 0);
            }
            if ((lugar & AguaDoPeixe.AbaixoDaBarragem) != 0) ok |= (peixe & AguaDoPeixe.AbaixoDaBarragem) != 0;
            return ok;
        }

        /// <summary>A água em palavras (o log e o menu do desenvolvedor).</summary>
        public static string Descrever(AguaDoPeixe a)
        {
            var l = new List<string>();
            if ((a & AguaDoPeixe.Contaminada) != 0) l.Add("a zona contaminada");
            if ((a & AguaDoPeixe.LagoRaso) != 0) l.Add("o lago raso");
            if ((a & AguaDoPeixe.LagoFundo) != 0) l.Add("o lago fundo");
            if ((a & AguaDoPeixe.Rio) != 0) l.Add("o rio");
            if ((a & AguaDoPeixe.Riacho) != 0) l.Add("o riacho");
            if ((a & AguaDoPeixe.AbaixoDaBarragem) != 0) l.Add("abaixo da barragem");
            if ((a & AguaDoPeixe.SoRepresa) != 0) l.Add("da represa");
            if ((a & AguaDoPeixe.SoPineRidge) != 0) l.Add("do Pine Ridge Lake");
            if ((a & AguaDoPeixe.SoPineRiver) != 0) l.Add("do Pine River");
            if ((a & AguaDoPeixe.SoLakewoodRiver) != 0) l.Add("do Lakewood River");
            if ((a & AguaDoPeixe.SoLookoutCreek) != 0) l.Add("do Lookout Creek");
            if ((a & AguaDoPeixe.JuntoDaBarragem) != 0) l.Add("junto da barragem");
            return l.Count > 0 ? string.Join(" ", l) : "nenhuma água";
        }
    }
}
