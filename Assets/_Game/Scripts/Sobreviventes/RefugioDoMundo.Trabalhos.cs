using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Os trabalhos dos recrutados (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8), no anfitrião:
    ///  - o coletor sai às 8 h e volta às 17 h (3% de morrer), com 2 a 4 sorteios (comida ou material) para o depósito;
    ///  - o explorador sai às 7 h e volta às 19 h (6%), e descobre um lugar: o acampamento da mata, o veículo do mapa, o carro
    ///    quebrado ou um lugar do mapa (o mais perto do núcleo de cada tipo, nesta ordem), com a marca "Explorador";
    ///  - o guarda não sai (o corpo fica no portão ou na torre: Sobrevivente.Refugio.cs);
    ///  - quem descansa colhe as hortas prontas e guarda o milho no depósito.
    /// A chance de morrer na volta sobe com a vida baixa (+4%) e o cansaço (+3%); com 25%, ele volta ferido (10 a 40 de vida).
    /// A troca de trabalho vale na próxima saída. Aqui também a troca pedida na conversa e a dispensa.
    /// </summary>
    public partial class RefugioDoMundo
    {
        const int HoraDoColetor = 8, VoltaDoColetor = 17, HoraDoExplorador = 7, VoltaDoExplorador = 19;
        const float MorteDoColetor = 0.03f, MorteDoExplorador = 0.06f;
        /// <summary>O explorador não marca a menos disto (m, no plano) de outra marca do mapa.</summary>
        const float LongeDeOutraMarca = 150f;
        const int LetrasDaMarca = 40;

        static readonly Item[] ComidasDaColeta = { Item.Comida, Item.Feijao, Item.Milho, Item.Sopa, Item.Carne };
        static readonly (Item item, int qtd)[] MateriaisDaColeta =
        {
            (Item.Madeira, 2), (Item.Sucata, 2), (Item.Pano, 1), (Item.Pregos, 5), (Item.Atadura, 2), (Item.Remedio, 1), (Item.Pilhas, 2),
        };

        // os lugares que os exploradores já descobriram ("V:qual", "C:carro:geração", "L:índice"; o save guarda)
        readonly List<string> _lugares = new List<string>();
        readonly HashSet<string> _lugaresSabidos = new HashSet<string>();
        readonly List<(Item item, int qtd)> _trazidos = new List<(Item, int)>();
        static readonly List<Construcao> _portoes = new List<Construcao>();

        /// <summary>Os lugares que os exploradores já descobriram (para o F1).</summary>
        internal int LugaresDescobertos => _lugares.Count;

        static bool PodeSair(in FichaNaRede f) => f.vida >= 40 && f.cansaco < 80;

        // a saída para a coleta ou a exploração: a ficha vai para Fora e o corpo (se houver) anda até o portão e some
        void Sair(ref FichaNaRede f, int h, int horas)
        {
            f.estado = (byte)EstadoDoRecrutado.Fora;
            f.voltaEm = h + horas;
            bool coletor = f.trabalho == (byte)TrabalhoDoRecrutado.Coletor;
            CorpoSaindo(f.id, false);
            Debug.Log($"[Recrutados] {NomeDaFicha(f)} saiu para {(coletor ? "coletar" : "explorar")} (volta às {((h + horas) % 24 + 24) % 24} h).");
        }

        // a volta (Fora → NaBase): a morte, o ferimento e o que ele traz ou descobre
        void Voltar(ref FichaNaRede f, int h)
        {
            var trabalho = (TrabalhoDoRecrutado)f.trabalho;
            bool explorador = trabalho == TrabalhoDoRecrutado.Explorador;
            string nome = NomeDaFicha(f);
            float chance = (explorador ? MorteDoExplorador : MorteDoColetor) + (f.vida < 60 ? 0.04f : 0f) + (f.cansaco >= 80 ? 0.03f : 0f);
            chance = Mathf.Max(0.01f, chance);
            bool garantida = MorteGarantida;
            MorteGarantida = false;
            bool morre = garantida || Random.value < chance;
            int ferido = 0;
            if (!morre && Random.value < 0.25f)
            {
                ferido = Random.Range(10, 41);
                if (f.vida <= ferido) morre = true;
                else f.vida = (byte)(f.vida - ferido);
            }
            string qual = explorador ? "explorador" : "coletor";
            if (morre)
            {
                f.estado = (byte)EstadoDoRecrutado.Morto;
                f.vida = 0;
                f.voltaEm = h;
                _fomeExata.Remove(f.id);
                (explorador ? _naoVoltaramDaExploracao : _naoVoltaramDaColeta).Add(nome);
                Debug.Log($"[Recrutados] {nome} morreu fora ({qual}, chance {chance * 100f:0}%{(garantida ? ", a morte garantida do F1" : "")}).");
                return;
            }
            f.estado = (byte)EstadoDoRecrutado.NaBase;
            f.voltaEm = h;
            if (_jogadorPerto) _chegando.Add(f.id);   // (com alguém perto, ele aparece chegando pela borda)
            string ferimento = ferido > 0 ? $", ferido em {ferido}" : "";
            if (explorador)
            {
                string texto = Descobrir(out bool marcou);
                if (texto == null) _semNovidade.Add(nome);
                else if (marcou)
                {
                    _quemExplorou.Add(nome);
                    _exploracoes.Add(texto);
                }
                else
                {
                    _quemAchou.Add(nome);
                    _achados.Add(texto);
                }
                Debug.Log($"[Recrutados] {nome} voltou da exploração{ferimento}: {(texto == null ? "sem novidade" : marcou ? $"marcou {texto}" : $"achou {texto} (sem marca nova)")}.");
                return;
            }
            if (trabalho != TrabalhoDoRecrutado.Coletor)
            {
                Debug.Log($"[Recrutados] {nome} voltou{ferimento} (o trabalho mudou enquanto ele estava fora).");
                return;
            }
            // a coleta: 2 a 4 sorteios, cada um comida (50%) ou material
            _trazidos.Clear();
            int sorteios = Random.Range(2, 5);
            for (int i = 0; i < sorteios; i++)
            {
                if (Random.value < 0.5f)
                {
                    var comida = ComidasDaColeta[Random.Range(0, ComidasDaColeta.Length)];
                    if (Itens.NoJogo(comida)) Somar(_trazidos, comida, Random.Range(1, 3));
                }
                else
                {
                    var (item, qtd) = MateriaisDaColeta[Random.Range(0, MateriaisDaColeta.Length)];
                    if (Itens.NoJogo(item)) Somar(_trazidos, item, qtd);
                }
            }
            string lista = _trazidos.Count > 0 ? ListaDeItens(_trazidos) : "nada que prestasse";
            int noChao = 0;
            foreach (var (item, qtd) in _trazidos)
            {
                int sobrou = GuardarNoDeposito(item, qtd);
                if (sobrou <= 0) continue;
                noChao += sobrou;
                LargarPertoDoNucleo(item, sobrou);
            }
            _quemColetou.Add(nome);
            _coletas.Add(lista);
            Debug.Log($"[Recrutados] {nome} voltou da coleta{ferimento}: {lista}{(noChao > 0 ? $" ({noChao} no chão: o depósito cheio ou nenhum)" : "")}.");
        }

        // as hortas prontas da área (quem descansa colhe): o milho vai para o depósito (o que não couber, para o chão)
        void ColherAsHortas()
        {
            ConstrucoesNoMundo.DoRefugio(Item.Horta, _camasOuHortas);
            int total = 0;
            foreach (var c in _camasOuHortas)
            {
                if (!ConstrucoesNoMundo.ColherAHorta(c.id, out int quantos) || quantos <= 0) continue;
                total += quantos;
                int sobrou = GuardarNoDeposito(Item.Milho, quantos);
                if (sobrou > 0) LargarPertoDoNucleo(Item.Milho, sobrou);
            }
            _camasOuHortas.Clear();
            if (total > 0) Debug.Log($"[Recrutados] As hortas foram colhidas: {Itens.ComNumero(Item.Milho, total)} para o depósito.");
        }

        readonly List<Construcao> _camasOuHortas = new List<Construcao>();

        // guarda no depósito do refúgio; devolve quantos não couberam (todos, sem depósito)
        int GuardarNoDeposito(Item item, int qtd)
        {
            var estantes = EstantesDoBunker.Instancia;
            ConstrucoesNoMundo.DepositosDoRefugio(_depositos);
            if (estantes == null || !estantes.IsSpawned || _depositos.Count == 0)
            {
                _noChaoSemDeposito = true;
                return qtd;
            }
            if (Itens.EmPilha(item))
            {
                estantes.GuardarNasEstantes(_depositos, item, qtd, 0, 0, out int sobrou);
                return Mathf.Clamp(sobrou, 0, qtd);
            }
            int resta = qtd;
            while (resta > 0 && estantes.GuardarNasEstantes(_depositos, item, -1, 0, 0)) resta--;
            return resta;
        }

        // o que não coube: no chão, 2,5 m na frente do núcleo (sem núcleo, no lugar do refúgio; sem os dois, perdido)
        void LargarPertoDoNucleo(Item item, int qtd)
        {
            var itens = ItensNoMundo.Instancia;
            if (itens == null || qtd <= 0) return;
            Vector3 ponto;
            if (ConstrucoesNoMundo.NucleoDoRefugio(out var n)) ponto = n.pos + Quaternion.Euler(0f, n.giro, 0f) * new Vector3(0f, 0f, 2.5f);
            else if (temRefugio) ponto = refugio;
            else return;
            if (Itens.EmPilha(item)) itens.Criar(item, ponto, 0f, qtd);
            else
                for (int i = 0; i < qtd; i++)
                {
                    var r = Random.insideUnitCircle * 0.6f;
                    itens.Criar(item, ponto + new Vector3(r.x, 0f, r.y), Random.Range(0f, 360f), -1);
                }
            Somar(_noChao, item, qtd);
        }

        // ------------------------------------------------------------------ o explorador

        /// <summary>
        /// No anfitrião: o lugar que o explorador descobre (o primeiro tipo que houver, o mais perto do núcleo): o acampamento
        /// da mata, o veículo do mapa, o carro quebrado (a vaga atual) e um lugar do mapa. O texto (null: nada para descobrir)
        /// e se a marca entrou no mapa.
        /// </summary>
        string Descobrir(out bool marcou)
        {
            marcou = false;
            Vector3 centro;
            if (ConstrucoesNoMundo.NucleoDoRefugio(out var n)) centro = n.pos;
            else if (temRefugio) centro = refugio;
            else return null;

            // 1. o acampamento da mata ainda não descoberto (o Descobrir dele põe a marca "Mata")
            var mata = AcampamentosDaMata.Instancia;
            if (mata != null && mata.Quantos > 0)
            {
                int melhor = -1;
                float menor = float.MaxValue;
                for (int a = 0; a < mata.Quantos; a++)
                {
                    var d = mata.Dados(a);
                    if (d.descoberto != 0 || d.estado == (byte)EstadoDaMata.Vazio) continue;
                    float dist = NoPlano(centro, d.centro);
                    if (dist >= menor) continue;
                    menor = dist;
                    melhor = a;
                }
                if (melhor >= 0)
                {
                    mata.Descobrir(melhor);
                    marcou = true;
                    return "um acampamento na mata";
                }
            }

            var lw = LakewoodNaCena.Instancia;
            // 2. um veículo do mapa que ainda não nasceu (o pos dele já está no mundo: o NaObra converte). Só na sobrevivência:
            //    na campanha, eles nunca nascem (o AcompanharOsVeiculosDoMapa é do modo), e a marca mentiria
            if (lw != null && MundoDeLakewood.Sobrevivencia)
            {
                var veiculos = lw.LugaresDosVeiculos;
                int postos = lw.VeiculosDoMapaPostos;
                int melhor = -1;
                float menor = float.MaxValue;
                for (int i = 0; veiculos != null && i < veiculos.Count; i++)
                {
                    var v = veiculos[i];
                    if ((postos & v.bit) != 0 || _lugaresSabidos.Contains($"V:{v.qual}")) continue;
                    float dist = NoPlano(centro, v.pos);
                    if (dist >= menor) continue;
                    menor = dist;
                    melhor = i;
                }
                if (melhor >= 0)
                {
                    var v = veiculos[melhor];
                    return Marcar($"V:{v.qual}", v.pos, $"Veículo: {v.onde}", out marcou);
                }
            }

            // 3. o carro quebrado na vaga de agora (a geração sobe quando ele muda de lugar: o do lugar novo é outro)
            var carros = CarrosQuebradosDoMundo.Instancia;
            if (carros != null && carros.IsSpawned)
            {
                int melhor = -1;
                float menor = float.MaxValue;
                Vector3 onde = default;
                for (int q = 0; q < carros.Quantos; q++)
                {
                    if (!carros.Pose(q, out var carro, out _, out _) || _lugaresSabidos.Contains(ChaveDoCarro(q))) continue;
                    float dist = NoPlano(centro, carro);
                    if (dist >= menor) continue;
                    menor = dist;
                    melhor = q;
                    onde = carro;
                }
                if (melhor >= 0) return Marcar(ChaveDoCarro(melhor), onde, "Carro quebrado (explorador)", out marcou);
            }

            // 3b. (11/12/2026, a Parte C, lote 1: o C5; o projeto, 13.5) a fazenda ainda não sabida mais perto do núcleo (a chave
            //     "P:Farm N" vai no save pelo lugaresDescobertos, como as outras)
            {
                string fazenda = SobreviventesDoMundo.FazendaDoExplorador(this, centro, out bool marcouAFazenda);
                if (fazenda != null)
                {
                    marcou = marcouAFazenda;
                    return fazenda;
                }
            }

            // 4. o lugar do mapa mais perto (o ponto está no espaço do mapa)
            var mapa = lw != null ? lw.Mapa : null;
            if (mapa != null && mapa.lugares != null)
            {
                int melhor = -1;
                float menor = float.MaxValue;
                Vector3 onde = default;
                for (int i = 0; i < mapa.lugares.Count; i++)
                {
                    var l = mapa.lugares[i];
                    if (l == null || string.IsNullOrEmpty(l.nome) || _lugaresSabidos.Contains($"L:{i}")) continue;
                    var w = OrigemDeLakewood.NoMundo(l.ponto);
                    var p = new Vector3(w.x, centro.y, w.y);
                    float dist = NoPlano(centro, p);
                    if (dist >= menor) continue;
                    menor = dist;
                    melhor = i;
                    onde = p;
                }
                if (melhor >= 0)
                {
                    var chao = lw.ChaoNoMundo;
                    if (chao != null) onde.y = chao.Altura(onde.x, onde.z);
                    return Marcar($"L:{melhor}", onde, mapa.lugares[melhor].nome, out marcou);
                }
            }
            return null;
        }

        string ChaveDoCarro(int q) => $"C:{q}:{(q >= 0 && q < geracoesDosCarros.Count ? geracoesDosCarros[q] : 0)}";

        static float NoPlano(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // (11/12/2026, a Parte C, lote 1) os lugares da Parte C descobertos pela chave "P:{Nome}" (a ação 2 do F1 Lugares e o
        // "descobrir ao entrar" do C5): a mesma marca do explorador
        internal string MarcarDescoberta(string chave, Vector3 pos, string texto, out bool marcou) => Marcar(chave, pos, texto, out marcou);
        internal bool Sabe(string chave) => _lugaresSabidos.Contains(chave);

        // o lugar fica descoberto; a marca "Explorador" entra no mapa, menos a 150 m de outra ou com o mapa no teto
        string Marcar(string chave, Vector3 pos, string texto, out bool marcou)
        {
            marcou = false;
            if (texto.Length > LetrasDaMarca) texto = texto.Substring(0, LetrasDaMarca);
            if (_lugaresSabidos.Add(chave)) _lugares.Add(chave);
            var mundo = MundoDeLakewood.Instancia;
            var marcas = mundo != null && mundo.IsSpawned ? mundo.Marcas : null;
            if (marcas == null) return texto;
            if (marcas.Count >= UI.MarcasDoMapa.MarcasNoMundo)
            {
                Debug.Log($"[Recrutados] O mapa está no teto de {UI.MarcasDoMapa.MarcasNoMundo} marcas: o explorador não marcou {texto}.");
                return texto;
            }
            for (int i = 0; i < marcas.Count; i++)
            {
                var m = marcas[i];
                if (m.tipo == UI.TipoDeMarca.Ping) continue;   // (o ping some sozinho)
                if (NoPlano(m.pos, pos) < LongeDeOutraMarca) return texto;
            }
            mundo.PorMarca(UI.TipoDeMarca.Anotacao, pos + Vector3.up * 1.5f, 3, texto, ulong.MaxValue, "Explorador");
            marcou = true;
            return texto;
        }

        // ------------------------------------------------------------------ a conversa (do SobreviventesDoMundo.Recrutados.cs)

        static string NomeDoTrabalho(TrabalhoDoRecrutado t) => t switch
        {
            TrabalhoDoRecrutado.Coletor => "coletor",
            TrabalhoDoRecrutado.Explorador => "explorador",
            TrabalhoDoRecrutado.Guarda => "guarda",
            _ => "descanso",
        };

        /// <summary>No anfitrião: o trabalho da ficha muda (vale na próxima saída). Devolve a resposta do recrutado.</summary>
        internal string MudarOTrabalho(ushort id, TrabalhoDoRecrutado trabalho)
        {
            var fichas = Fichas;
            int k = IndiceDaFicha(id);
            if (fichas == null || k < 0) return "...";
            var f = fichas[k];
            if (f.estado != (byte)EstadoDoRecrutado.NaBase) return "Agora não dá.";
            if (f.trabalho != (byte)trabalho)
            {
                f.trabalho = (byte)trabalho;
                fichas[k] = f;
            }
            if (_corpos.TryGetValue(id, out var corpo) && corpo != null) corpo.EhGuarda = trabalho == TrabalhoDoRecrutado.Guarda;
            Debug.Log($"[Recrutados] {NomeDaFicha(f)}: trabalho {NomeDoTrabalho(trabalho)}.");
            return trabalho switch
            {
                TrabalhoDoRecrutado.Coletor => "Certo. Saio às 8 e volto antes de escurecer.",
                TrabalhoDoRecrutado.Explorador => "Vou longe. Se eu não voltar, não venha atrás.",
                TrabalhoDoRecrutado.Guarda => "Ninguém passa sem eu ver. Eu durmo de dia.",
                _ => "Valeu. Eu estava precisando.",
            };
        }

        /// <summary>
        /// No anfitrião: o recrutado deixa o refúgio (a ficha sai da lista, sem virar Morto) e o corpo vai embora, para longe do
        /// núcleo. Só quem está na base. Falso: não saiu.
        /// </summary>
        internal bool Dispensar(ushort id)
        {
            var fichas = Fichas;
            int k = IndiceDaFicha(id);
            if (fichas == null || k < 0) return false;
            var f = fichas[k];
            if (f.estado != (byte)EstadoDoRecrutado.NaBase) return false;
            string nome = NomeDaFicha(f);
            fichas.RemoveAt(k);
            _fomeExata.Remove(id);
            _camaDe.Remove(id);
            _chegando.Remove(id);
            _aAparecer.Remove(id);
            CorpoSaindo(id, true);
            AvisarTodos($"{nome} deixou o refúgio.");
            Debug.Log($"[Recrutados] {nome} foi dispensado (ficha {id}; vagas {Ocupadas}/{Vagas}).");
            return true;
        }

        // o corpo da ficha sai andando (para o trabalho: até o portão ou a borda; dispensado: para longe do núcleo) e some
        void CorpoSaindo(ushort id, bool paraLonge)
        {
            if (!_corpos.TryGetValue(id, out var s)) return;
            _corpos.Remove(id);
            if (s == null || !s.IsSpawned || s.Morto) return;
            s.ComecarAPartir(PontoDeSaidaDoRefugio(s, paraLonge));
        }

        /// <summary>
        /// Para onde o corpo anda antes de sumir: o lado de fora do portão de toras mais perto (sem portão, a borda da área, na
        /// direção dele); dispensado, 60 m para longe do núcleo. (10/12/2026, o conserto da saída: como o PontoDeSaida do teste
        /// C6, o ponto da borda e o dos 60 m ficavam na altura do núcleo ou do corpo e, num morro, a mais de 5 m do NavMesh; o
        /// SetDestination falhava e o corpo ficava parado à vista, sem sumir. Agora os dois saem do SaidaPeloNavMesh, um raio
        /// pelo NavMesh a partir do corpo; o do portão, perto do portão, procura o NavMesh embaixo dele até 20 m.)
        /// </summary>
        /// <summary>O morador que partiu, chegou ao fim do caminho e ainda está à vista: segue para longe do núcleo (o Partir).</summary>
        internal static Vector3 PontoParaLongeDoRefugio(Sobrevivente s) => PontoDeSaidaDoRefugio(s, true);

        static Vector3 PontoDeSaidaDoRefugio(Sobrevivente s, bool paraLonge)
        {
            var p = s.transform.position;
            if (!ConstrucoesNoMundo.NucleoDoRefugio(out var n)) return PontoDeSaida(s);
            var dir = p - n.pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Quaternion.Euler(0f, s.FichaNaRede * 137.5f, 0f) * Vector3.forward;
            dir.Normalize();
            Vector3 alvo = n.pos + dir * (ConstrucoesNoMundo.RaioDoNucleo(n) + 8f);
            bool peloPortao = false;
            if (paraLonge) alvo = p + dir * 60f;
            else
            {
                ConstrucoesNoMundo.DoRefugio(Item.PortaoDeToras, _portoes);
                float menor = float.MaxValue;
                foreach (var g in _portoes)
                {
                    float d = (g.pos - p).sqrMagnitude;
                    if (d >= menor) continue;
                    var fora = g.pos - n.pos;
                    fora.y = 0f;
                    if (fora.sqrMagnitude < 0.01f) continue;
                    menor = d;
                    alvo = g.pos + fora.normalized * 4f;
                    peloPortao = true;
                }
                _portoes.Clear();
            }
            if (!peloPortao)
            {
                var rumo = alvo - p;
                rumo.y = 0f;
                float longe = rumo.magnitude;
                if (longe > 1f && SaidaPeloNavMesh(p, rumo / longe, longe, paraLonge ? 40f : longe - 2f, out var ponto)) return ponto;
            }
            if (NavMesh.SamplePosition(alvo, out var hit, 5f, NavMesh.AllAreas)) alvo = hit.position;
            else if (NavMesh.SamplePosition(alvo, out hit, 20f, NavMesh.AllAreas)
                     && new Vector2(hit.position.x - alvo.x, hit.position.z - alvo.z).sqrMagnitude < 4f * 4f) alvo = hit.position;
            return alvo;
        }

        // ------------------------------------------------------------------ o F1 (MenuDoDesenvolvedor.Refugio.Recrutados.cs, no anfitrião)

        /// <summary>F1 (a ação 60): n fichas NaBase com sementes novas (as roupas 0 e 3), sem origem; o refúgio fica fixo. Devolve quantas.</summary>
        internal int CriarRecrutadosDeTeste(int n)
        {
            var fichas = Fichas;
            if (fichas == null || !ConstrucoesNoMundo.NucleoDoRefugio(out _)) return 0;
            FixarORefugio();
            int criadas = 0;
            float agora = RegrasDaParteB.HorasAgora;
            for (int i = 0; i < n; i++)
            {
                ushort id = ProximoId();
                if (id == 0) break;
                int semente = Random.Range(1, int.MaxValue);
                // (o corpo de mulher ou de homem sai da semente no Vestir: o primeiro corpo acerta o mulher da ficha)
                fichas.Add(new FichaNaRede
                {
                    id = id, chave = new ChaveDoNpc { origem = OrigemDoNpc.Nenhuma, semente = semente }, semente = semente,
                    roupa = (byte)(i % 2 == 0 ? 0 : 3), arma = SobreviventesDoMundo.ArmaDoCivil(Combat.TipoDeArma.Pistola), branca = Item.Nada,
                    mulher = 0, origem = (byte)OrigemDoNpc.Nenhuma, prefere = (byte)RegrasDaParteB.PreferenciaDe(semente),
                    trabalho = (byte)TrabalhoDoRecrutado.Descanso, estado = (byte)EstadoDoRecrutado.NaBase,
                    fome = 70, cansaco = 20, vida = 100, voltaEm = agora,
                });
                criadas++;
            }
            Debug.Log($"[Recrutados] F1: {criadas} fichas de teste na base (vagas {Ocupadas}/{Vagas}).");
            return criadas;
        }

        /// <summary>F1 (a ação 65): quem está fora volta agora (a morte, o ferimento e o que traz, como na hora certa). Devolve quantos.</summary>
        internal int VoltarAgora()
        {
            var fichas = Fichas;
            if (fichas == null) return 0;
            int h = Mathf.FloorToInt(RegrasDaParteB.HorasAgora), voltaram = 0;
            for (int k = 0; k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.Fora) continue;
                f.voltaEm = h;
                Voltar(ref f, h);
                fichas[k] = f;
                voltaram++;
            }
            SoltarOsAvisos();
            return voltaram;
        }

        /// <summary>F1 (a ação 69): os coletores e os exploradores na base saem agora (sem esperar as 7 h e as 8 h). Devolve quantos.</summary>
        internal int SairAgora()
        {
            var fichas = Fichas;
            if (fichas == null) return 0;
            int h = Mathf.FloorToInt(RegrasDaParteB.HorasAgora), sairam = 0;
            for (int k = 0; k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.NaBase) continue;
                if (f.trabalho == (byte)TrabalhoDoRecrutado.Coletor) Sair(ref f, h, VoltaDoColetor - HoraDoColetor);
                else if (f.trabalho == (byte)TrabalhoDoRecrutado.Explorador) Sair(ref f, h, VoltaDoExplorador - HoraDoExplorador);
                else continue;
                fichas[k] = f;
                sairam++;
            }
            return sairam;
        }

        /// <summary>F1 (a ação 67): a fome de todas as fichas vivas vai a 0. Devolve quantas.</summary>
        internal int ZerarAFome()
        {
            var fichas = Fichas;
            if (fichas == null) return 0;
            int n = 0;
            for (int k = 0; k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado == (byte)EstadoDoRecrutado.Morto) continue;
                f.fome = 0;
                fichas[k] = f;
                _fomeExata[f.id] = 0f;
                n++;
            }
            return n;
        }
    }
}
