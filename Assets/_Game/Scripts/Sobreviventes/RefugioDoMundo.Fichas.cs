using System.Collections.Generic;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O tique dos recrutados (10/12/2026, a Parte B do Docs/32: a etapa 8, o M8), no anfitrião, com a Parte B ligada. A
    /// ficha é a verdade (o corpo é só a vista dela, RefugioDoMundo.Corpos.cs). A cada hora inteira do jogo, cada ficha:
    ///  - Indo: chega na hora marcada (NaBase);
    ///  - Fora: volta na hora marcada (RefugioDoMundo.Trabalhos.cs: a morte, o ferimento, o que traz ou descobre);
    ///  - NaBase: a fome cai 1,25 por hora (a conta exata fica na memória), o cansaço sobe 4 acordado e cai 12 numa cama ou 6
    ///    no chão dormindo, a vida volta 2 por hora com a fome em 50 ou mais (6 com a enfermaria) e cai 5 com a fome em 0;
    ///    com a fome abaixo de 50, come uma unidade do depósito (o milho primeiro, depois a de menor fome);
    ///  - Morto: sai da lista 7 dias depois.
    /// Sem núcleo, só as chegadas e as voltas rodam (e o aviso, uma vez por dia). Os avisos de várias horas saem juntos, por
    /// tipo. O save das fichas (aplicado no primeiro tique, juntando as fichas novas desta sessão) também fica aqui.
    /// </summary>
    public partial class RefugioDoMundo
    {
        const float FomePorHora = 1.25f;
        const int CansacoAcordado = 4, CansacoNaCama = 12, CansacoNoChao = 6, DescansoAMais = 2;
        const int VidaComFome = 2, VidaComEnfermaria = 6, VidaSemComida = 5;
        /// <summary>A fome abaixo disto: come (se houver comida no depósito).</summary>
        const float FomeDeComer = 50f;
        /// <summary>A ficha Morto sai da lista depois disto (h).</summary>
        const float HorasDeMorto = 24f * 7f;
        /// <summary>No máximo isto de horas por chamada (o dormir pula muitas de uma vez; o resto roda no segundo seguinte).</summary>
        const int HorasPorChamada = 48;

        /// <summary>F1 (a ação 66, no anfitrião): a próxima volta de coleta ou de exploração morre.</summary>
        internal static bool MorteGarantida;

        // a última hora inteira que rodou (int.MinValue: ainda nenhuma; a primeira chamada só marca a de agora)
        int _ultimaHora = int.MinValue;
        float _proximoSegundo, _proximoGrupo;
        // a fome de verdade (o byte da ficha é o arredondado: 1,25 por hora não cabe nele)
        readonly Dictionary<ushort, float> _fomeExata = new Dictionary<ushort, float>();
        // as camas desta hora: a ficha → o índice em _camas (as fichas que dormem, pela ordem do id, pegam na ordem da lista)
        readonly Dictionary<ushort, int> _camaDe = new Dictionary<ushort, int>();
        readonly List<Construcao> _camas = new List<Construcao>();
        readonly List<int> _ordem = new List<int>();
        // os avisos de no máximo uma vez por dia do jogo
        int _diaSemBase = int.MinValue, _diaSemComida = int.MinValue, _diaComFome = int.MinValue, _diaDoComFome;
        // o NetworkManager em que o fim da rede está sendo ouvido (o estado do M8 volta ao começo no fim da partida)
        NetworkManager _redeOuvida;

        // ------------------------------------------------------------------ a ficha (em qualquer máquina: a lista é de rede)

        /// <summary>O índice da ficha com este id na lista de rede, ou -1.</summary>
        internal int IndiceDaFicha(int id)
        {
            var fichas = Fichas;
            if (fichas == null || id <= 0) return -1;
            for (int i = 0; i < fichas.Count; i++)
                if (fichas[i].id == id) return i;
            return -1;
        }

        /// <summary>A ficha com este id (falso: não há).</summary>
        internal bool Ficha(int id, out FichaNaRede ficha)
        {
            int k = IndiceDaFicha(id);
            ficha = k >= 0 ? Fichas[k] : default;
            return k >= 0;
        }

        /// <summary>O nome de quem tem a ficha (o mesmo do corpo: a semente e o corpo de mulher ou de homem).</summary>
        internal static string NomeDaFicha(in FichaNaRede f) => NomesDosNpcs.Nome(f.semente, f.mulher != 0);

        /// <summary>Quem dorme nesta hora do dia: todos das 22 h às 6 h; o guarda, das 10 h às 18 h (de noite ele vigia).</summary>
        internal static bool DormeAgora(TrabalhoDoRecrutado trabalho, float horaDoDia) =>
            trabalho == TrabalhoDoRecrutado.Guarda ? horaDoDia >= 10f && horaDoDia < 18f : horaDoDia >= 22f || horaDoDia < 6f;

        /// <summary>No anfitrião: a cama do morador nesta hora (falso: dorme no chão, ou não dorme agora).</summary>
        internal bool CamaDoMorador(int id, out Construcao cama)
        {
            cama = default;
            if (id <= 0 || !_camaDe.TryGetValue((ushort)id, out int c) || c < 0 || c >= _camas.Count) return false;
            cama = _camas[c];
            return true;
        }

        // ------------------------------------------------------------------ o tique (no anfitrião, ligado)

        partial void TiqueDosRecrutados(float agora)
        {
            OuvirOFimDaRede();
            if (_recrutadosDoSave != null) AplicarOsRecrutados();
            if (Fichas == null) return;
            AparecerUmCorpo();   // (a fila dos corpos: um por quadro)
            if (agora >= _proximoGrupo)
            {
                // o estado de combate do grupo do refúgio vence em 30 s, como nos outros grupos (e os invasores do F1 andam)
                _proximoGrupo = agora + 0.2f;
                _grupoDoRefugio.Pensar();
                PensarOsInvasores(agora);
            }
            if (agora < _proximoSegundo) return;
            _proximoSegundo = agora + 1f;
            AsHoras();
            OsCorpos();
        }

        // as horas inteiras novas desde a última (no máximo 48 por chamada); o relógio que voltou só marca a de agora
        void AsHoras()
        {
            int hora = Mathf.FloorToInt(RegrasDaParteB.HorasAgora);
            if (_ultimaHora == int.MinValue || _ultimaHora > hora)
            {
                _ultimaHora = hora;
                return;
            }
            if (_ultimaHora == hora) return;
            VidaDosCorposNasFichas();
            for (int n = 0; _ultimaHora < hora && n < HorasPorChamada; n++)
            {
                _ultimaHora++;
                UmaHora(_ultimaHora);
            }
            VidaDasFichasNosCorpos();
            SoltarOsAvisos();
        }

        /// <summary>No anfitrião (o F1, as ações 61 e 62): roda n horas a partir da de agora, sem mexer no relógio.</summary>
        internal void PassarHoras(int n)
        {
            if (Fichas == null || n <= 0) return;
            int hora = Mathf.FloorToInt(RegrasDaParteB.HorasAgora);
            VidaDosCorposNasFichas();
            for (int k = 1; k <= n; k++) UmaHora(hora + k);
            VidaDasFichasNosCorpos();
            SoltarOsAvisos();
        }

        // uma hora inteira do jogo (h: as horas absolutas) para todas as fichas, pela ordem do id
        void UmaHora(int h)
        {
            InvasaoNoPapel(h);   // (11/12/2026, a Parte C, lote 2: a invasão no papel pendente; antes do "sem fichas", que sai cedo)
            var fichas = Fichas;
            if (fichas == null || fichas.Count == 0) return;
            bool temBase = ConstrucoesNoMundo.NivelDoRefugio() > 0;
            int horaDoDia = ((h % 24) + 24) % 24;
            int dia = Mathf.FloorToInt(h / 24f);
            if (temBase) DistribuirAsCamas(horaDoDia);
            else _camaDe.Clear();
            bool enfermaria = temBase && ConstrucoesNoMundo.TemNoRefugio(Item.Enfermaria);
            bool colher = false;
            int vivos = 0;
            _comeram.Clear();
            OrdenarPorId(fichas);
            for (int o = 0; o < _ordem.Count; o++)
            {
                int k = _ordem[o];
                var f = fichas[k];
                var antes = f;
                switch ((EstadoDoRecrutado)f.estado)
                {
                    case EstadoDoRecrutado.Indo:
                        if (h >= f.voltaEm) Chegar(ref f);
                        break;
                    case EstadoDoRecrutado.Fora:
                        if (h >= f.voltaEm) Voltar(ref f, h);
                        break;
                    case EstadoDoRecrutado.NaBase:
                        if (temBase) Viver(ref f, h, horaDoDia, dia, enfermaria, ref colher);
                        break;
                }
                if (f.estado != (byte)EstadoDoRecrutado.Morto) vivos++;
                if (!f.Equals(antes)) fichas[k] = f;
            }
            // os mortos há mais de 7 dias saem da lista
            for (int k = fichas.Count - 1; k >= 0; k--)
            {
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.Morto || h - f.voltaEm <= HorasDeMorto) continue;
                _fomeExata.Remove(f.id);
                fichas.RemoveAt(k);
            }
            if (!temBase && vivos > 0 && dia != _diaSemBase)
            {
                _diaSemBase = dia;
                _avisosSoltos.Add("Os moradores do refúgio estão sem base: monte o núcleo de novo.");
            }
            if (colher) ColherAsHortas();
            if (_comeram.Length > 0) Debug.Log($"[Recrutados] Dia {dia}, {horaDoDia} h: {_comeram} (comida no depósito: {ComidaNoDeposito()}).");
        }

        // os índices da lista pela ordem do id (a lista tem no máximo uns 16 vivos e os mortos da semana)
        void OrdenarPorId(NetworkList<FichaNaRede> fichas)
        {
            _ordem.Clear();
            for (int k = 0; k < fichas.Count; k++)
            {
                int i = _ordem.Count;
                ushort id = fichas[k].id;
                while (i > 0 && fichas[_ordem[i - 1]].id > id) i--;
                _ordem.Insert(i, k);
            }
        }

        // as camas dos moradores (a regra do M7: menos a de renascer de cada jogador), na ordem da lista, para quem dorme agora
        void DistribuirAsCamas(int horaDoDia)
        {
            _camaDe.Clear();
            var fichas = Fichas;
            ConstrucoesNoMundo.CamasDosMoradores(_camas);
            if (fichas == null || _camas.Count == 0) return;
            OrdenarPorId(fichas);
            int c = 0;
            for (int o = 0; o < _ordem.Count && c < _camas.Count; o++)
            {
                var f = fichas[_ordem[o]];
                if (f.estado != (byte)EstadoDoRecrutado.NaBase || !DormeAgora((TrabalhoDoRecrutado)f.trabalho, horaDoDia)) continue;
                _camaDe[f.id] = c++;
            }
        }

        // quem chegou de viagem (o convite): agora mora no refúgio
        void Chegar(ref FichaNaRede f)
        {
            f.estado = (byte)EstadoDoRecrutado.NaBase;
            FixarORefugio();
            if (_jogadorPerto) _chegando.Add(f.id);   // (com alguém perto, ele aparece chegando pela borda)
            string nome = NomeDaFicha(f);
            _chegaram.Add(nome);
            Debug.Log($"[Recrutados] {nome} chegou ao refúgio (ficha {f.id}, {Origem(f.chave)}).");
        }

        // uma hora de quem está na base (com núcleo): a saída para o trabalho, a fome, o cansaço, a vida e a comida
        void Viver(ref FichaNaRede f, int h, int horaDoDia, int dia, bool enfermaria, ref bool colher)
        {
            var trabalho = (TrabalhoDoRecrutado)f.trabalho;
            if (trabalho == TrabalhoDoRecrutado.Coletor && horaDoDia == HoraDoColetor && PodeSair(f))
            {
                Sair(ref f, h, VoltaDoColetor - HoraDoColetor);
                return;
            }
            if (trabalho == TrabalhoDoRecrutado.Explorador && horaDoDia == HoraDoExplorador && PodeSair(f))
            {
                Sair(ref f, h, VoltaDoExplorador - HoraDoExplorador);
                return;
            }
            string nome = NomeDaFicha(f);
            bool dorme = DormeAgora(trabalho, horaDoDia);
            // a fome exata vale enquanto bate com a da ficha (o F1 ou o save podem ter mudado a ficha)
            float fome = _fomeExata.TryGetValue(f.id, out float exata) && Mathf.RoundToInt(exata) == f.fome ? exata : f.fome;
            float antes = fome;
            fome = Mathf.Max(0f, fome - FomePorHora);
            int cansaco = f.cansaco;
            if (dorme) cansaco -= _camaDe.ContainsKey(f.id) ? CansacoNaCama : CansacoNoChao;
            else
            {
                cansaco += CansacoAcordado;
                if (trabalho == TrabalhoDoRecrutado.Descanso)
                {
                    cansaco -= DescansoAMais;
                    colher = true;   // (quem descansa acordado colhe as hortas prontas)
                }
            }
            if (fome < FomeDeComer)
            {
                if (TirarComida(out var comida))
                {
                    var loot = Itens.Loot(comida);
                    fome = Mathf.Min(100f, fome + (loot != null ? loot.fome : 0f));
                    if (_comeram.Length > 0) _comeram.Append("; ");
                    _comeram.Append(nome).Append(" comeu ").Append(Itens.ComNumero(comida, 1));
                }
                else if (dia != _diaSemComida)
                {
                    _diaSemComida = dia;
                    _avisosSoltos.Add("Não tem comida no depósito do refúgio: os moradores estão com fome.");
                    Debug.Log($"[Recrutados] {nome} quis comer e o depósito do refúgio está sem comida.");
                }
            }
            int vida = f.vida;
            if (fome >= FomeDeComer) vida += enfermaria ? VidaComEnfermaria : VidaComFome;
            if (fome <= 0f) vida -= VidaSemComida;
            if (antes >= 20f && fome < 20f && dia != _diaComFome)
            {
                _diaDoComFome = dia;   // (o dia só fecha quando o aviso sai: os de uma mesma hora vão juntos)
                _comFome.Add(nome);
            }
            f.fome = (byte)Mathf.Clamp(Mathf.RoundToInt(fome), 0, 100);
            _fomeExata[f.id] = fome;
            f.cansaco = (byte)Mathf.Clamp(cansaco, 0, 100);
            if (vida <= 0)
            {
                f.vida = 0;
                f.estado = (byte)EstadoDoRecrutado.Morto;
                f.voltaEm = h;
                _fomeExata.Remove(f.id);
                _morreramDeFome.Add(nome);
                Debug.Log($"[Recrutados] {nome} morreu de fome no refúgio (ficha {f.id}).");
                return;
            }
            f.vida = (byte)Mathf.Min(100, vida);
        }

        /// <summary>
        /// No anfitrião: tira uma unidade de comida dos depósitos do refúgio (a regra da seção 8.3: o milho primeiro, depois a de
        /// menor fome) e diz qual era. Falso: não há comida.
        /// </summary>
        bool TirarComida(out Item comida)
        {
            comida = Item.Nada;
            var estantes = EstantesDoBunker.Instancia;
            if (estantes == null || !estantes.IsSpawned) return false;
            ConstrucoesNoMundo.DepositosDoRefugio(_depositos);
            if (_depositos.Count == 0) return false;
            var lista = estantes.Guardados;
            int melhor = -1;
            float menor = float.MaxValue;
            bool milho = false;
            for (int k = 0; k < lista.Count; k++)
            {
                var g = lista[k];
                if (g.estante < ConstrucoesNoMundo.BaseDosDepositos || !_depositos.Contains(g.estante) || !EhComidaDoRefugio(g.item)) continue;
                if (g.item == Item.Milho)
                {
                    if (!milho)
                    {
                        milho = true;
                        melhor = k;
                    }
                    continue;
                }
                if (milho) continue;
                var loot = Itens.Loot(g.item);
                float f = loot != null ? loot.fome : 0f;
                if (f < menor)
                {
                    menor = f;
                    melhor = k;
                }
            }
            if (melhor < 0) return false;
            var tirado = lista[melhor];
            comida = tirado.item;
            // (o qtd da comida é a contagem da pilha; o Itens.Quantos lê como o TirarOItem)
            int tem = Itens.Quantos(tirado.item, tirado.qtd);
            if (tem > 1)
            {
                tirado.qtd = (ushort)(tem - 1);
                lista[melhor] = tirado;
            }
            else lista.RemoveAt(melhor);
            return true;
        }

        // ------------------------------------------------------------------ a vida: o corpo e a ficha

        // antes das horas (e do save): a vida dos corpos no mundo volta para as fichas
        void VidaDosCorposNasFichas()
        {
            var fichas = Fichas;
            if (fichas == null || _corpos.Count == 0) return;
            foreach (var kv in _corpos)
            {
                var s = kv.Value;
                if (s == null || !s.IsSpawned || s.Morto) continue;
                int k = IndiceDaFicha(kv.Key);
                if (k < 0) continue;
                var f = fichas[k];
                if (f.estado != (byte)EstadoDoRecrutado.NaBase) continue;
                byte vida = (byte)Mathf.Clamp(Mathf.CeilToInt(s.vida), 1, 100);
                if (f.vida == vida) continue;
                f.vida = vida;
                fichas[k] = f;
            }
        }

        // depois das horas: a vida das fichas (a que voltou com a comida e a enfermaria) vai para os corpos
        void VidaDasFichasNosCorpos()
        {
            if (_corpos.Count == 0) return;
            foreach (var kv in _corpos)
            {
                var s = kv.Value;
                if (s == null || !s.IsSpawned || s.Morto || !Ficha(kv.Key, out var f) || f.estado != (byte)EstadoDoRecrutado.NaBase) continue;
                s.vida = Mathf.Clamp(f.vida, 1, 100);
            }
        }

        // ------------------------------------------------------------------ os avisos (juntos por tipo)

        readonly List<string> _chegaram = new List<string>(), _comFome = new List<string>(), _morreramDeFome = new List<string>();
        readonly List<string> _semNovidade = new List<string>(), _naoVoltaramDaColeta = new List<string>(), _naoVoltaramDaExploracao = new List<string>();
        readonly List<string> _coletas = new List<string>(), _quemColetou = new List<string>();
        readonly List<string> _exploracoes = new List<string>(), _quemExplorou = new List<string>();
        readonly List<string> _achados = new List<string>(), _quemAchou = new List<string>();
        readonly List<string> _avisosSoltos = new List<string>();
        readonly List<(Item item, int qtd)> _noChao = new List<(Item, int)>();
        bool _noChaoSemDeposito;
        readonly StringBuilder _comeram = new StringBuilder();

        void SoltarOsAvisos()
        {
            if (_chegaram.Count > 0) AvisarTodos(_chegaram.Count == 1 ? $"{_chegaram[0]} chegou ao refúgio." : $"{Juntar(_chegaram)} chegaram ao refúgio.");
            if (_quemColetou.Count == 1) AvisarTodos($"{_quemColetou[0]} voltou da coleta: {_coletas[0]}.");
            else if (_quemColetou.Count > 1)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < _quemColetou.Count; i++) sb.Append(i > 0 ? "; " : "").Append(_quemColetou[i]).Append(" (").Append(_coletas[i]).Append(')');
                AvisarTodos($"{_quemColetou.Count} moradores voltaram da coleta: {sb}.");
            }
            if (_quemExplorou.Count == 1) AvisarTodos($"{_quemExplorou[0]} voltou da exploração e marcou no mapa: {_exploracoes[0]}.");
            else if (_quemExplorou.Count > 1) AvisarTodos($"{Juntar(_quemExplorou)} voltaram da exploração e marcaram no mapa: {string.Join("; ", _exploracoes)}.");
            if (_quemAchou.Count == 1) AvisarTodos($"{_quemAchou[0]} voltou da exploração e achou: {_achados[0]}.");
            else if (_quemAchou.Count > 1) AvisarTodos($"{Juntar(_quemAchou)} voltaram da exploração e acharam: {string.Join("; ", _achados)}.");
            if (_semNovidade.Count > 0) AvisarTodos(_semNovidade.Count == 1 ? $"{_semNovidade[0]} voltou sem novidade." : $"{Juntar(_semNovidade)} voltaram sem novidade.");
            if (_naoVoltaramDaColeta.Count > 0)
                AvisarTodos(_naoVoltaramDaColeta.Count == 1 ? $"{_naoVoltaramDaColeta[0]} não voltou da coleta." : $"{Juntar(_naoVoltaramDaColeta)} não voltaram da coleta.");
            if (_naoVoltaramDaExploracao.Count > 0)
                AvisarTodos(_naoVoltaramDaExploracao.Count == 1 ? $"{_naoVoltaramDaExploracao[0]} não voltou da exploração." : $"{Juntar(_naoVoltaramDaExploracao)} não voltaram da exploração.");
            if (_noChao.Count > 0)
            {
                bool um = _noChao.Count == 1 && _noChao[0].qtd == 1;
                string lista = ListaDeItens(_noChao);
                AvisarTodos(_noChaoSemDeposito
                    ? $"Sem depósito no refúgio: {lista} {(um ? "ficou" : "ficaram")} no chão, perto do núcleo."
                    : $"O depósito está cheio: {lista} {(um ? "ficou" : "ficaram")} no chão, perto do núcleo.");
            }
            if (_comFome.Count > 0) _diaComFome = _diaDoComFome;
            if (_comFome.Count > 0) AvisarTodos(_comFome.Count == 1 ? $"{_comFome[0]} está com muita fome." : $"{Juntar(_comFome)} estão com muita fome.");
            if (_morreramDeFome.Count > 0)
                AvisarTodos(_morreramDeFome.Count == 1 ? $"{_morreramDeFome[0]} morreu de fome no refúgio." : $"{Juntar(_morreramDeFome)} morreram de fome no refúgio.");
            foreach (var a in _avisosSoltos) AvisarTodos(a);
            LimparOsAvisos();
        }

        void LimparOsAvisos()
        {
            _chegaram.Clear();
            _comFome.Clear();
            _morreramDeFome.Clear();
            _semNovidade.Clear();
            _naoVoltaramDaColeta.Clear();
            _naoVoltaramDaExploracao.Clear();
            _coletas.Clear();
            _quemColetou.Clear();
            _exploracoes.Clear();
            _quemExplorou.Clear();
            _achados.Clear();
            _quemAchou.Clear();
            _avisosSoltos.Clear();
            _noChao.Clear();
            _noChaoSemDeposito = false;
            _comeram.Clear();
        }

        // "Ana", "Ana e Bia", "Ana, Bia e Caio"
        static string Juntar(List<string> nomes)
        {
            if (nomes.Count == 0) return "";
            if (nomes.Count == 1) return nomes[0];
            return string.Join(", ", nomes.GetRange(0, nomes.Count - 1)) + " e " + nomes[nomes.Count - 1];
        }

        // "2 latas de milho, 5 pregos e 1 pano"
        static string ListaDeItens(List<(Item item, int qtd)> itens)
        {
            var partes = new List<string>(itens.Count);
            foreach (var (item, qtd) in itens) partes.Add(Itens.ComNumero(item, qtd));
            return Juntar(partes);
        }

        // soma o item numa lista de (item, quantos), na ordem em que apareceu
        static void Somar(List<(Item item, int qtd)> lista, Item item, int qtd)
        {
            if (qtd <= 0) return;
            for (int i = 0; i < lista.Count; i++)
                if (lista[i].item == item)
                {
                    lista[i] = (item, lista[i].qtd + qtd);
                    return;
                }
            lista.Add((item, qtd));
        }

        // ------------------------------------------------------------------ o fim da partida (no anfitrião)

        // o estado do M8 volta ao começo quando o anfitrião sai da rede (o Parar do M6 não é deste módulo)
        void OuvirOFimDaRede()
        {
            var rede = _s != null ? _s.NetworkManager : null;
            if (rede == null || rede == _redeOuvida) return;
            if (_redeOuvida != null) _redeOuvida.OnServerStopped -= AoPararOServidor;
            _redeOuvida = rede;
            rede.OnServerStopped += AoPararOServidor;
        }

        void AoPararOServidor(bool tambemCliente)
        {
            if (this == null)
            {
                // (o objeto já saiu da cena: só deixa de ouvir)
                if (_redeOuvida != null) _redeOuvida.OnServerStopped -= AoPararOServidor;
                return;
            }
            _recrutadosDoSave = null;   // (o save que não chegou a entrar não vale para a próxima partida)
            ZerarOsRecrutados();
        }

        // tudo do M8 do começo (a próxima partida, ou o save que vai entrar)
        void ZerarOsRecrutados()
        {
            _ultimaHora = int.MinValue;
            _proximoSegundo = 0f;
            _proximoGrupo = 0f;
            _fomeExata.Clear();
            _camaDe.Clear();
            _camas.Clear();
            _diaSemBase = _diaSemComida = _diaComFome = int.MinValue;
            _lugares.Clear();
            _lugaresSabidos.Clear();
            MorteGarantida = false;
            LimparOsAvisos();
            ZerarOsCorpos();
        }

        // ------------------------------------------------------------------ o save (no anfitrião; SobreviventesDoMundo.Recrutados.cs chama)

        sealed class RecrutadosDoSave
        {
            public readonly List<FichaNaRede> fichas = new List<FichaNaRede>();
            public readonly List<string> lugares = new List<string>();
            public int proximo;
        }

        RecrutadosDoSave _recrutadosDoSave;

        /// <summary>No anfitrião: as fichas (menos as mortas há mais de 7 dias) e os lugares descobertos vão para o save.</summary>
        internal void CopiarOsRecrutadosParaOSave(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            // o save ainda não aplicado (a Parte B não ligou nesta sessão): o que veio do arquivo fica como está (e o próximo id
            // também: o M6 grava o dele antes deste, e o dele ainda não veio do save)
            if (_recrutadosDoSave != null)
            {
                m.proximoRecrutado = _recrutadosDoSave.proximo;
                return;
            }
            if (m.recrutados == null) m.recrutados = new List<Salvar.RecrutadoSalvo>();
            if (m.lugaresDescobertos == null) m.lugaresDescobertos = new List<string>();
            var fichas = Fichas;
            if (fichas != null && _s != null && _s.IsSpawned && _s.IsServer) VidaDosCorposNasFichas();
            m.recrutados.Clear();
            float agora = RegrasDaParteB.HorasAgora;
            for (int k = 0; fichas != null && k < fichas.Count; k++)
            {
                var f = fichas[k];
                if (f.estado == (byte)EstadoDoRecrutado.Morto && agora - f.voltaEm > HorasDeMorto) continue;
                m.recrutados.Add(new Salvar.RecrutadoSalvo
                {
                    id = f.id, semente = f.semente, roupa = f.roupa, arma = (int)f.arma, branca = (int)f.branca, mulher = f.mulher,
                    origem = (int)f.chave.origem, indice = f.chave.indice, lugar = f.chave.lugar, prefere = f.prefere, trabalho = f.trabalho,
                    estado = f.estado, fome = f.fome, cansaco = f.cansaco, vida = f.vida, voltaEm = f.voltaEm,
                });
            }
            m.lugaresDescobertos.Clear();
            m.lugaresDescobertos.AddRange(_lugares);
        }

        /// <summary>No anfitrião: guarda as fichas do save; entram no primeiro tique ligado (com o relógio do save no lugar).</summary>
        internal void GuardarOsRecrutados(Salvar.MundoSalvo m)
        {
            if (m == null) return;
            ZerarOsRecrutados();
            // (o fim da rede é ouvido já aqui: sem isso, um save que não chegou a entrar, porque a Parte B não ligou antes de o
            // anfitrião sair, entrava na partida seguinte, que pode ser um jogo novo)
            OuvirOFimDaRede();
            var d = new RecrutadosDoSave { proximo = Mathf.Clamp(m.proximoRecrutado, 1, 999) };
            if (m.recrutados != null)
                foreach (var r in m.recrutados)
                {
                    if (r == null || r.id < 1 || r.id > 999) continue;
                    bool repetido = false;
                    foreach (var o in d.fichas) repetido |= o.id == r.id;
                    if (repetido) continue;
                    var origem = r.origem >= 0 && r.origem <= (int)OrigemDoNpc.Base ? (OrigemDoNpc)r.origem : OrigemDoNpc.Nenhuma;   // (11/12/2026, a Parte C, lote 2: até a Base)
                    d.fichas.Add(new FichaNaRede
                    {
                        id = (ushort)r.id,
                        chave = new ChaveDoNpc
                        {
                            origem = origem, indice = (byte)Mathf.Clamp(r.indice, 0, 255), lugar = (ushort)Mathf.Clamp(r.lugar, 0, ushort.MaxValue),
                            semente = r.semente,
                        },
                        semente = r.semente,
                        roupa = (byte)Mathf.Clamp(r.roupa, 0, 3),
                        arma = (Combat.TipoDeArma)r.arma,
                        branca = (Item)Mathf.Clamp(r.branca, 0, 255),
                        mulher = (byte)(r.mulher != 0 ? 1 : 0),
                        origem = (byte)origem,
                        prefere = (byte)Mathf.Clamp(r.prefere, 0, (int)ArgumentoDoRecrutamento.Presente),
                        trabalho = (byte)Mathf.Clamp(r.trabalho, 0, (int)TrabalhoDoRecrutado.Guarda),
                        estado = (byte)Mathf.Clamp(r.estado, 0, (int)EstadoDoRecrutado.Morto),
                        fome = (byte)Mathf.Clamp(r.fome, 0, 100),
                        cansaco = (byte)Mathf.Clamp(r.cansaco, 0, 100),
                        vida = (byte)Mathf.Clamp(r.vida, 0, 100),
                        voltaEm = r.voltaEm,
                    });
                }
            if (m.lugaresDescobertos != null)
                foreach (var l in m.lugaresDescobertos)
                    if (!string.IsNullOrEmpty(l) && !d.lugares.Contains(l)) d.lugares.Add(l);
            _recrutadosDoSave = d;
        }

        // no primeiro tique ligado: as fichas do save entram na lista. Quem a espera do M6 já pôs a caminho nesta sessão (no
        // mesmo quadro, antes deste tique) continua, com um id novo
        void AplicarOsRecrutados()
        {
            var d = _recrutadosDoSave;
            _recrutadosDoSave = null;
            var fichas = Fichas;
            if (d == null || fichas == null) return;
            var daSessao = new List<FichaNaRede>();
            for (int k = 0; k < fichas.Count; k++) daSessao.Add(fichas[k]);
            fichas.Clear();
            float agora = RegrasDaParteB.HorasAgora;
            int naBase = 0, fora = 0, indo = 0, mortos = 0;
            foreach (var salva in d.fichas)
            {
                var f = salva;
                // o relógio que voltou (outro save): ninguém fica fora para sempre, e o morto do "futuro" sai em 7 dias
                if (f.voltaEm > agora + 48f) f.voltaEm = f.estado == (byte)EstadoDoRecrutado.Morto ? agora : agora + 1f;
                fichas.Add(f);
                switch ((EstadoDoRecrutado)f.estado)
                {
                    case EstadoDoRecrutado.NaBase: naBase++; break;
                    case EstadoDoRecrutado.Fora: fora++; break;
                    case EstadoDoRecrutado.Indo: indo++; break;
                    default: mortos++; break;
                }
            }
            proximoRecrutado = (ushort)Mathf.Clamp(d.proximo, 1, 999);
            int novas = 0;
            foreach (var f in daSessao)
            {
                bool jaNoSave = false;
                foreach (var s in d.fichas) jaNoSave |= f.chave.origem != OrigemDoNpc.Nenhuma && s.chave.Equals(f.chave);
                if (jaNoSave) continue;
                var nova = f;
                nova.id = ProximoId();
                if (nova.id == 0) continue;
                fichas.Add(nova);
                novas++;
            }
            _lugares.Clear();
            _lugaresSabidos.Clear();
            foreach (var l in d.lugares)
                if (_lugaresSabidos.Add(l)) _lugares.Add(l);
            _ultimaHora = Mathf.FloorToInt(agora);
            Debug.Log($"[Recrutados] {d.fichas.Count} fichas do save ({naBase} na base, {fora} fora, {indo} a caminho, {mortos} mortas); "
                      + $"{_lugares.Count} lugares descobertos; o próximo id é {proximoRecrutado}"
                      + (novas > 0 ? $"; {novas} ficha(s) desta sessão mantida(s) com id novo." : "."));
        }
    }
}
