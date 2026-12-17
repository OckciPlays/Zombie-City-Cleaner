using UnityEngine;

namespace ZombieCityCleaner.Mundo
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10a, o projeto 7.2) Os pátios do Fort Crowley, todos SemArvores e sem mexer na altura
    /// (nenhum Patamar nem Corte: as estradas ficam como estão), no <see cref="PatiosDosLugares"/>, depois do PatiosDoLote2:
    ///  - o aceiro: um retângulo por lado da gota (o comprimento × 10 m, no meio da linha da cerca), 24, em toda época (no Dia 0,
    ///    o aceiro de uma base militar de verdade);
    ///  - o pátio da fila: 12 × 60 m ao longo da Crowley Road, do portão para o sul, parando antes da junção da Quarry Road;
    ///  - o pátio da pista (o S3): 180 × 30 m;
    ///  - (o desvio do F10a) o chão de cada setor: a caixa do setor (110 a 120 m) sem árvores. Por dentro da cerca o chão é Mata
    ///    (o pinheiral fechado): sem estes, os pinheiros nasciam dentro das barracas, dos barracões, do hangar e do comando.
    /// </summary>
    public sealed partial class ChaoDeLakewood
    {
        /// <summary>A pista do S3 no quadro do setor (o meio) e a meia (u ao longo, v de lado): 180 × 30 m, ao longo do leste.</summary>
        public static readonly Vector2 PistaDoForteNoSetor = new Vector2(0f, 32f), MeiaPistaDoForte = new Vector2(90f, 15f);
        /// <summary>O pátio da fila: o comprimento (do portão para o sul) e a meia largura.</summary>
        public const float FilaDoForte = 60f, MeiaFilaDoForte = 6f;
        public const string NomeDaCrowleyRoad = "Crowley Road";
        /// <summary>Os nomes dos pátios (o aceiro leva o número do lado: "Aceiro do forte 0" … "Aceiro do forte 23").</summary>
        public const string NomeDoAceiro = "Aceiro do forte", NomeDaFila = "Fila do forte", NomeDaPista = "Pista do forte", NomeDoChaoDoSetor = "Chão do setor";

        partial void PatiosDoLote3()
        {
            LugarDaParteC mae = null;
            foreach (var l in _lugares)
                if (l != null && l.Ativo && l.Tipo == TipoDoLugarC.FortCrowley && l.Numero == 0)
                {
                    mae = l;
                    break;
                }
            if (mae == null)
            {
                if (Application.isPlaying) Debug.Log("[Pátios] O lote 3: sem o Fort Crowley no registro; nenhum pátio do forte.");
                return;
            }
            // o aceiro: um por lado (a gota no horário; o retângulo não liga para o sentido)
            var v = DesenhoDoLote3.Vertices();
            int aceiros = 0;
            for (int k = 0; k < v.Length; k++)
            {
                var a = v[k];
                var b = v[(k + 1) % v.Length];
                var d = b - a;
                float comp = d.magnitude;
                if (comp < 0.5f) continue;
                _patios.Add(new PatioDoLugar
                {
                    Nome = $"{NomeDoAceiro} {k}", Tipo = TipoDoPatioDoLugar.SemArvores, Centro = (a + b) * 0.5f,
                    Giro = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, Meio = new Vector2(DesenhoDoLote3.Aceiro * 0.5f, comp * 0.5f),
                    Altura = float.NaN, Grama = 0.5f, Cascalho = 0.2f, SemArvores = true,
                });
                aceiros++;
            }
            // a fila: do portão, 60 m pela Crowley Road para o sul (a corda; a estrada quase não vira ali)
            string fila = "sem a Crowley Road";
            if (PontoDaCrowleyRoad(DesenhoDoLote3.Portao, FilaDoForte, out var fim))
            {
                var d = fim - DesenhoDoLote3.Portao;
                _patios.Add(new PatioDoLugar
                {
                    Nome = NomeDaFila, Tipo = TipoDoPatioDoLugar.SemArvores, Centro = (DesenhoDoLote3.Portao + fim) * 0.5f,
                    Giro = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, Meio = new Vector2(MeiaFilaDoForte, d.magnitude * 0.5f),
                    Altura = float.NaN, Grama = 0.3f, Cascalho = 0.4f, SemArvores = true,
                });
                fila = $"a fila até ({fim.x:0}; {fim.y:0}), a {Vector2.Distance(fim, DesenhoDoLote3.JuncaoDaQuarryRoad):0} m da junção";
            }
            // a pista e o chão dos 5 setores (o setor tem o giro 0: o quadro do setor é o mapa menos o centro)
            var s3 = DesenhoDoLote3.Setor(3);
            _patios.Add(new PatioDoLugar
            {
                Nome = NomeDaPista, Tipo = TipoDoPatioDoLugar.SemArvores, Centro = s3.Centro + PistaDoForteNoSetor, Giro = 90f,
                Meio = new Vector2(MeiaPistaDoForte.y, MeiaPistaDoForte.x), Altura = float.NaN, Grama = 0.3f, Cascalho = 0.5f, SemArvores = true,
            });
            for (int n = 1; n <= DesenhoDoLote3.QuantosSetores; n++)
            {
                var s = DesenhoDoLote3.Setor(n);
                _patios.Add(new PatioDoLugar
                {
                    Nome = $"{NomeDoChaoDoSetor} {n}", Tipo = TipoDoPatioDoLugar.SemArvores, Centro = s.Centro, Giro = 0f, Meio = s.Meia,
                    Altura = float.NaN, Grama = 0.45f, Cascalho = 0.3f, SemArvores = true,
                });
            }
            if (Application.isPlaying)
                Debug.Log($"[Pátios] O lote 3: {aceiros} aceiros de {DesenhoDoLote3.Aceiro:0} m, {fila}, a pista de {2f * MeiaPistaDoForte.x:0} × {2f * MeiaPistaDoForte.y:0} m "
                          + $"e o chão dos {DesenhoDoLote3.QuantosSetores} setores sem árvores.");
        }

        /// <summary>
        /// O ponto da Crowley Road a 'metros' do ponto dela mais perto de 'de', andando para o sul (o y do mapa diminuindo), pela
        /// linha do mapa (a mesma do <see cref="Mapa"/>). Falso sem a estrada.
        /// </summary>
        public bool PontoDaCrowleyRoad(Vector2 de, float metros, out Vector2 ponto)
        {
            ponto = de;
            if (Mapa == null || Mapa.estradas == null) return false;
            foreach (var via in Mapa.estradas)
            {
                if (via == null || via.nome != NomeDaCrowleyRoad || via.pontos == null || via.pontos.Count < 2) continue;
                ponto = AoLongoDaVia(via.pontos, de, -metros);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Anda 'metros' pela linha a partir do ponto dela mais perto de 'de': para o lado do y do mapa crescendo (positivo) ou
        /// diminuindo (negativo). Puro (o teste do rascunho usa).
        /// </summary>
        public static Vector2 AoLongoDaVia(System.Collections.Generic.IList<Vector2> pontos, Vector2 de, float metros)
        {
            int n = pontos.Count;
            var s = new float[n];
            for (int i = 1; i < n; i++) s[i] = s[i - 1] + Vector2.Distance(pontos[i - 1], pontos[i]);
            float melhor = float.MaxValue, sDe = 0f;
            for (int i = 1; i < n; i++)
            {
                var a = pontos[i - 1];
                var ab = pontos[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(de - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (a + ab * t - de).sqrMagnitude;
                if (d < melhor)
                {
                    melhor = d;
                    sDe = s[i - 1] + t * (s[i] - s[i - 1]);
                }
            }
            // o sentido da linha: ela cresce no y do mapa?
            bool sobe = pontos[n - 1].y >= pontos[0].y;
            float alvo = Mathf.Clamp(sDe + (sobe ? metros : -metros), 0f, s[n - 1]);
            for (int i = 1; i < n; i++)
                if (alvo <= s[i] + 1e-4f)
                {
                    float f = (alvo - s[i - 1]) / Mathf.Max(1e-6f, s[i] - s[i - 1]);
                    return Vector2.Lerp(pontos[i - 1], pontos[i], Mathf.Clamp01(f));
                }
            return pontos[n - 1];
        }
    }
}
