using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Vehicles;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// As armadilhas do ataque dos rebeldes (28/11/2026, a etapa 3 do Docs/26-O-Ataque-dos-Rebeldes.md, a pedido: "eles
    /// espalham armadilhas de pregos para tentar furar o pneu do carro, que precisamos desviar"; "eles podem usar armadilhas
    /// que temos (as de latas, fogos, pregos)"). No anfitrião, a cada tentativa:
    ///  - <b>a emboscada no caminho</b> (<see cref="ArmarAEmboscada"/>): pela rua da casa até o bunker (a estrada do mapa),
    ///    três pontos, cada um tapando uma mão e deixando a outra livre: os tapetes de pregos na mão da direita (a uns 120 m
    ///    da casa); a barricada em chamas na da esquerda (as estacas com a cerca de fogo na frente, acesa quando a caminhonete
    ///    chega a 110 m); e, a uns 140 m do bunker, as latas atravessadas na rua (tocam quando um carro passa) com os pregos
    ///    na direita logo depois;
    ///  - <b>os pregos jogados na pista</b> (<see cref="PassarNaFrente"/>): na reta, o carro dos rebeldes mais perto (atrás
    ///    dela, a menos de 24 m) emparelha pela outra mão, passa na frente, abre uns 28 m e solta dois tapetes atrás de si, na
    ///    mão dela; o Capitão avisa ("Pregos na pista! Desvia!"), e o carro sai para o lado e deixa a caminhonete passar. Até
    ///    duas vezes por tentativa;
    ///  - <b>os tiros nos pneus</b> (Sobrevivente.Banco.cs): as balas furam no máximo um pneu por tentativa (o segundo fica
    ///    para os pregos: com dois, a caminhonete quebra e a missão falha).
    /// As armadilhas são dos rebeldes (<see cref="ConstrucoesNoMundo.DonoDosRebeldes"/>): não furam os carros deles, não vão
    /// no save e saem no checkpoint e no fim do ataque.
    /// </summary>
    public partial class LakewoodNaCena
    {
        /// <summary>Os pregos a tanto da casa, e as latas a tanto do bunker (m, pela rua).</summary>
        const float PregosDepoisDaCasa = 120f, LatasAntesDoBunker = 140f;
        /// <summary>Quantas vezes por tentativa um carro passa na frente para jogar os pregos.</summary>
        const int TapetesJogadosNoMaximo = 2;
        /// <summary>O carro solta os pregos com esta distância à frente da caminhonete (m): dá uns 2 s para desviar.</summary>
        const float PregosAFrente = 28f;
        /// <summary>A barricada pega fogo quando a caminhonete chega a esta distância (m).</summary>
        const float FogoDaBarricada = 110f;

        readonly List<ushort> _armadilhasDoAtaque = new List<ushort>();
        ushort _cercaDaEmboscada;
        Vector3 _ondeDaCerca;
        bool _cercaAcesa;
        int _tapetesJogados;
        float _proximaUltrapassagem, _proximaRetaConferida;
        MundoDeLakewood _mundoNaPerseguicao;

        /// <summary>As armadilhas do ataque montadas agora (para os testes).</summary>
        public int ArmadilhasDoAtaque => _armadilhasDoAtaque.Count;
        /// <summary>Quantas vezes, nesta tentativa, um carro passou na frente e jogou os pregos (para os testes).</summary>
        public int TapetesJogados => _tapetesJogados;
        /// <summary>A barricada da emboscada pegou fogo nesta tentativa (para os testes).</summary>
        public bool BarricadaAcesa => _cercaAcesa;
        /// <summary>A rota da emboscada, da casa ao bunker, e os três pontos dela (m do começo; para os testes).</summary>
        public List<Vector3> RotaDaEmboscada { get; private set; } = new List<Vector3>();
        public float MetrosDosPregos { get; private set; }
        public float MetrosDaBarricada { get; private set; }
        public float MetrosDasLatas { get; private set; }

        static float GiroDe(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        static Vector3 NoPlano(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Para onde a caminhonete está virada (o MotoristaNpc, passando na frente dela).</summary>
        Vector3 FrenteDaCaminhonete()
        {
            var c = CaminhoneteDaFamilia();
            return c != null ? c.transform.forward : Vector3.forward;
        }

        // ------------------------------------------------------------------ a emboscada no caminho

        // (na tentativa nova) as armadilhas de antes saem, e a emboscada é armada de novo pela rua até o bunker
        void ArmarAEmboscada()
        {
            TirarAsArmadilhasDoAtaque();
            _cercaAcesa = false;
            _cercaDaEmboscada = 0;
            _tapetesJogados = 0;
            _proximaUltrapassagem = Time.time + 14f;
            Sobrevivente.PneusQueOTiroAindaFura = 1;
            RotaDaEmboscada = new List<Vector3>();
            var cm = ConstrucoesNoMundo.Instancia;
            if (cm == null || !PortaoDoBunker(out var portao)) return;
            RuaDaCasa(out var rua, out _, out _);
            // (28/11/2026, o teste: o PelaRua, cruzamento a cruzamento, se perdia a 277 m do portão; a busca pelas ruas acha
            // o caminho mais curto até a rua mais perto dele: LakewoodNaCena.Rotas.cs)
            var rota = PelasRuasAte(rua, portao, out float menor);
            if (rota.Count < 3) { Debug.Log("[Ataque] A emboscada: sem a estrada do mapa até o bunker; nada armado."); return; }
            RotaDaEmboscada = rota;
            float total = DistanciaNoCaminho(rota, rota.Count - 1);
            if (total < 200f) { Debug.Log($"[Ataque] A emboscada: a rua até o bunker tem só {total:0} m; nada armado."); return; }
            // (28/11/2026, o teste: a barricada caiu numa curva) cada ponto no trecho mais reto perto da distância pedida
            MetrosDosPregos = MaisReto(rota, Mathf.Min(PregosDepoisDaCasa, total * 0.3f), 40f, total);
            MetrosDasLatas = MaisReto(rota, Mathf.Max(total - LatasAntesDoBunker, total * 0.7f), 40f, total);
            MetrosDaBarricada = MaisReto(rota, (MetrosDosPregos + MetrosDasLatas) * 0.5f, 70f, total);
            PorOsTapetes(cm, rota, MetrosDosPregos, 1f, 3);
            PorABarricada(cm, rota, MetrosDaBarricada, -1f);
            PorAsLatas(cm, rota, MetrosDasLatas);
            PorOsTapetes(cm, rota, MetrosDasLatas + 7f, 1f, 3);
            Debug.Log($"[Ataque] A emboscada armada pela rua até o bunker ({total:0} m, a {menor:0} m do portão): os pregos a {MetrosDosPregos:0} m, "
                      + $"a barricada a {MetrosDaBarricada:0} m, as latas a {MetrosDasLatas:0} m ({_armadilhasDoAtaque.Count} armadilhas).");
        }

        // o ponto mais reto da rua perto da distância pedida (até 'raio' para cada lado): 25 m antes e 10 m depois dele na
        // mesma direção (quem vem vê a armadilha de longe), com um pouco de peso para ficar perto do pedido
        static float MaisReto(List<Vector3> rota, float alvo, float raio, float total)
        {
            float melhor = alvo, menor = float.MaxValue;
            for (float d = Mathf.Max(30f, alvo - raio); d <= Mathf.Min(total - 30f, alvo + raio); d += 6f)
            {
                if (!NoCaminho(rota, d - 25f, out _, out var antes) || !NoCaminho(rota, d + 10f, out _, out var depois)) continue;
                float nota = Vector3.Angle(antes, depois) + Mathf.Abs(d - alvo) * 0.15f;
                if (nota < menor) { menor = nota; melhor = d; }
            }
            return melhor;
        }

        void Guardar(ushort id)
        {
            if (id != 0) _armadilhasDoAtaque.Add(id);
        }

        // os tapetes atravessados numa mão da rua (1: a da direita de quem vem da casa; -1: a da esquerda), do meio para fora
        void PorOsTapetes(ConstrucoesNoMundo cm, List<Vector3> rota, float metros, float lado, int quantos)
        {
            if (!NoCaminho(rota, metros, out var p, out var rumo)) return;
            var r = Vector3.Cross(Vector3.up, rumo);
            float giro = GiroDe(rumo);   // (o comprimento do tapete, o X dele, atravessado)
            // (do meio da rua até a beira da mão: os tapetes de 1,2 m, quantos couberem, até o pedido)
            float meia = MeiaLarguraDaRua(p);
            for (int i = 0; i < quantos && 0.15f + 1.2f * i < meia; i++)
                Guardar(cm.MontarArmadilhaSemKit(Item.TapetePregos, p + r * (lado * (0.75f + 1.2f * i)), giro, ConstrucoesNoMundo.DonoDosRebeldes, 1, false));
        }

        // a barricada em chamas numa mão: duas estacas com as pontas para a casa e, 2,2 m antes, a cerca de fogo atravessada
        void PorABarricada(ConstrucoesNoMundo cm, List<Vector3> rota, float metros, float lado)
        {
            if (!NoCaminho(rota, metros, out var p, out var rumo)) return;
            var r = Vector3.Cross(Vector3.up, rumo);
            float pontasParaACasa = GiroDe(-rumo);
            Guardar(cm.MontarArmadilhaSemKit(Item.Estacas, p + r * (lado * 0.9f), pontasParaACasa, ConstrucoesNoMundo.DonoDosRebeldes, 1, false));
            Guardar(cm.MontarArmadilhaSemKit(Item.Estacas, p + r * (lado * 2.4f), pontasParaACasa, ConstrucoesNoMundo.DonoDosRebeldes, 1, false));
            // (o rastro da cerca vai para o +Z dela: do meio da rua para fora, na mão da barricada)
            _ondeDaCerca = p - rumo * 2.2f + r * (lado * 0.1f);
            _cercaDaEmboscada = cm.MontarArmadilhaSemKit(Item.CercaFogo, _ondeDaCerca, GiroDe(r * lado), ConstrucoesNoMundo.DonoDosRebeldes, 1, false);
            Guardar(_cercaDaEmboscada);
        }

        // as latas atravessadas na rua inteira (quatro barbantes de 1,6 m)
        void PorAsLatas(ConstrucoesNoMundo cm, List<Vector3> rota, float metros)
        {
            if (!NoCaminho(rota, metros, out var p, out var rumo)) return;
            var r = Vector3.Cross(Vector3.up, rumo);
            float giro = GiroDe(rumo);
            for (int i = 0; i < 4; i++)
                Guardar(cm.MontarArmadilhaSemKit(Item.AlarmeLatas, p + r * (-2.4f + 1.6f * i), giro, ConstrucoesNoMundo.DonoDosRebeldes, 1, false));
        }

        // a cada quarto de segundo da fuga: a barricada pega fogo quando a caminhonete chega perto
        void AcompanharAEmboscada(Carro c)
        {
            if (_cercaAcesa || _cercaDaEmboscada == 0 || c == null) return;
            if (Horizontal(c.transform.position - _ondeDaCerca) > FogoDaBarricada) return;
            _cercaAcesa = true;
            var cm = ConstrucoesNoMundo.Instancia;
            bool acendeu = cm != null && cm.AcenderCercaDeTeste(_cercaDaEmboscada);
            Debug.Log($"[Ataque] A barricada da emboscada {(acendeu ? "pegou fogo" : "não acendeu (a cerca sumiu)")}, com a caminhonete a {Horizontal(c.transform.position - _ondeDaCerca):0} m.");
        }

        /// <summary>Todas as armadilhas do ataque saem (o checkpoint, o fim da fase).</summary>
        void TirarAsArmadilhasDoAtaque()
        {
            if (_armadilhasDoAtaque.Count == 0) return;
            var cm = ConstrucoesNoMundo.Instancia;
            int n = cm != null ? cm.TirarArmadilhas(_armadilhasDoAtaque) : 0;
            if (n > 0) Debug.Log($"[Ataque] As armadilhas do ataque saíram: {n}.");
            _armadilhasDoAtaque.Clear();
            _cercaDaEmboscada = 0;
        }

        // (depois da fuga) as que ninguém vê (a mais de 60 m de todos) saem
        void TirarAsArmadilhasLonge()
        {
            if (_armadilhasDoAtaque.Count == 0) return;
            var cm = ConstrucoesNoMundo.Instancia;
            if (cm == null) { _armadilhasDoAtaque.Clear(); return; }
            var sair = new List<ushort>();
            var ainda = new List<ushort>();
            foreach (var c in cm.Copia())
            {
                if (!_armadilhasDoAtaque.Contains(c.id)) continue;
                if (GrupoDeSobreviventes.PertoDeUmJogador(c.pos) > 60f) sair.Add(c.id);
                else ainda.Add(c.id);
            }
            if (sair.Count > 0) cm.TirarArmadilhas(sair);
            _armadilhasDoAtaque.Clear();
            _armadilhasDoAtaque.AddRange(ainda);
        }

        // ------------------------------------------------------------------ os pregos jogados na pista

        // um carro dos rebeldes (do CuidarDoCarro): na reta, o mais perto passa na frente da caminhonete e joga os pregos
        void PassarNaFrente(CarroDosRebeldes cr, float agora)
        {
            var mot = cr.motorista;
            var c = CaminhoneteDaFamilia();
            if (mot == null || c == null || cr.carro == null || !_perseguicaoComecou || cr.desistiram) return;
            if (mot.Fase == MotoristaNpc.Manobra.NaFrente)
            {
                bool longe = mot.AFrenteDoAlvo >= PregosAFrente || (mot.AFrenteDoAlvo >= 18f && mot.TempoNaFase > 5f);
                if (longe && Mathf.Abs(mot.DeLadoDoAlvo) < 2.2f)
                {
                    JogarOsPregos(cr, c);
                    mot.Abrir();
                }
                return;
            }
            if (mot.Fase != MotoristaNpc.Manobra.Seguindo) return;
            if (_tapetesJogados >= TapetesJogadosNoMaximo || agora < _proximaUltrapassagem || agora < _proximaRetaConferida) return;
            // (só o carro mais perto dela)
            float meu = Horizontal(cr.carro.transform.position - c.transform.position);
            foreach (var outro in _carrosDosRebeldes)
                if (outro != cr && outro.carro != null && !outro.desceram && Horizontal(outro.carro.transform.position - c.transform.position) < meu) return;
            float v = c.Velocidade;
            if (v < 5f || v > mot.velocidadeMaxima + 3f) return;
            var f = NoPlano(c.transform.forward).normalized;
            var r = Vector3.Cross(Vector3.up, f);
            var rel = NoPlano(cr.carro.transform.position - c.transform.position);
            float atras = -Vector3.Dot(rel, f), deLado = Vector3.Dot(rel, r);
            if (atras < 4f || atras > 24f || Mathf.Abs(deLado) > 3.5f) return;
            if (PortaoDoBunker(out var portao) && Horizontal(c.transform.position - portao) < DesistemPertoDoBunker + 80f) return;
            _proximaRetaConferida = agora + 1f;
            if (BrutamonteAFrente(c)) return;   // (28/11/2026, a etapa 4: perto do Brutamonte, eles vêm atrás; LakewoodNaCena.Brutamonte.cs)
            if (!RetaAFrente(c.transform.position, f, 90f)) return;
            if (!mot.Ultrapassar(deLado > 0.8f ? 1f : -1f)) return;
            _proximaUltrapassagem = agora + 20f;
            Debug.Log($"[Ataque] Um carro dos rebeldes vai passar na frente da caminhonete ({atras:0} m atrás, a {v * 3.6f:0} km/h).");
        }

        // a rua à frente da caminhonete segue reta por tantos metros (cada trecho a menos de 20° da frente dela)?
        bool RetaAFrente(Vector3 de, Vector3 frente, float metros)
        {
            var rua = PelaRua(de, frente, metros);
            if (rua.Count < 3 || Horizontal(rua[0] - de) > 7f) return false;
            for (int i = 1; i < rua.Count; i++)
            {
                var trecho = NoPlano(rua[i] - rua[i - 1]);
                if (trecho.sqrMagnitude < 0.01f) continue;
                if (Vector3.Angle(trecho, frente) > 20f) return false;
            }
            return DistanciaNoCaminho(rua, rua.Count - 1) > metros * 0.8f;
        }

        // dois tapetes atrás do carro dos rebeldes, atravessados na mão da caminhonete
        void JogarOsPregos(CarroDosRebeldes cr, Carro c)
        {
            var cm = ConstrucoesNoMundo.Instancia;
            if (cm == null) return;
            var f = NoPlano(c.transform.forward).normalized;
            var r = Vector3.Cross(Vector3.up, f);
            var atras = cr.carro.transform.position - cr.carro.transform.forward * 3f;
            float giro = GiroDe(f);
            int antes = _armadilhasDoAtaque.Count;
            Guardar(cm.MontarArmadilhaSemKit(Item.TapetePregos, atras - r * 0.6f, giro, ConstrucoesNoMundo.DonoDosRebeldes, 1, false));
            Guardar(cm.MontarArmadilhaSemKit(Item.TapetePregos, atras + r * 0.6f, giro, ConstrucoesNoMundo.DonoDosRebeldes, 1, false));
            _tapetesJogados++;
            _mundoNaPerseguicao?.LegendaRpc("Capitão", "Pregos na pista! Desvia!", 3f);
            Debug.Log($"[Ataque] Um carro dos rebeldes jogou {_armadilhasDoAtaque.Count - antes} tapetes de pregos na pista, a {cr.motorista.AFrenteDoAlvo:0} m da caminhonete (a vez {_tapetesJogados}).");
        }
    }
}
