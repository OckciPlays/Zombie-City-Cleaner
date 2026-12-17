using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Network;
using ZombieCityCleaner.Vehicles;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Os veículos nos lugares do mapa (10/12/2026, a etapa 3 do Docs/32-Os-Dois-Modos-e-o-Mapa.md), na sobrevivência: a
    /// moto cross na rampa da oficina mecânica da Woodcreek, a caminhonete na garagem das ambulâncias do hospital, a Fat Boy
    /// encostada na parede do motel, a perua no celeiro do sítio da West Shore Highway e o cupê na garagem aberta de uma casa
    /// da cidade de Lakewood. Andando, com pouca gasolina e algum desgaste, e a chave perto (na bancada, na máquina de gelo,
    /// no chão da garagem). O mapa não mostra onde estão.
    ///
    /// Cada um nasce uma vez por mundo, quando alguém chega a 150 m dele e a obra em volta já tem a colisão (no anfitrião;
    /// com ele longe, a obra não existe nele, e o veículo vai pela altura calculada). O save guarda quais já nasceram
    /// (<see cref="Salvar.MundoSalvo.veiculosDoMapa"/>); depois, o veículo é um do save como os outros.
    /// </summary>
    public partial class LakewoodNaCena
    {
        /// <summary>Um lugar de veículo: o número dele no save (<see cref="QualDoCarro"/>), onde fica e a chave.</summary>
        public struct LugarDoVeiculo
        {
            public int qual;
            public string onde;
            public Vector3 pos, chave;
            public float giro;
            /// <summary>O bit dele no <see cref="Salvar.MundoSalvo.veiculosDoMapa"/>.</summary>
            public int bit;
            /// <summary>A chave em cima de um móvel (a bancada, a máquina de gelo): fica na altura calculada do tampo, que a
            /// colisão do móvel pode ainda não existir quando o veículo nasce (e a chave cairia no chão).</summary>
            public bool tampo;
        }

        List<LugarDoVeiculo> _lugaresDosVeiculos;
        int _veiculosDoMapaPostos, _loteDoCupe = -2;
        bool _veiculosDoMapaLidos;
        float _proximaVistaDosVeiculos;

        /// <summary>Quais veículos do mapa já nasceram neste mundo (um bit por lugar; para o save).</summary>
        public int VeiculosDoMapaPostos => _veiculosDoMapaPostos;

        /// <summary>Os lugares dos veículos do mapa (para o teste e o F1).</summary>
        public IReadOnlyList<LugarDoVeiculo> LugaresDosVeiculos => _lugaresDosVeiculos ??= AcharOsLugares();

        // ------------------------------------------------------------------ os lugares (iguais em todas as cópias)

        // um ponto de uma obra (x, a altura acima do patamar, z, nas coordenadas da obra) no mundo, e o giro dela
        static Vector3 NaObra(ChaoDeLakewood.LoteNoChao l, Vector3 p)
        {
            var plano = l.Plano;
            var v = Quaternion.Euler(0f, plano.GiroNoLote, 0f) * new Vector3(p.x, 0f, p.z);
            var noMapa = l.Lote.NoMapa(plano.Meio.x + v.x, plano.Meio.y + v.z);
            return OrigemDeLakewood.NoMundo(new Vector3(noMapa.x, l.Altura + p.y, noMapa.y));
        }

        static float GiroNaObra(ChaoDeLakewood.LoteNoChao l, float giro) => l.Lote.giro + l.Plano.GiroNoLote + giro;

        ChaoDeLakewood.LoteNoChao LoteDoEspecial(string tipo, string cidade = null)
        {
            foreach (var l in Chao.Lotes)
                if (l.Plano != null && l.Plano.Especial == tipo && (cidade == null || l.Lote.cidade == cidade)) return l;
            return null;
        }

        /// <summary>
        /// O lote da casa do cupê (todas as cópias: o carro parado da obra não entra na garagem dele): uma casa da cidade de
        /// Lakewood com a garagem coberta e o portão aberto, de 300 a 1200 m do meio, sorteada pela semente do mapa. -1 sem.
        /// </summary>
        public int LoteDoCupe
        {
            get
            {
                if (_loteDoCupe != -2) return _loteDoCupe;
                _loteDoCupe = -1;
                if (Chao == null) return -1;
                var cidade = Mapa.cidades.Find(c => c.nome == "Lakewood");
                var centro = cidade != null ? cidade.centro : Vector2.zero;
                var boas = new List<int>();
                foreach (var l in Chao.Lotes)
                {
                    var p = l.Plano;
                    if (l.Lote.cidade != "Lakewood" || p == null || p.Uso != UsoDoLote.Casa || p.Casa == null) continue;
                    var g = p.Casa.garagem;
                    if (g == null || !g.coberta || g.fechada) continue;
                    float d = Vector2.Distance(l.Lote.meio, centro);
                    if (d < 300f || d > 1200f) continue;
                    boas.Add(l.Indice);
                }
                if (boas.Count > 0) _loteDoCupe = boas[(int)((uint)(Mapa.semente * 7919 + 17) % (uint)boas.Count)];
                return _loteDoCupe;
            }
        }

        List<LugarDoVeiculo> AcharOsLugares()
        {
            var lista = new List<LugarDoVeiculo>();
            if (Chao == null) return lista;
            // a moto cross na rampa da oficina (de frente para o portão) e a chave na bancada do fundo
            var oficina = LoteDoEspecial("oficina");
            if (oficina != null)
                lista.Add(new LugarDoVeiculo
                {
                    qual = 2, bit = 1 << 2, onde = "a oficina mecânica da Woodcreek",
                    pos = NaObra(oficina, EspeciaisDeLakewood.MotoNaOficina), giro = GiroNaObra(oficina, 180f),
                    chave = NaObra(oficina, EspeciaisDeLakewood.ChaveNaOficina), tampo = true,
                });
            // a caminhonete na vaga livre da garagem das ambulâncias (a primeira; as ambulâncias ficam na 2 e na 3), de frente
            // para os portões, e a chave no chão, na parede do fundo
            foreach (var l in Chao.Lotes)
            {
                if (l.Plano == null || l.Plano.Uso != UsoDoLote.Hospital) continue;
                var g = PlantaDoHospital.GaragemDasAmbulancias;
                float z = PlantaDoHospital.Vagas[0] + PlantaDoHospital.Z0;
                lista.Add(new LugarDoVeiculo
                {
                    qual = MundoDaPartida.QualDaCaminhonete, bit = 1 << 4, onde = "a garagem das ambulâncias do hospital",
                    pos = NaObra(l, new Vector3(g.xMin + 5.2f, 0f, z)), giro = GiroNaObra(l, -90f),
                    chave = NaObra(l, new Vector3(g.xMax - 0.7f, 0f, z + 1.2f)),
                });
                break;
            }
            // a Fat Boy encostada na parede da ponta da recepção do motel (para a frente) e a chave na máquina de gelo
            var motel = LoteDoEspecial("motel", "Woodcreek");
            if (motel != null && motel.Plano.Casa != null)
            {
                var p = motel.Plano.Casa;
                lista.Add(new LugarDoVeiculo
                {
                    qual = 3, bit = 1 << 3, onde = "o motel da Woodcreek",
                    pos = NaObra(motel, new Vector3(p.X0 - 1.3f, 0.02f, 0.8f)), giro = GiroNaObra(motel, 180f),
                    chave = NaObra(motel, new Vector3(p.X0 + EspeciaisDeLakewood.LarguraDaRecepcaoDoMotel + 0.3f, 0.15f + 1.5f, p.Z0 - 0.6f)), tampo = true,
                });
            }
            // a perua no celeiro e a chave na bancada. (11/12/2026, a Parte C, lote 1: o C5; o projeto, 13.3) No celeiro da Farm 2,
            // achado pelo registro dos lugares (não pelo nome do lote; a Farm 2 nunca é queimada nem fortificada); sem ela, no
            // celeiro do sítio da West Shore Highway, como antes. Num save velho com o bit 1 << 0, a perua já é do save (o laço
            // do Acompanhar pula o bit), e o sítio continua como o 9º lugar.
            LugarDaParteC daPerua = null;
            foreach (var lp in Chao.Lugares)
                if (lp.Nome == "Farm 2" && lp.Ativo) { daPerua = lp; break; }
            ChaoDeLakewood.LoteNoChao celeiroDaPerua = null;
            if (daPerua != null && daPerua.Lotes != null)
                foreach (int iLote in daPerua.Lotes)
                    if (iLote >= 0 && iLote < Chao.Lotes.Count && Chao.Lotes[iLote].Lote != null && Chao.Lotes[iLote].Lote.nome == "celeiro"
                        && Chao.Lotes[iLote].Plano != null)
                        celeiroDaPerua = Chao.Lotes[iLote];
            if (celeiroDaPerua != null)
            {
                var (peruaNoCeleiro, giroDaPerua) = KitDaFazenda.PeruaNoCeleiro(daPerua.Desenho);
                lista.Add(new LugarDoVeiculo
                {
                    qual = 0, bit = 1 << 0, onde = $"o celeiro da {daPerua.NomeNaTela}",
                    pos = NaObra(celeiroDaPerua, peruaNoCeleiro), giro = GiroNaObra(celeiroDaPerua, giroDaPerua),
                    chave = NaObra(celeiroDaPerua, KitDaFazenda.ChaveNoCeleiro(daPerua.Desenho)),
                    tampo = daPerua.Desenho != DesenhoDaFazenda.SitioDeFeno,   // (no galpão aberto, a chave fica no chão)
                });
            }
            else
            {
                var sitio = LoteDoEspecial("sitio");
                if (sitio != null)
                    lista.Add(new LugarDoVeiculo
                    {
                        qual = 0, bit = 1 << 0, onde = "o celeiro do sítio da West Shore Highway",
                        pos = NaObra(sitio, EspeciaisDeLakewood.PeruaNoSitio), giro = GiroNaObra(sitio, 180f),
                        chave = NaObra(sitio, EspeciaisDeLakewood.ChaveNoSitio), tampo = true,
                    });
            }
            // o cupê na garagem aberta da casa, e a chave no chão dela, entre o carro e a parede da casa
            int iCupe = LoteDoCupe;
            if (iCupe >= 0)
            {
                var l = Chao.Lotes[iCupe];
                var p = l.Plano.Casa;
                if (Casa.LugarDoCarro(p, Medidas.DoJogo, out var carro, out float yaw))
                {
                    var g = p.garagem;
                    float xi = g.lado > 0 ? p.X1 : p.X0, s = g.lado * (p.espelhar ? -1f : 1f);
                    if (p.espelhar) xi = -xi;
                    lista.Add(new LugarDoVeiculo
                    {
                        qual = 1, bit = 1 << 1, onde = $"a garagem de uma casa da cidade de Lakewood (o lote {iCupe})",
                        pos = NaObra(l, new Vector3(carro.x, 0.05f, carro.y)), giro = GiroNaObra(l, yaw),
                        chave = NaObra(l, new Vector3(xi + s * 0.45f, 0.05f, carro.y + 1.2f)),
                    });
                }
            }
            return lista;
        }

        // ------------------------------------------------------------------ o nascimento (no anfitrião)

        // a cada segundo, na sobrevivência (AcompanharASobrevivencia): os que faltam, perto de alguém
        void AcompanharOsVeiculosDoMapa()
        {
            if (Time.time < _proximaVistaDosVeiculos) return;
            _proximaVistaDosVeiculos = Time.time + 1f;
            var rede = NetworkManager.Singleton;
            var itens = ItensNoMundo.Instancia;
            if (rede == null || !rede.IsServer || Chao == null || itens == null || !itens.IsSpawned) return;
            if (!_veiculosDoMapaLidos)
            {
                // o save: os que já nasceram neste mundo (espera ele terminar de voltar)
                if (Salvar.Salvamento.Carregando && !Salvar.Salvamento.JaRestaurou) return;
                _veiculosDoMapaLidos = true;
                var salvo = Salvar.Salvamento.Atual;
                _veiculosDoMapaPostos = salvo != null ? salvo.veiculosDoMapa : 0;
                var resumo = new System.Text.StringBuilder();
                foreach (var v in LugaresDosVeiculos)
                    resumo.Append($"\n  {NomeDoVeiculo(v.qual)}: {v.onde}, em {OrigemDeLakewood.NoMapa(v.pos):F0} do mapa{((_veiculosDoMapaPostos & v.bit) != 0 ? " (já nasceu)" : "")}");
                Debug.Log($"[Lakewood] Os veículos do mapa (a sobrevivência): {LugaresDosVeiculos.Count} lugares.{resumo}");
            }
            var meu = rede.LocalClient?.PlayerObject;
            foreach (var v in LugaresDosVeiculos)
            {
                if ((_veiculosDoMapaPostos & v.bit) != 0) continue;
                if (!AlguemPerto(v.pos, 150f)) continue;
                // a obra em volta pronta no anfitrião; com ele longe (a obra não existe nele), pela altura calculada
                bool pronta = QueFaltaAosZumbis(v.pos, 8f) == null;
                bool longe = meu == null || Vector3.Distance(meu.transform.position, v.pos) > 350f;
                if (!pronta && !longe) continue;
                PorOVeiculoDoMapa(v, itens, pronta);
            }
        }

        string NomeDoVeiculo(int qual)
        {
            var prefab = PrefabDoCarro(qual);
            return prefab != null ? prefab.name : $"o veículo {qual}";
        }

        // a altura do piso debaixo do ponto (a colisão parada mais alta até 1,2 m acima dele), ou a calculada
        static float PisoEm(Vector3 p, bool procurar)
        {
            if (!procurar) return p.y;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, _batidas, 4f, ~0, QueryTriggerInteraction.Ignore);
            float melhor = float.NegativeInfinity;
            for (int k = 0; k < n; k++)
            {
                var col = _batidas[k].collider;
                if (col == null || col.attachedRigidbody != null || col is CharacterController) continue;
                if (_batidas[k].point.y > melhor) melhor = _batidas[k].point.y;
            }
            return melhor > p.y - 2.5f ? melhor : p.y;
        }

        void PorOVeiculoDoMapa(LugarDoVeiculo v, ItensNoMundo itens, bool procurar)
        {
            _veiculosDoMapaPostos |= v.bit;
            var prefab = PrefabDoCarro(v.qual);
            if (prefab == null)
            {
                Debug.LogWarning($"[Lakewood] Os veículos do mapa: sem o prefab do veículo {v.qual} ({v.onde}).");
                return;
            }
            var c0 = prefab.GetComponent<Carro>();
            bool moto = c0 != null && c0.moto;
            var pos = v.pos;
            pos.y = PisoEm(pos, procurar) + (moto ? 0.3f : 0.45f);
            var go = Instantiate(prefab, pos, Quaternion.Euler(0f, v.giro, 0f));
            go.name = prefab.name;
            var carro = go.GetComponent<Carro>();
            var sorte = new System.Random(unchecked(Mapa.semente * 31 + v.qual * 977 + 5));
            if (carro != null) Gasto(carro, sorte);
            go.GetComponent<NetworkObject>().Spawn(true);
            var chave = v.chave;
            if (!v.tampo) chave.y = PisoEm(chave, procurar);
            if (carro != null && carro.chaveDoVeiculo != Item.Nada)
                itens.Criar(carro.chaveDoVeiculo, chave, v.giro + 35f);
            Debug.Log($"[Lakewood] Os veículos do mapa: {go.name} nasceu em {v.onde} ({OrigemDeLakewood.NoMapa(pos):F1} do mapa, " +
                      $"{(procurar ? "no piso da obra" : "na altura calculada, longe do anfitrião")}), a gasolina {carro?.combustivel:P0}, " +
                      $"a chave em {OrigemDeLakewood.NoMapa(chave):F1}.");
        }

        // andando, mas com pouca gasolina e algum desgaste (antes do Spawn: o carro aplica os campos do começo ao nascer)
        static void Gasto(Carro c, System.Random r)
        {
            int Entre(int a, int b) => r.Next(a, b + 1);
            c.velaInicial = Entre(50, 80);
            c.bateriaInicial = Entre(40, 75);
            c.radiadorInicial = Entre(45, 80);
            c.pneusIniciais = new[] { Entre(45, 85), Entre(45, 85), Entre(45, 85), Entre(45, 85) };
            c.estepeInicial = r.NextDouble() < 0.3 ? -1 : Entre(40, 75);
            c.macacoInicial = r.NextDouble() < 0.5;
            c.combustivel = 0.06f + (float)r.NextDouble() * 0.1f;
        }
    }
}
