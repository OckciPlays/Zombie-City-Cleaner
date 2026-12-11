using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O desenho de um acampamento da mata (10/12/2026, a Parte B do Docs/32: a etapa 5), igual em todas as máquinas: sai só
    /// da semente, do tipo e das pessoas do <see cref="AcampamentoDaMata"/> (new System.Random(semente)). Tudo no espaço
    /// LOCAL do acampamento: a fogueira no (0, 0), x para a direita, z para a frente; o mundo gira pelo <c>giro</c> dele. Os
    /// ângulos contam como o giro da Unity (0° é o +z, 90° o +x).
    ///  - as barracas: num anel de 5,5 a 6,5 m, viradas para a fogueira (a porta, o +z da barraca, olha para ela);
    ///  - as coisas soltas (3 a 5): a pilha de lenha sempre, e os caixotes, os troncos-banco, o barril e o varal, num anel de
    ///    3 a 4,5 m, fora dos ângulos das barracas e dos assentos;
    ///  - os postos: o vigia a 8 m no 0° (de costas para a fogueira); a pessoa 1 sentada a 2,2 m; a 2 cozinhando a 2,0 m; a 3
    ///    perto da pilha de lenha (o lenhador, ou consertando). À noite, a 1 dorme na frente da 1ª barraca e as outras (menos o
    ///    vigia) ficam sentadas. Os assentos têm um tronco-banco embaixo.
    /// </summary>
    public sealed class PlantaDaMata
    {
        public enum Coisa : byte { Caixote, Lenha, TroncoBanco, Varal, Barril }

        public struct Barraca
        {
            public Vector3 pos;
            public float giro, angulo;
            public string lona;
        }

        public struct CoisaSolta
        {
            public Coisa tipo;
            public Vector3 pos;
            public float giro;
        }

        // as cores das lonas (as mesmas do acampamento grande, AcampamentosDoMundo.Lonas, que é privada lá)
        static readonly string[] Lonas = { "CarroAzul", "CarroVerde", "Laranja", "CarroVinho", "Ferrugem" };

        // os assentos (o ângulo e a distância da fogueira): a pessoa 1, a 2 e o da noite da 3
        const float AnguloDo1 = 50f, AnguloDo2 = 310f, AnguloDo3 = 4f;
        const float RaioDo1 = 2.2f, RaioDo2 = 2.0f, RaioDo3 = 2.3f;

        public readonly int Semente, Pessoas;
        public readonly TipoDaMata Tipo;
        public readonly List<Barraca> Barracas = new List<Barraca>(4);
        public readonly List<CoisaSolta> Coisas = new List<CoisaSolta>(8);
        /// <summary>Os troncos-banco embaixo dos assentos (fora da conta das coisas soltas).</summary>
        public readonly List<CoisaSolta> Assentos = new List<CoisaSolta>(3);
        /// <summary>Onde fica a pilha de lenha (o lenhador bate nela).</summary>
        public Vector3 Lenha { get; private set; }

        readonly Vector3[] _postoDeDia = new Vector3[4], _postoDeNoite = new Vector3[4];
        readonly float[] _giroDeDia = new float[4], _giroDeNoite = new float[4];

        // as poses que cada um pode ter (a primeira é a de sempre; o AcampamentosDaMata troca entre elas a cada 60 a 120 s)
        static readonly AtividadeDoNpc[] SoDePe = { AtividadeDoNpc.Nada };
        static readonly AtividadeDoNpc[] DoUmDeDia = { AtividadeDoNpc.Sentado, AtividadeDoNpc.SentadoTriste, AtividadeDoNpc.Comendo };
        static readonly AtividadeDoNpc[] DoDoisDeDia = { AtividadeDoNpc.Cozinhando, AtividadeDoNpc.Comendo, AtividadeDoNpc.Sentado };
        static readonly AtividadeDoNpc[] DoTresDeDia = { AtividadeDoNpc.Consertando, AtividadeDoNpc.Agachado };
        static readonly AtividadeDoNpc[] Dormindo = { AtividadeDoNpc.Dormindo };
        static readonly AtividadeDoNpc[] SentadosDeNoite = { AtividadeDoNpc.Sentado, AtividadeDoNpc.SentadoTriste };

        public PlantaDaMata(AcampamentoDaMata a)
        {
            Semente = a.semente;
            Tipo = (TipoDaMata)Mathf.Min(a.tipo, (byte)TipoDaMata.Fugitivos);
            Pessoas = Mathf.Clamp(a.pessoas, 2, 4);
            var r = new System.Random(a.semente);

            // as barracas: a Família 4; os outros 2 (os Fugitivos com 4 pessoas, 3)
            int n = Tipo == TipoDaMata.Familia ? 4 : Tipo == TipoDaMata.Fugitivos && Pessoas >= 4 ? 3 : 2;
            float[] angulos = n == 2 ? new[] { 200f, 290f } : n == 3 ? new[] { 110f, 200f, 290f } : new[] { 110f, 170f, 230f, 290f };
            for (int k = 0; k < n; k++)
            {
                float ang = angulos[k] + Entre(r, -15f, 15f);
                float raio = Entre(r, 5.5f, 6.5f);
                Barracas.Add(new Barraca { pos = Dir(ang) * raio, angulo = ang, giro = ang + 180f, lona = Lonas[r.Next(Lonas.Length)] });
            }

            // os assentos (os troncos-banco atrás de quem senta, deitados de lado para a fogueira)
            Assentos.Add(new CoisaSolta { tipo = Coisa.TroncoBanco, pos = Dir(AnguloDo1) * (RaioDo1 + 0.22f), giro = AnguloDo1 + 90f });
            if (Pessoas >= 3) Assentos.Add(new CoisaSolta { tipo = Coisa.TroncoBanco, pos = Dir(AnguloDo2) * (RaioDo2 + 0.22f), giro = AnguloDo2 + 90f });
            if (Pessoas >= 4) Assentos.Add(new CoisaSolta { tipo = Coisa.TroncoBanco, pos = Dir(AnguloDo3) * (RaioDo3 + 0.22f), giro = AnguloDo3 + 90f });

            // as coisas soltas: 3 a 5, a primeira é a pilha de lenha
            int quantas = 3 + r.Next(3);
            var usados = new List<float>(8);
            for (int k = 0; k < quantas; k++)
            {
                var tipo = k == 0 ? Coisa.Lenha : (Coisa)new[] { Coisa.Caixote, Coisa.TroncoBanco, Coisa.Varal, Coisa.Barril, Coisa.Caixote }[r.Next(5)];
                if (!AnguloLivre(r, usados, out float ang)) continue;
                usados.Add(ang);
                float raio = tipo == Coisa.Varal ? 4.4f : Entre(r, 3.3f, 4.5f);
                var pos = Dir(ang) * raio;
                // o varal fica de lado (as cordas tangentes ao anel); o resto, girado à toa
                float giro = tipo == Coisa.Varal || tipo == Coisa.Lenha ? ang + 90f : Entre(r, 0f, 360f);
                Coisas.Add(new CoisaSolta { tipo = tipo, pos = pos, giro = giro });
                if (k == 0) Lenha = pos;
            }
            if (Coisas.Count == 0 || Coisas[0].tipo != Coisa.Lenha)
            {
                // (nunca acontece com 3 a 5 coisas; fica para não deixar o lenhador sem pilha)
                Lenha = Dir(140f) * 4f;
                Coisas.Insert(0, new CoisaSolta { tipo = Coisa.Lenha, pos = Lenha, giro = 230f });
            }

            // os postos: o vigia, os sentados, o lenhador (ou quem conserta) perto da lenha
            _postoDeDia[0] = _postoDeNoite[0] = Dir(0f) * 8f;
            _giroDeDia[0] = _giroDeNoite[0] = 0f;   // de costas para a fogueira
            _postoDeDia[1] = Dir(AnguloDo1) * RaioDo1;
            _giroDeDia[1] = AnguloDo1 + 180f;
            _postoDeDia[2] = _postoDeNoite[2] = Dir(AnguloDo2) * RaioDo2;
            _giroDeDia[2] = _giroDeNoite[2] = AnguloDo2 + 180f;
            var paraAFogueira = -Lenha.normalized;
            _postoDeDia[3] = Lenha + paraAFogueira * 1.2f;
            _giroDeDia[3] = Quaternion.LookRotation(-paraAFogueira).eulerAngles.y;   // de frente para a pilha
            _postoDeNoite[3] = Dir(AnguloDo3) * RaioDo3;
            _giroDeNoite[3] = AnguloDo3 + 180f;
            // à noite, a pessoa 1 dorme na frente da 1ª barraca (a 1,2 m da porta), de lado para ela
            var b = Barracas[0];
            var paraOFogo = -Dir(b.angulo);
            _postoDeNoite[1] = b.pos + paraOFogo * (1.6f + 1.2f);
            _giroDeNoite[1] = b.angulo + 90f;
        }

        /// <summary>A pessoa 3 da Família e dos Caçadores é o lenhador (o machado na mão; de dia, bate na lenha).</summary>
        public bool TemLenhador => Tipo != TipoDaMata.Fugitivos && Pessoas >= 4;

        /// <summary>O posto da pessoa (local) e para onde ela olha (graus, local).</summary>
        public (Vector3 local, float giro) Posto(int i, bool noite)
        {
            i = Mathf.Clamp(i, 0, 3);
            return noite ? (_postoDeNoite[i], _giroDeNoite[i]) : (_postoDeDia[i], _giroDeDia[i]);
        }

        /// <summary>As poses que a pessoa pode ter agora (a primeira é a de sempre).</summary>
        public AtividadeDoNpc[] Permitidas(int i, bool noite)
        {
            switch (i)
            {
                case 0: return SoDePe;
                case 1: return noite ? Dormindo : DoUmDeDia;
                case 2: return noite ? SentadosDeNoite : DoDoisDeDia;
                default: return noite ? SentadosDeNoite : TemLenhador ? SoDePe : DoTresDeDia;
            }
        }

        /// <summary>A pose de sempre da pessoa (a primeira das permitidas).</summary>
        public AtividadeDoNpc AtividadeDe(int i, bool noite) => Permitidas(i, noite)[0];

        // um ângulo no anel das coisas, longe das barracas (22°), dos assentos (18°) e dos outros (25°)
        bool AnguloLivre(System.Random r, List<float> usados, out float ang)
        {
            for (int t = 0; t < 60; t++)
            {
                ang = Entre(r, 0f, 360f);
                bool livre = Longe(ang, AnguloDo1, 18f) && Longe(ang, AnguloDo2, 18f) && Longe(ang, AnguloDo3, 18f);
                foreach (var b in Barracas) livre &= Longe(ang, b.angulo, 22f);
                foreach (float u in usados) livre &= Longe(ang, u, 25f);
                if (livre) return true;
            }
            ang = 0f;
            return false;
        }

        static bool Longe(float a, float b, float graus) => Mathf.Abs(Mathf.DeltaAngle(a, b)) >= graus;

        static float Entre(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>A direção do ângulo (graus, o giro da Unity: 0° é o +z).</summary>
        public static Vector3 Dir(float graus)
        {
            float rad = graus * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        }
    }
}
