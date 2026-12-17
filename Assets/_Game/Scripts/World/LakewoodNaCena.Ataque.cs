using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.Vehicles;
using ZombieCityCleaner.Zombies;
using static ZombieCityCleaner.World.CampanhaDeLakewood;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// O ataque dos rebeldes (28/11/2026, a etapa 1 do Docs/26-O-Ataque-dos-Rebeldes.md, a pedido: "Quando terminamos a missão
    /// de arrumar a caminhonete, aparecem uns npcs gritando, o capitão já começa a falar. São eles, são eles, e a nossa
    /// missão principal muda para: sobreviva ao ataque... Nosso quadro quebrou, alguém morreu. A missão é fracassada e volta
    /// ao último checkpoint"). No anfitrião, na fase "Sobreviva ao ataque":
    ///  - <b>a tentativa</b>: com a caminhonete consertada na casa da família, os rebeldes do Cristian chegam a pé do fim da
    ///    rua (do lado de longe do bunker), gritando, e o Capitão avisa (a fala em cima dele e a legenda para todos);
    ///  - <b>a falha</b>: alguém caído, ou a caminhonete quebrada (sumiu, virada há 4 s ou com dois pneus furados): a tela "A
    ///    MISSÃO FALHOU" para todos (<see cref="AtaqueNaTela"/>) e, por baixo dela, o checkpoint: os rebeldes e os zumbis
    ///    recolhidos, a caminhonete consertada de novo na casa, todos de pé e curados ao lado dela, o Capitão junto. O save
    ///    no meio do ataque (ou a caminhonete longe da casa) também volta para lá;
    ///  - <b>a chegada</b>: a caminhonete consertada e o Capitão no pátio do bunker: a fuga acaba ("Conte ao Gus"), e o Gus
    ///    espera no pátio (<see cref="ConversaDoGus"/>). Os rebeldes que ficaram para trás saem quando ninguém está perto.
    /// Os carros dos rebeldes (a perseguição), os pregos e o Brutamonte vêm nas etapas 2, 3 e 4 (LakewoodNaCena.Perseguicao.cs,
    /// .Emboscada.cs e .Brutamonte.cs).
    /// </summary>
    public partial class LakewoodNaCena
    {
        /// <summary>O grupo dos rebeldes na identidade.</summary>
        public const ushort GrupoDosRebeldes = 64990;
        /// <summary>Quantos rebeldes a pé chegam na rua da casa (mais um por jogador a mais).</summary>
        const int RebeldesAPe = 4;
        /// <summary>Os rebeldes que ficaram para trás saem com todos os jogadores mais longe que isto (m).</summary>
        const float RebeldesLonge = 140f;

        /// <summary>
        /// O grito dos rebeldes na legenda, quando eles aparecem no fim da rua (a fala em cima da cabeça só se vê a até 35 m,
        /// e eles chegam a uns 50 m): um por tentativa, na ordem.
        /// </summary>
        static readonly string[] GritosDosRebeldes =
        {
            "É a caminhonete! Pega eles!", "O Cris quer essa caminhonete! Ninguém sai daqui!", "Cerca a rua! Não deixa sair!",
        };

        GrupoDeSobreviventes _rebeldes;
        bool _ataqueMontado, _rebeldesChegaram, _capitaoFalou, _segundaFala;
        float _ataqueDesde, _rebeldesEm, _falhaVistaEm = -1f, _proximaContaDoAtaque, _proximoPensarDosRebeldes, _viradaDesde = -1f,
              _semCaminhoneteNoAtaque = -1f, _levarAoCheckpointEm = -1f, _proximoRecolherNaFuga;
        Vector3 _checkpointPonto, _checkpointLado, _checkpointCaminhonete;

        /// <summary>Os rebeldes vivos agora (para os testes; -1 sem rebeldes).</summary>
        public int RebeldesVivos => _rebeldes != null ? _rebeldes.Vivos : -1;

        // (no AcompanharAMissao, no anfitrião, a cada quadro, com a fase "Sobreviva ao ataque")
        void AcompanharOAtaque(MundoDeLakewood m)
        {
            float agora = Time.time;
            if ((_rebeldes != null || _carrosDosRebeldes.Count > 0) && agora >= _proximoPensarDosRebeldes)
            {
                _proximoPensarDosRebeldes = agora + 0.2f;
                PensarOsRebeldes();
            }
            // (a ida de cada um ao checkpoint, depois de quem caiu já ter renascido)
            if (_levarAoCheckpointEm > 0f && agora >= _levarAoCheckpointEm)
            {
                _levarAoCheckpointEm = -1f;
                m.VoltarAoCheckpointRpc(_checkpointPonto, _checkpointLado, _checkpointCaminhonete);
            }
            if (m.Passo != FujaDoAtaque)
            {
                // (contar ao Gus) o Capitão volta ao posto do bunker; os rebeldes de longe saem
                MandarOCapitaoAoPosto();
                if (agora >= _proximaContaDoAtaque)
                {
                    _proximaContaDoAtaque = agora + 1f;
                    if (_rebeldes != null && GrupoDeSobreviventes.PertoDeUmJogador(_rebeldes.Centro) > RebeldesLonge) RecolherOsRebeldes(false);
                    // (28/11/2026, a etapa 2) os carros param de perseguir; os de longe saem
                    foreach (var cr in _carrosDosRebeldes) if (cr.motorista != null) cr.motorista.ativo = false;
                    RecolherOsCarrosLonge();
                    // (28/11/2026, a etapa 3) as armadilhas que ninguém vê saem; o tiro fura pneus sem limite de novo
                    TirarAsArmadilhasLonge();
                    Sobrevivente.PneusQueOTiroAindaFura = -1;
                    SoltarAAncoraLonge();   // (28/11/2026, a etapa 4: o NavMesh do lugar do Brutamonte)
                }
                return;
            }
            // a falha: a tela fica 3,5 s; depois, o checkpoint por baixo dela e a tentativa nova
            if (m.AtaqueFalhou)
            {
                if (_falhaVistaEm < 0f) _falhaVistaEm = agora;
                if (agora - _falhaVistaEm < 3.5f) return;
                _falhaVistaEm = -1f;
                MontarOCheckpoint();
                m.RecomecarOAtaque();
                ComecarATentativa(m);
                return;
            }
            if (!_ataqueMontado)
            {
                // (a primeira vez nesta partida: pelo conserto, a caminhonete está na casa e o grupo em volta; pelo save, ou com
                // ela longe dali, o checkpoint primeiro)
                _ataqueMontado = true;
                var c0 = CaminhoneteDaFamilia();
                var casa0 = CasaDaFamiliaNoMundo();
                bool prontos = c0 != null && Consertada(c0) && Horizontal(c0.transform.position - casa0) < 70f && AlguemPerto(casa0, 90f);
                if (!prontos) MontarOCheckpoint();
                m.ZerarOAtaque();
                Debug.Log($"[Ataque] A fase começou nesta partida {(prontos ? "pelo conserto (a caminhonete na casa)" : "pelo save, ou com a caminhonete longe da casa: o checkpoint primeiro")}.");
                ComecarATentativa(m);
            }
            // (28/11/2026, a etapa 4) o Brutamonte no caminho, a cada quadro: a batida não pode passar entre duas contas
            if (_cenaDoBruto != CenaDoBruto.Acabou) AcompanharOBrutamonte(m, CaminhoneteDaFamilia());
            if (agora < _proximaContaDoAtaque) return;
            _proximaContaDoAtaque = agora + 0.25f;
            if (!_rebeldesChegaram && agora >= _rebeldesEm) PorOsRebeldes(m);
            // (o grito dos rebeldes primeiro; quase 1 s depois, o Capitão: "São eles, são eles")
            if (_rebeldesChegaram && !_capitaoFalou && agora >= _rebeldesEm + 0.9f)
            {
                _capitaoFalou = true;
                if (_capitao != null) _capitao.Falar(Frase.SaoEles, true);
                m.LegendaRpc("Capitão", "São eles! São eles! Todo mundo na caminhonete, agora!", 4.5f);
            }
            if (_rebeldesChegaram && !_segundaFala && agora >= _rebeldesEm + 4.5f)
            {
                _segundaFala = true;
                m.LegendaRpc("Capitão", "Pro bunker! Eu cubro a traseira, não parem por nada!", 4f);
            }
            var c = CaminhoneteDaFamilia();
            // (28/11/2026, a etapa 2) os carros dos rebeldes, o rastro da caminhonete e a perseguição (LakewoodNaCena.Perseguicao.cs)
            AcompanharAPerseguicao(m, c);
            if (agora >= _proximoRecolherNaFuga)
            {
                _proximoRecolherNaFuga = agora + 1f;
                RecolherOsCarrosLonge();
                SoltarAAncoraLonge();   // (28/11/2026, a etapa 4)
            }
            // a falha (depois de 3 s da tentativa: o checkpoint ainda ajeitando tudo)
            if (agora - _ataqueDesde > 3f)
            {
                byte motivo = MotivoDaFalha(c, agora);
                if (motivo != MundoDeLakewood.FalhaNenhuma)
                {
                    m.FalharOAtaque(motivo);
                    return;
                }
            }
            // a chegada: a caminhonete consertada e o Capitão no pátio do bunker
            if (c != null && PortaoDoBunker(out var portao))
            {
                bool capitaoNoPatio = _capitao != null && Horizontal(_capitao.transform.position - portao) < 45f;
                bool caminhoneteNoPatio = Consertada(c) && Horizontal(c.transform.position - portao) < 45f;
                if (capitaoNoPatio && caminhoneteNoPatio && m.Concluir(FaseDaCampanha.SobrevivaAoAtaque, FujaDoAtaque))
                {
                    Debug.Log($"[Ataque] A caminhonete e o Capitão chegaram ao bunker (a tentativa {m.TentativaDoAtaque}); os rebeldes vivos: {RebeldesVivos}.");
                    m.LegendaRpc("Capitão", "Estamos dentro. O Gus precisa saber disso, agora.", 4f);
                }
            }
        }

        // por que a tentativa falhou (FalhaNenhuma: ainda não falhou)
        byte MotivoDaFalha(Carro c, float agora)
        {
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.Criado) continue;
                var vida = j.GetComponent<VidaJogador>();
                if (vida != null && vida.Caido.Value) return MundoDeLakewood.FalhaAlguemCaiu;
            }
            if (c == null)
            {
                if (_semCaminhoneteNoAtaque < 0f) _semCaminhoneteNoAtaque = agora;
                return agora - _semCaminhoneteNoAtaque > 3f ? MundoDeLakewood.FalhaCaminhonete : MundoDeLakewood.FalhaNenhuma;
            }
            _semCaminhoneteNoAtaque = -1f;
            if (c.Virado)
            {
                if (_viradaDesde < 0f) _viradaDesde = agora;
                if (agora - _viradaDesde > 4f) return MundoDeLakewood.FalhaVirada;
            }
            else _viradaDesde = -1f;
            // (o motor fervido apaga e não pega até esfriar: a decisão 1 do Docs/26)
            if (c.Fervendo) return MundoDeLakewood.FalhaFervida;
            // (com um pneu furado ela anda puxando para o lado; com dois, não dá mais: a decisão 1 do Docs/26)
            int furados = 0;
            var n = c.Pneus;
            for (int i = 0; i < PneusDoCarro.Quantas; i++) if (!n.Tem(i) || n.Furado(i)) furados++;
            return furados >= 2 ? MundoDeLakewood.FalhaPneus : MundoDeLakewood.FalhaNenhuma;
        }

        // a tentativa começa: os rebeldes chegam daqui a pouco, e o Capitão vem junto
        void ComecarATentativa(MundoDeLakewood m)
        {
            _ataqueDesde = Time.time;
            _rebeldesChegaram = false;
            _capitaoFalou = false;
            _segundaFala = false;
            _rebeldesEm = Time.time + 2.5f;
            _viradaDesde = -1f;
            _semCaminhoneteNoAtaque = -1f;
            PrepararAPerseguicao();   // (28/11/2026, a etapa 2: os carros dos rebeldes, LakewoodNaCena.Perseguicao.cs)
            ArmarAEmboscada();   // (28/11/2026, a etapa 3: os pregos, a barricada e as latas no caminho, LakewoodNaCena.Emboscada.cs)
            ArmarOBrutamonte();   // (28/11/2026, a etapa 4: o Brutamonte, a batida e a explosão, LakewoodNaCena.Brutamonte.cs)
            if (_capitao != null)
            {
                _capitao.escolta = true;
                if (_capitao.lider == null) _capitao.lider = PrimeiroJogador();
            }
            Debug.Log($"[Ataque] A tentativa {m.TentativaDoAtaque} do ataque dos rebeldes começou.");
        }

        static JogadorRede PrimeiroJogador()
        {
            JogadorRede melhor = null;
            foreach (var j in JogadorRede.Todos)
                if (j != null && j.Criado && (melhor == null || j.OwnerClientId < melhor.OwnerClientId)) melhor = j;
            return melhor;
        }

        // os rebeldes a pé no fim da rua da casa (do lado de longe do bunker, a 46–60 m da caminhonete, espalhados pela largura
        // da rua), gritando, já atrás do grupo. (28/11/2026, o teste: pelo meio da casa, eles nasciam no mato atrás das casas,
        // e ninguém os via chegar)
        void PorOsRebeldes(MundoDeLakewood m)
        {
            _rebeldesChegaram = true;
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm == null || sdm.prefab == null) return;
            RecolherOsRebeldes(true);
            var casa = CasaDaFamiliaNoMundo();
            // a rua: da caminhonete (o nariz para a garagem) uns 6 m para fora, e o rumo dela para o lado de longe do bunker
            // (eles vêm de lá, e a fuga é para o outro): LakewoodNaCena.Perseguicao.cs
            RuaDaCasa(out var rua, out var aoLongo, out var paraARua);
            int jogadores = 0;
            foreach (var j in JogadorRede.Todos) if (j != null && j.Criado) jogadores++;
            int n = RebeldesAPe + Mathf.Max(0, jogadores - 1);
            var g = new GrupoDeSobreviventes { cidade = -1, quantos = n };
            var rnd = new System.Random(5150 + m.TentativaDoAtaque * 31);
            var alvo = PrimeiroJogador();
            // (28/11/2026, a etapa 2: pela estrada do mapa, que faz curva; sem ela, em linha reta)
            var caminho = PelaRua(rua, aoLongo, 75f);
            for (int i = 0; i < n; i++)
            {
                float dist = 46f + i * 3.5f + (float)rnd.NextDouble() * 3f;
                float deLado = (i % 2 == 0 ? -1f : 1f) * (1f + (float)rnd.NextDouble() * 2.5f);
                var p = rua + aoLongo * dist + paraARua * deLado;
                if (NoCaminho(caminho, dist, out var naRua, out var rumo)) p = naRua + Vector3.Cross(Vector3.up, rumo) * deLado;
                if (!NavMesh.SamplePosition(p, out var hit, 8f, NavMesh.AllAreas)) continue;
                p = hit.position;
                var para = casa - p;
                float giro = Mathf.Atan2(para.x, para.z) * Mathf.Rad2Deg;
                // as armas: as de sucata dos civis (dois com o rifle, o resto com a pistola e a submetralhadora)
                var real = i < 2 ? TipoDeArma.Rifle : rnd.Next(3) == 0 ? TipoDeArma.Submetralhadora : TipoDeArma.Pistola;
                var arma = SobreviventesDoMundo.ArmaDoCivil(real);
                var go = Instantiate(sdm.prefab, p, Quaternion.Euler(0f, giro, 0f));
                var sob = go.GetComponent<Sobrevivente>();
                sob.Preparar(new IdentidadeDoSobrevivente   // (11/12/2026, a Parte C, lote 1: antes do Spawn, sem o aviso da NetworkVariable)
                {
                    semente = rnd.Next(), arma = arma, roupa = (byte)(rnd.Next(2) == 0 ? 0 : 3), grupo = GrupoDosRebeldes,
                    papel = i == 0 ? PapelDoSobrevivente.Lider : PapelDoSobrevivente.Busca, indice = (byte)i,
                });
                sob.grupo = g;
                SobreviventesDoMundo.Encher(sob, arma);
                go.GetComponent<NetworkObject>().Spawn(true);
                g.membros.Add(sob);
            }
            _rebeldes = g;
            var lider = g.Lider;
            if (lider != null)
            {
                lider.Falar(Frase.Rebeldes, true);
                if (alvo != null) g.Ver(alvo, alvo.transform.position, lider);
            }
            // (o grito na legenda; o Capitão responde quase 1 s depois, no AcompanharOAtaque)
            m.LegendaRpc("Rebelde", GritosDosRebeldes[(m.TentativaDoAtaque - 1) % GritosDosRebeldes.Length], 3.5f);
            Debug.Log($"[Ataque] Os rebeldes chegaram na rua da casa: {g.membros.Count} a pé, a uns 50 m (a tentativa {m.TentativaDoAtaque}).");
        }

        // os rebeldes a pé e as turmas que desceram dos carros (LakewoodNaCena.Perseguicao.cs)
        void PensarOsRebeldes()
        {
            if (_rebeldes != null) PensarOGrupo(_rebeldes);
            PensarAsTurmas();
        }

        // um grupo de rebeldes: ele pensa; sem inimigo, vai atrás de quem está a até 90 m
        static void PensarOGrupo(GrupoDeSobreviventes g)
        {
            g.Pensar();
            if (g.estado == EstadoDoGrupo.Combate) return;
            JogadorRede perto = null;
            float menor = 90f;
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.Criado || !j.AlvoValido) continue;
                float d = Vector3.Distance(j.transform.position, g.Centro);
                if (d < menor) { menor = d; perto = j; }
            }
            if (perto != null) g.Ver(perto, perto.transform.position, g.Lider);
        }

        // os rebeldes saem (os vivos; com 'todos', também os corpos: o checkpoint deixa a rua como antes)
        void RecolherOsRebeldes(bool todos)
        {
            var g = _rebeldes;
            if (g == null) return;
            // (uma cópia: quem sai da rede sai também da lista do grupo, no OnNetworkDespawn)
            foreach (var s in g.membros.ToArray())
            {
                if (s == null || (!todos && s.Morto)) continue;
                var no = s.GetComponent<NetworkObject>();
                if (no != null && no.IsSpawned) no.Despawn(true);
            }
            g.membros.Clear();
            _rebeldes = null;
        }

        // o checkpoint (o fim da Retome a Woodcreek): a rua sem os rebeldes e os zumbis da tentativa, a caminhonete consertada
        // de novo na entrada da garagem, todos de pé e curados ao lado dela, e o Capitão junto
        void MontarOCheckpoint()
        {
            RecolherOsRebeldes(true);
            RecolherOsCarros();   // (28/11/2026, a etapa 2: os carros dos rebeldes e as turmas deles)
            TirarAsArmadilhasDoAtaque();   // (28/11/2026, a etapa 3: a tentativa nova arma de novo)
            LimparACenaDoBrutamonte();   // (28/11/2026, a etapa 4: o Brutamonte sai com os outros zumbis, logo abaixo)
            var zm = ZombieManager.Instancia;
            if (zm != null) zm.RecolherTodos();
            if (!LugarDaCaminhoneteNaCasa(out var lugar, out float giro))
            {
                lugar = _caminhoneteNaCasa;
                giro = _giroNaCasa;
            }
            var frente = Quaternion.Euler(0f, giro, 0f);
            var lado = frente * Vector3.right;
            var aoLado = lugar + lado * 2.4f - frente * Vector3.forward * 1.2f;
            if (NavMesh.SamplePosition(aoLado, out var hit, 3f, NavMesh.AllAreas)) aoLado = hit.position;
            // o Capitão desce da caçamba antes de a caminhonete sair (senão, sem o carro, ele volta ao posto do bunker)
            if (_capitao != null && _capitao.NaCacamba) _capitao.DescerDaCacamba(aoLado);
            var c = CriarACaminhoneteConsertada(lugar, giro);
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null) continue;
                var vida = j.GetComponent<VidaJogador>();
                if (vida == null) continue;
                if (vida.Caido.Value) vida.RenascerAgora();
                else
                {
                    vida.Vida.Value = vida.vidaMaxima;
                    vida.SararTudo();
                    vida.AcalmarTudo();
                }
            }
            // (cada um vai ao lado dela meio segundo depois: quem caiu renasce antes na cama ou no ponto de nascimento)
            _checkpointPonto = lugar + lado * 2.6f + frente * Vector3.forward * 1.5f;
            _checkpointLado = -(frente * Vector3.forward);
            _checkpointCaminhonete = lugar;
            _levarAoCheckpointEm = Time.time + 0.6f;
            if (_capitao != null)
            {
                _capitao.posto = aoLado;
                _capitao.VoltarAoPosto();
                _capitao.escolta = true;
                _capitao.lider = PrimeiroJogador();
            }
            Debug.Log($"[Ataque] O checkpoint: a caminhonete consertada na casa ({(c != null ? SetorDe(lugar) : "sem o prefab")}), todos curados.");
        }

        // no anfitrião: a caminhonete da família consertada no lugar dela na casa (a de antes, se havia, sai)
        Carro CriarACaminhoneteConsertada(Vector3 lugar, float giro)
        {
            if (caminhonete == null) return null;
            foreach (var c in Carro.Todos.ToArray())
                if (c != null && c.IsSpawned && c.name.StartsWith(caminhonete.name)) c.NetworkObject.Despawn(true);
            _caminhoneteDoDia = null;
            _caminhoneteNaCasa = lugar;
            _giroNaCasa = giro;
            _temCaminhoneteNaCasa = true;
            var nova = Instantiate(caminhonete, lugar, Quaternion.Euler(0f, giro, 0f));
            nova.name = caminhonete.name;
            var carro = nova.GetComponent<Carro>();
            // (o prefab sorteia peças gastas e um pneu vazio: arrumada de fábrica, como logo depois do conserto, com 60% no tanque)
            if (carro != null)
            {
                carro.ArrumadoDeFabrica();
                carro.combustivel = 0.6f;
            }
            nova.GetComponent<NetworkObject>().Spawn(true);
            return carro;
        }

        // fora da fuga do ataque: o Capitão volta ao posto do bunker (como no fim da Retome a Woodcreek)
        void MandarOCapitaoAoPosto()
        {
            if (_capitao == null || _postoDoCapitao == Vector3.zero) return;
            if (!_capitao.escolta && _capitao.posto == _postoDoCapitao) return;
            _capitao.escolta = false;
            _capitao.lider = null;
            _capitao.posto = _postoDoCapitao;
            _capitao.giroDoPosto = _giroDoPostoDoCapitao;
        }

        // fora da fase do ataque (o fim dela, ou o F1): tudo dela sai
        void LimparOAtaque()
        {
            if (_rebeldes != null) RecolherOsRebeldes(false);
            _ataqueMontado = false;
            _falhaVistaEm = -1f;
            _levarAoCheckpointEm = -1f;
            if (_cenaDoBruto != CenaDoBruto.Acabou || _ancorado) LimparACenaDoBrutamonte();   // (28/11/2026, a etapa 4)
            // (28/11/2026, a etapa 2) os carros dos rebeldes param e saem quando ninguém está perto (não vão no save: o nome
            // deles não é o de um veículo do terreiro, LakewoodNaCena.QualDoCarro)
            if ((_carrosDosRebeldes.Count > 0 || _armadilhasDoAtaque.Count > 0) && Time.time >= _proximaContaDoAtaque)
            {
                _proximaContaDoAtaque = Time.time + 1f;
                foreach (var cr in _carrosDosRebeldes) if (cr.motorista != null) cr.motorista.ativo = false;
                RecolherOsCarrosLonge();
                TirarAsArmadilhasLonge();   // (28/11/2026, a etapa 3: as armadilhas do ataque, quando ninguém as vê)
            }
            Sobrevivente.PneusQueOTiroAindaFura = -1;
        }
    }
}
