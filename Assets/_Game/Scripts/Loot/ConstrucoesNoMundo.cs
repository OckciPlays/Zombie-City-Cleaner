using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Loot
{
    /// <summary>
    /// Uma construção montada no mundo: o que é (o kit: a fogueira, a cama, a barricada), onde está, para onde está
    /// virada, quem montou e o valor dela (a barricada: a vida, de 0 até a vida máxima, 100 sem o Armadilheiro e a
    /// Fortaleza; a fogueira: até quando o fogo dura, no relógio do servidor).
    /// </summary>
    public struct Construcao : INetworkSerializeByMemcpy, IEquatable<Construcao>
    {
        public ushort id;
        public Item tipo;
        public Vector3 pos;
        public float giro;
        public float valor;
        public ulong dono;
        /// <summary>
        /// As armadilhas (11/11/2026, a etapa 5a): o Armadilheiro do dono quando montou (0 a 2: os usos, a vida e o dano dela;
        /// Player/ArmadilhasDoJogador.cs). Desde a 5b, também nas barricadas (a solta e a de tábuas: a vida). Nas outras, 0.
        /// </summary>
        public byte nivel;
        /// <summary>
        /// A barricada de tábuas (11/11/2026, a etapa 5b; o tipo é o <see cref="Item.TabuasBarricada"/>): a chave da porta ou
        /// da janela da casa onde ela está pregada (<c>PortasDoMundo.ChaveDaPorta</c> ou <c>ChaveDaJanela</c>, a mesma em
        /// todas as máquinas e ao recarregar: as casas vêm da semente). Nas outras, 0.
        /// </summary>
        public ulong vao;
        /// <summary>O vão da barricada de tábuas (m: a largura e a altura; a malha se ajusta a ele). Nas outras, 0.</summary>
        public float largura, altura;
        /// <summary>
        /// Os bits da 5b: <see cref="ConstrucoesNoMundo.BitJanela"/> (a de tábuas numa janela),
        /// <see cref="ConstrucoesNoMundo.BitReforcada"/> (o nível 2 da Barricada de tábuas de quem pregou) e
        /// <see cref="ConstrucoesNoMundo.BitFortaleza"/> (o dono tinha a Fortaleza: a vida em dobro e o conserto sozinho).
        /// </summary>
        public byte extra;

        public bool Equals(Construcao o) => id == o.id && tipo == o.tipo && pos == o.pos && giro == o.giro && valor == o.valor && dono == o.dono && nivel == o.nivel
                                            && vao == o.vao && largura == o.largura && altura == o.altura && extra == o.extra;
    }

    /// <summary>
    /// As construções montadas pelos jogadores (31/10/2026, a pedido: a fogueira, a cama e a barricada da fabricação;
    /// "fogueira, cama e barricada são montadas no mundo e funcionam"). Uma lista só na rede (o anfitrião manda) e cada
    /// cópia monta os objetos dela, como os itens no chão (<see cref="ItensNoMundo"/>):
    /// - a fogueira: acesa, a luz que tremula e o fogo (não cura desde 05/11/2026: só o tratamento cura); a lenha dura
    ///   <see cref="MinutosPorLenha"/> minutos e E põe mais (1 madeira). Apagada, E acende com 1 madeira. A chuva a apaga
    ///   fora de um teto, e com a tocha apagada na mão, E reacende a tocha nela (05/11/2026, ConstrucoesNoMundo.Chuva.cs);
    ///   os zumbis ficam longe dela (ZombieManager.Luz.cs);
    /// - a cama: quem montou volta nela quando cai (no lugar do ponto de nascimento); o E dorme ou recolhe (volta o kit; duas
    ///   opções da lista do E desde 04/12/2026, antes o clique recolhia), só para quem montou (10/11/2026: o anfitrião
    ///   confere o dono; para os outros, a lista diz de quem é);
    /// - a barricada: o colisor e o buraco no NavMesh (os zumbis não passam: dão a volta ou param nela) e a vida, que os
    ///   zumbis perto, perseguindo alguém, tiram (<see cref="DanoPorZumbi"/> por segundo, cada um); acabou, ela cai e
    ///   sobram umas tábuas. E desmonta (volta o kit, se estiver inteira; senão, a madeira).
    /// O jogador monta pelo menu do botão direito do kit, na tela do inventário (<see cref="MontadorDeConstrucao"/>).
    /// </summary>
    public partial class ConstrucoesNoMundo : NetworkBehaviour
    {
        [Tooltip("As malhas montadas, na ordem do enum (de Fogueira em diante): Construcao_FogueiraMontada, _CamaMontada e _BarricadaMontada.")]
        public Mesh[] malhas;
        public Material material;
        [Tooltip("O material do fogo (aditivo, o do clarão dos tiros).")]
        public Material materialDoFogo;

        public const float MinutosPorLenha = 4f;
        /// <summary>O graveto na fogueira: a lenha pequena (18/11/2026).</summary>
        public const float MinutosPorGraveto = 1f;
        /// <summary>O máximo de lenha guardada numa fogueira (s; 18/11/2026: antes a portátil não aceitava mais lenha).</summary>
        public const float MaximoDeLenha = 40f * 60f;
        public const float DanoPorZumbi = 2.5f;
        /// <summary>Até onde o jogador monta (m, dos pés ao ponto).</summary>
        public const float AlcanceDeMontar = 5f;

        public static ConstrucoesNoMundo Instancia { get; private set; }

        NetworkList<Construcao> _lista;
        ushort _proximoId = 1;
        readonly Dictionary<ushort, GameObject> _objetos = new Dictionary<ushort, GameObject>();
        readonly HashSet<ushort> _vistos = new HashSet<ushort>();
        readonly List<ushort> _sobrando = new List<ushort>();
        float _proximoTique;

        void Awake()
        {
            _lista = new NetworkList<Construcao>();
            PrepararAssar();   // (o assar, 18/11/2026: ConstrucoesNoMundo.Assar.cs)
        }
        void OnEnable() => Instancia = this;

        void OnDisable()
        {
            if (Instancia == this) Instancia = null;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) _lista.Clear();
            _lista.OnListChanged += AoMudar;
            Atualizar();
            AssarAoNascer();
        }

        public override void OnNetworkDespawn()
        {
            _lista.OnListChanged -= AoMudar;
            AssarAoSumir();
            foreach (var o in _objetos.Values) if (o != null) Destroy(o);
            _objetos.Clear();
            EsquecerAChuva();
            EsquecerOFogo();
            EsquecerAsArmadilhas();
            _barricadasDosVaos.Clear();   // (as portas e as janelas barricadas, 11/11/2026, a etapa 5b)
            _batidaEm.Clear();
        }

        void AoMudar(NetworkListEvent<Construcao> e) => Atualizar();

        float Agora => NetworkManager != null ? NetworkManager.ServerTime.TimeAsFloat : Time.time;

        /// <summary>
        /// As construções agora (o save: Salvar/Salvamento). Na fogueira, o valor vira os segundos de fogo que faltam (ele é
        /// o fim do fogo no relógio da partida, que recomeça em cada partida).
        /// </summary>
        public List<Construcao> Copia()
        {
            var lista = new List<Construcao>(_lista.Count);
            foreach (var c in _lista)
            {
                var d = c;
                if (Itens.EhFogueira(d.tipo)) d.valor = Mathf.Max(0f, d.valor - Agora);
                // a cerca de fogo acesa (11/11/2026, a etapa 5a) não vai: o combustível queimou (ela volta gasta)
                if (d.tipo == Item.CercaFogo && d.valor > 0f) continue;
                lista.Add(d);
            }
            return lista;
        }

        /// <summary>Só no anfitrião: as construções do mundo salvo (a fogueira, com os segundos que faltavam).</summary>
        public void Restaurar(List<Construcao> lista)
        {
            if (!IsServer || !IsSpawned) return;
            _lista.Clear();
            _proximoId = 1;
            EsquecerAChuva();
            foreach (var c in lista)
            {
                if (!Itens.EhConstrucao(c.tipo) && c.tipo != Item.TabuasBarricada) continue;
                if (c.tipo == Item.CercaFogo && c.valor > 0f) continue;   // (a acesa não volta: veja a Copia)
                // a barricada de tábuas (11/11/2026, a etapa 5b) sem a porta ou a janela (um save estragado) não volta
                if (c.tipo == Item.TabuasBarricada && (c.vao == 0 || BarricadaDoVao(c.vao).HasValue)) continue;
                var d = c;
                d.id = _proximoId++;
                if (Itens.EhFogueira(d.tipo)) d.valor = d.valor > 0f ? Agora + d.valor : 0f;
                // (25/11/2026, a revisão) a mesa de um save de antes da vida dela vinha com o valor 0: volta com a vida cheia (a
                // de agora nunca fica salva sem vida: com 0, ela já quebrou e saiu da lista)
                if (d.tipo == Item.MesaDeFerramentas && (d.valor <= 0f || d.valor > VidaDaMesa)) d.valor = VidaDaMesa;
                _lista.Add(d);
                if (d.tipo == Item.TabuasBarricada) _barricadasDosVaos[d.vao] = d.id;
                // (a porta ou a janela dela fica fechada: a lista das portas do save já a tem fechada, e o anfitrião confere)
                if (d.tipo == Item.TabuasBarricada) World.PortasDoMundo.Instancia?.FecharPelaBarricada(d.vao);
            }
        }

        /// <summary>A malha montada do kit (null: não é um, ou ainda não foi montada).</summary>
        public Mesh MalhaDe(Item tipo)
        {
            if (tipo == Item.KitFogueira) return ItensDoFogo.Fogueira;   // a portátil (11/11/2026): do Resources/ItensDoFogo
            if (Itens.EhArmadilha(tipo)) return ItensDasArmadilhas.Montada(tipo);   // as armadilhas (11/11/2026): do Resources/ItensDasArmadilhas
            if (Itens.EhDaBase(tipo)) return MalhaDaBase(tipo);   // o núcleo, o muro e o portão (24/11/2026: ConstrucoesNoMundo.Base.cs)
            if (tipo == Item.MesaDeFerramentas) return MalhaDaMesa();   // (25/11/2026: ConstrucoesNoMundo.Mesa.cs)
            if (Itens.EhDoRefugio(tipo)) return MalhaDoRefugio(tipo);   // (10/12/2026, a Parte B: ConstrucoesNoMundo.Refugio.cs)
            int k = tipo - Item.Fogueira;
            return Itens.EhConstrucao(tipo) && malhas != null && k >= 0 && k < malhas.Length ? malhas[k] : null;
        }

        /// <summary>
        /// A pose da construção num ponto do chão, virada (graus), e se ela cabe ali (sem bater em parede, móvel ou outra
        /// construção). O mesmo para a sombra do jogador que monta e para o anfitrião.
        /// </summary>
        public bool Cabe(Item tipo, Vector3 ponto, float giro, Collider ignorar = null)
        {
            var malha = MalhaDe(tipo);
            if (malha == null) return false;
            var b = Itens.EhDoRefugio(tipo) ? CaixaDeCaber(tipo, malha) : malha.bounds;   // (10/12/2026, a Parte B)
            var rot = Quaternion.Euler(0f, giro, 0f);
            // as armadilhas (11/11/2026) ficam no chão da rua, que sobe e desce: a caixa começa mais alto (uns 10° de ladeira
            // na ponta mais longe do meio), para o chão inclinado não contar como uma batida (as estacas compridas não
            // cabiam numa ladeira de 13%)
            float sobe = Itens.EhArmadilha(tipo) ? Mathf.Min(0.2f, 0.18f * Mathf.Max(b.extents.x, b.extents.z)) : 0f;
            var centro = ponto + rot * new Vector3(b.center.x, b.center.y + 0.06f + sobe * 0.5f, b.center.z);
            var meia = new Vector3(b.extents.x - 0.02f, Mathf.Max(0.01f, b.extents.y - 0.05f - sobe * 0.5f), b.extents.z - 0.02f);
            // (a base, 24/11/2026: as estacas do muro e do portão entram no chão, e eles são compridos: a caixa começa uns
            // 30 cm acima do chão, para caber numa ladeira de uns 20%)
            if (Itens.EhDaBase(tipo))
            {
                float baixo = Mathf.Max(b.min.y, 0f) + 0.11f + Mathf.Min(0.35f, 0.14f * Mathf.Max(b.extents.x, b.extents.z)), alto = b.max.y;
                centro = ponto + rot * new Vector3(b.center.x, (baixo + alto) * 0.5f, b.center.z);
                // (25/11/2026) as pontas com 12 cm de folga: encaixado na ponta de outro muro (as toras se tocam), o portão
                // virado para o outro lado dava "Não cabe aqui"
                meia = new Vector3(b.extents.x - 0.12f, Mathf.Max(0.01f, (alto - baixo) * 0.5f), b.extents.z - 0.02f);
            }
            var batidas = Physics.OverlapBox(centro, meia, rot, MascaraDeMontar, QueryTriggerInteraction.Ignore);
            foreach (var c in batidas)
                if (c != ignorar) return false;
            return true;
        }

        // o que impede montar: o cenário e as outras construções (não o jogador, os braços, os zumbis e os corpos)
        static readonly int MascaraDeMontar = ~((1 << 2) | (1 << 16) | (1 << JogadorRede.CamadaBracos) | (1 << 7) | (1 << 8) | (1 << JogadorRede.CamadaJogador));

        /// <summary>O ponto é do chão em que o jogador pisa (não o tampo de uma mesa, um balcão ou outro andar).</summary>
        public static bool NoChao(Vector3 pes, Vector3 ponto) => Mathf.Abs(ponto.y - pes.y) < 0.6f;

        /// <summary>A cama do jogador (a última que ele montou): onde ele volta quando cai.</summary>
        public static bool CamaDe(ulong dono, out Pose pose)
        {
            pose = default;
            var m = Instancia;
            if (m == null || !m.IsSpawned) return false;
            for (int i = m._lista.Count - 1; i >= 0; i--)
            {
                var c = m._lista[i];
                if (c.tipo != Item.Cama || c.dono != dono) continue;
                var rot = Quaternion.Euler(0f, c.giro, 0f);
                // ao lado da cama, olhando para a mesma direção
                pose = new Pose(c.pos + rot * new Vector3(0.75f, 0.05f, 0f), rot);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ no dono

        /// <summary>O jogador local monta o kit da mochila (o Id dele) no ponto, virado (o anfitrião confere).</summary>
        public void PedirMontar(ushort idDoKit, Vector3 ponto, float giro) => MontarRpc(idDoKit, ponto, giro, World.Tempo.SobTeto(ponto));

        public void PedirUsar(ushort id) => UsarRpc(id);

        /// <summary>
        /// Mais lenha numa fogueira (18/11/2026: a portátil, cujo pedido de sempre recolhe; desde 04/12/2026, a opção "Pôr lenha"
        /// da lista do E, que era o clique).
        /// </summary>
        public void PedirPorLenha(ushort id) => PorLenhaRpc(id);

        [Rpc(SendTo.Server)]
        void PorLenhaRpc(ushort id, RpcParams parametros = default)
        {
            var inventario = InventarioDe(NetworkManager, parametros.Receive.SenderClientId);
            int k = Indice(id);
            if (inventario == null || k < 0) return;
            var c = _lista[k];
            if (!Itens.EhFogueira(c.tipo) || (inventario.transform.position - c.pos).sqrMagnitude > 4f * 4f) return;
            PorLenha(k, c, inventario);
        }

        /// <summary>
        /// No anfitrião: mais lenha numa fogueira (a de madeira e a portátil; 18/11/2026, a pedido: "seria legal dar para
        /// adicionar mais madeiras"): a madeira dá 4 min de fogo, o graveto 1, até 40 min guardados; apagada, acende. Na chuva,
        /// fora de um teto, o fogo não pega e a lenha não se perde.
        /// </summary>
        bool PorLenha(int k, Construcao c, InventarioJogador inventario)
        {
            if (ChoveNoFogo && Coberta(c) != true)
            {
                inventario.AvisarDono("A chuva não deixa o fogo pegar: só debaixo de um teto");
                return false;
            }
            if (c.valor - Agora > MaximoDeLenha - 30f)
            {
                inventario.AvisarDono("A fogueira já está cheia de lenha");
                return false;
            }
            float mais;
            if (inventario.GastarItem(Item.Madeira, 1)) mais = MinutosPorLenha * 60f;
            else if (inventario.GastarItem(Item.Gravetos, 1)) mais = MinutosPorGraveto * 60f;
            else return false;
            c.valor = Mathf.Min(Mathf.Max(c.valor, Agora) + mais, Agora + MaximoDeLenha);
            _lista[k] = c;
            return true;
        }

        // ------------------------------------------------------------------ no anfitrião

        static InventarioJogador InventarioDe(NetworkManager rede, ulong cliente) =>
            rede.ConnectedClients.TryGetValue(cliente, out var c) && c.PlayerObject != null ? c.PlayerObject.GetComponent<InventarioJogador>() : null;

        /// <summary>
        /// A chave do dono de uma construção, para o jogador que monta ou usa: a do personagem (a que vale em qualquer
        /// partida: 02/11/2026, o save) ou, sem ela, a conexão.
        /// </summary>
        static ulong ChaveDe(InventarioJogador inventario, ulong cliente)
        {
            var rede = inventario != null ? inventario.GetComponent<JogadorRede>() : null;
            return rede != null && rede.Chave.Value != 0 ? rede.Chave.Value : cliente;
        }

        /// <summary>
        /// Quem pode recolher (ou desmontar) a construção: a cama, só quem montou (10/11/2026, a pedido: o E de outro jogador
        /// recolhia a cama dele); a fogueira e a barricada, qualquer um.
        /// </summary>
        public static bool PodeRecolher(Construcao c, ulong chaveDeQuem) => c.tipo != Item.Cama || c.dono == chaveDeQuem;

        [Rpc(SendTo.Server)]
        void MontarRpc(ushort idDoKit, Vector3 ponto, float giro, bool cobertoParaQuemMonta, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            var inventario = InventarioDe(NetworkManager, quem);
            if (inventario == null || !inventario.Achar(idDoKit, out var kit) || !Itens.EhConstrucao(kit.item)) return;
            if ((inventario.transform.position - ponto).sqrMagnitude > (AlcanceDeMontar + 1f) * (AlcanceDeMontar + 1f)) return;
            if (!NoChao(inventario.transform.position, ponto)) return;
            if (!Cabe(kit.item, ponto, giro)) return;
            // (24/11/2026) a base: o muro, o portão e a barricada só dentro da área de um núcleo; o núcleo, longe de outro
            string motivo = PodeMontarAqui(kit.item, ponto);
            if (motivo != null)
            {
                inventario.AvisarDono(motivo);
                return;
            }
            // a portátil (11/11/2026, a etapa 4) não é montada na chuva fora de um teto: o kit fica na mochila
            if (kit.item == Item.KitFogueira && ChoveNoFogo && !cobertoParaQuemMonta && !World.Tempo.SobTeto(ponto))
            {
                inventario.AvisarDono("A chuva não deixa o fogo pegar: monte a fogueira portátil debaixo de um teto");
                return;
            }
            inventario.TirarUm(idDoKit);
            // as armadilhas (11/11/2026, a etapa 5a): o Armadilheiro de quem monta fica nela (os usos, a vida e o dano); desde a
            // 5b, também na barricada (a vida), e a Fortaleza de quem monta (um bit: a vida em dobro e o conserto sozinho) na
            // barricada e nas estacas
            var montador = inventario.GetComponent<JogadorRede>();
            int nivel = Itens.EhArmadilha(kit.item) || kit.item == Item.Barricada ? ArmadilhasDoJogador.NivelDe(montador) : 0;
            bool fortaleza = (kit.item == Item.Barricada || kit.item == Item.Estacas) && ArmadilhasDoJogador.FortalezaDe(montador);
            float valor = kit.item == Item.Barricada ? ArmadilhasDoJogador.VidaDaBarricadaSolta(nivel, fortaleza) : kit.item == Item.Fogueira ? Agora + MinutosPorLenha * 60f
                : kit.item == Item.KitFogueira ? Agora + SegundosDoKit(kit.desgaste)
                : Itens.EhArmadilha(kit.item) ? ValorDaArmadilha(kit.item, kit.desgaste, nivel) : 0f;
            if (fortaleza && kit.item == Item.Estacas) valor *= ArmadilhasDoJogador.FatorDaFortaleza;
            // (24/11/2026) o núcleo começa no nível 1; o muro e o portão, com a vida cheia
            if (kit.item == Item.NucleoDaBase) valor = 1f;
            else if (kit.item == Item.MuroDeToras) valor = VidaDoMuro;
            else if (kit.item == Item.PortaoDeToras) valor = VidaDoPortao;
            else if (kit.item == Item.MesaDeFerramentas) valor = VidaDaMesa;   // (a mesa, com a vida cheia: 25/11/2026, a revisão)
            else if (Itens.EhDoRefugio(kit.item)) valor = ValorInicialDoRefugio(kit.item);   // (10/12/2026, a Parte B: a horta, a hora em que foi plantada)
            // na chuva, fora de um teto (o de quem monta ou o do anfitrião), a fogueira fica montada, apagada, e a lenha do kit
            // volta como 1 madeira (a que acende depois, debaixo de um teto ou sem chuva; 05/11/2026)
            bool apagadaNaChuva = kit.item == Item.Fogueira && ChoveNoFogo && !cobertoParaQuemMonta && !World.Tempo.SobTeto(ponto);
            if (apagadaNaChuva) valor = 0f;
            // o dono é o personagem (a chave dele, que vale em qualquer partida: 02/11/2026, o save), não a conexão
            ulong dono = ChaveDe(inventario, quem);
            ushort id = _proximoId++;
            _lista.Add(new Construcao { id = id, tipo = kit.item, pos = ponto, giro = giro, valor = valor, dono = dono, nivel = (byte)nivel, extra = fortaleza ? BitFortaleza : (byte)0 });
            if (Itens.EhDoRefugio(kit.item)) DepoisDeMontarDoRefugio(_lista.Count - 1);   // (10/12/2026, a Parte B: o vao do depósito e o log)
            if (Itens.EhFogueira(kit.item) && cobertoParaQuemMonta) _tetosVistos.Add(id);
            if (apagadaNaChuva)
            {
                inventario.EntregarItem(Item.Madeira, 1);
                inventario.AvisarDono("A chuva não deixa o fogo pegar: a fogueira ficou apagada (1 madeira de volta)");
            }
        }

        [Rpc(SendTo.Server)]
        void UsarRpc(ushort id, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            var inventario = InventarioDe(NetworkManager, quem);
            int k = Indice(id);
            if (inventario == null || k < 0) return;
            var c = _lista[k];
            if ((inventario.transform.position - c.pos).sqrMagnitude > 4f * 4f) return;
            switch (c.tipo)
            {
                case Item.Fogueira:
                    // a tocha apagada pela chuva reacende no fogo (05/11/2026): E na fogueira acesa, com ela na mão
                    if (Acesa(c) && inventario.TochaDaMaoApagada)
                    {
                        inventario.AcenderTochaNaMao();
                        return;
                    }
                    PorLenha(k, c, inventario);   // (mais lenha ou acender: a madeira ou o graveto, 18/11/2026)
                    break;
                case Item.KitFogueira:
                    // (18/11/2026, o assar: com comida no fogo, ela fica)
                    if (TemComidaNoFogo(c.id))
                    {
                        inventario.AvisarDono("Tire a comida do fogo antes de recolher a fogueira");
                        return;
                    }
                    RecolherAPortatil(k, c, inventario);   // (11/11/2026, a etapa 4: ConstrucoesNoMundo.Molotov.cs)
                    break;
                case Item.Cama:
                    if (!PodeRecolher(c, ChaveDe(inventario, quem))) return;   // (a cama de outro jogador fica)
                    _lista.RemoveAt(k);
                    inventario.EntregarItem(Item.Cama, 1);
                    break;
                case Item.Barricada:
                    _lista.RemoveAt(k);
                    // (a vida em % da máxima desde 11/11/2026, a etapa 5b: o Armadilheiro e a Fortaleza aumentam a máxima)
                    if (c.valor / MaximoDe(c) * 100f >= ArmadilhasDoJogador.TabuasVoltamCom) inventario.EntregarItem(Item.Barricada, 1);
                    else inventario.EntregarItem(Item.Madeira, 2);
                    break;
                case Item.AlarmeLatas:
                case Item.TapetePregos:
                case Item.Estacas:
                case Item.CercaFogo:
                    UsarArmadilha(k, c, inventario);   // (11/11/2026, a etapa 5a: ConstrucoesNoMundo.Armadilhas.cs)
                    break;
                case Item.NucleoDaBase:
                    SubirONucleo(k, c, inventario);   // (24/11/2026: os troféus sobem o nível; ConstrucoesNoMundo.Base.cs)
                    break;
                case Item.PortaoDeToras:
                    c.extra ^= BitAberto;   // (24/11/2026: abre e fecha)
                    _lista[k] = c;
                    break;
            }
        }

        int Indice(ushort id)
        {
            for (int i = 0; i < _lista.Count; i++)
                if (_lista[i].id == id) return i;
            return -1;
        }

        public Construcao? Dados(ushort id)
        {
            int k = Indice(id);
            return k < 0 ? (Construcao?)null : _lista[k];
        }

        /// <summary>
        /// A mira da construção (o objeto dela; null: ainda não montado, ou saiu). A comida no fogo usa a da fogueira (04/12/2026,
        /// a etapa 2 do Docs/28: a bolinha e a lista são as dela).
        /// </summary>
        internal ConstrucaoNaMira MiraDe(ushort id) => _objetos.TryGetValue(id, out var o) && o != null ? o.GetComponent<ConstrucaoNaMira>() : null;

        /// <summary>A fogueira está acesa (o fogo ainda não acabou, no relógio do servidor).</summary>
        public bool Acesa(Construcao c) => Itens.EhFogueira(c.tipo) && c.valor > Agora;

        // ------------------------------------------------------------------ os zumbis especiais (01/11/2026)

        /// <summary>As fogueiras acesas até a distância (o Long cospe nelas: odeia a luz).</summary>
        public void FogueirasAcesas(Vector3 centro, float alcance, List<Vector3> saida)
        {
            foreach (var c in _lista)
                if (Acesa(c) && (c.pos - centro).sqrMagnitude <= alcance * alcance) saida.Add(c.pos);
        }

        /// <summary>Só no anfitrião: a gosma apaga as fogueiras até o raio (a lenha que sobrava se perde; E acende de novo).</summary>
        public int ApagarFogueiras(Vector3 ponto, float raio)
        {
            if (!IsServer) return 0;
            int n = 0;
            for (int k = 0; k < _lista.Count; k++)
            {
                var c = _lista[k];
                if (!Acesa(c) || (c.pos - ponto).sqrMagnitude > raio * raio) continue;
                c.valor = Agora;
                _lista[k] = c;
                n++;
            }
            return n;
        }

        /// <summary>
        /// Só no anfitrião: o Brutamonte passa por cima das barricadas (elas caem e sobram tábuas) e, desde 11/11/2026 (a
        /// etapa 5a), das estacas: elas quebram (sobram 2 madeiras), mas ele (<paramref name="quem"/>) leva o dano delas.
        /// Desde a revisão de 25/11/2026, também a mesa de oficina montada (sobram 2 madeiras).
        /// </summary>
        public void QuebrarBarricadasPerto(Vector3 ponto, float raio, Zumbi quem = null)
        {
            if (!IsServer) return;
            for (int k = _lista.Count - 1; k >= 0; k--)
            {
                var c = _lista[k];
                // (e as barricadas de tábuas das portas e das janelas, 11/11/2026, a etapa 5b: a porta volta a abrir, fechada)
                // (e o muro e o portão de toras, 24/11/2026: sobra uma tora)
                // (e a mesa de oficina montada, 25/11/2026, a revisão: sem isso, ela segurava até o Brutamonte e os chefes)
                bool toras = c.tipo == Item.MuroDeToras || c.tipo == Item.PortaoDeToras;
                if (c.tipo != Item.Barricada && c.tipo != Item.Estacas && c.tipo != Item.TabuasBarricada && !toras && c.tipo != Item.MesaDeFerramentas) continue;
                Vector3 d = c.pos - ponto;
                d.y = 0f;
                if (d.sqrMagnitude > raio * raio) continue;
                if (c.tipo == Item.TabuasBarricada)
                {
                    BarricadaDeTabuasQuebrou(k, c);
                    continue;
                }
                _lista.RemoveAt(k);
                if (toras) ItensNoMundo.Instancia?.Criar(Item.Toras, c.pos, c.giro, 1);
                else ItensNoMundo.Instancia?.Criar(Item.Madeira, c.pos, c.giro, 2);
                if (c.tipo == Item.Estacas) EstacasQuebradas(c, quem);
            }
        }

        void Update()
        {
            // cada cópia: o fogo das fogueiras acende e apaga pelo relógio
            GarrafasAgora();   // o molotov (11/11/2026, a etapa 4: ConstrucoesNoMundo.Molotov.cs): as garrafas voando e as áreas de fogo
            if (IsServer && IsSpawned) FogoNoServidor();
            if (IsServer && IsSpawned) AssarNoServidor();   // (o assar, 18/11/2026: o fogo conta para o que está nele)
            ArmadilhasAgora();   // as armadilhas (11/11/2026, a etapa 5a: ConstrucoesNoMundo.Armadilhas.cs): o anfitrião decide, e cada cópia vê
            BarricadasAgora();   // as de tábuas (11/11/2026, a etapa 5b: ConstrucoesNoMundo.Barricadas.cs): a malha danificada e o som de quem mexe
            BaseAgora();   // (24/11/2026) o fogo do núcleo, a folha do portão e a área no chão (ConstrucoesNoMundo.Base.cs)
            RefugioAgora();   // (10/12/2026, a Parte B: o gerador e a horta)
            // (o som das fogueiras é o laço gravado do fogo, o SomDasChamas; 20/11/2026: os estalos da lenha feitos em
            // código, a reserva dele, saíram)
            foreach (var c in _lista)
                if (Itens.EhFogueira(c.tipo) && _objetos.TryGetValue(c.id, out var o) && o != null)
                {
                    var fogo = o.transform.Find("Fogo");
                    bool acesa = Acesa(c);
                    if (fogo != null && fogo.gameObject.activeSelf != acesa) fogo.gameObject.SetActive(acesa);
                    if (acesa && fogo != null && fogo.TryGetComponent<Light>(out var luz))
                        luz.intensity = 3.6f + 0.9f * Mathf.PerlinNoise(Time.time * 3.1f, c.id) + 0.4f * Mathf.Sin(Time.time * 17f + c.id);
                    if (!acesa || fogo == null) continue;
                    // (18/11/2026) mais lenha guardada, o fogo maior (de 75% a 130%, cheio com uns 12 min)
                    float cheia = Mathf.Clamp01((c.valor - Agora) / (12f * 60f));
                    fogo.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.3f, cheia);
                }
            InformarTetos();
            if (!IsServer || !IsSpawned || Time.time < _proximoTique) return;
            // o anfitrião, a cada meio segundo: a chuva no fogo e os zumbis nas barricadas
            const float passo = 0.5f;
            _proximoTique = Time.time + passo;
            MolharNaChuva(passo);
            // (a fogueira não cura mais desde 05/11/2026, a pedido: "a vida não se regenera mais sozinha"; só o tratamento
            // cura. O fogo continua com a luz, os zumbis na beira e a chuva)
            // os zumbis nas barricadas (a solta e, desde 11/11/2026, a etapa 5b, as de tábuas) e o conserto da Fortaleza
            BarricadasNoServidor(passo);   // (ConstrucoesNoMundo.Barricadas.cs)
        }

        // os zumbis vivos, perseguindo alguém, encostados na barricada (até 0,9 m da caixa dela)
        int ZumbisNa(Construcao c)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null || !TemCaixa(c)) return 0;
            var rot = Quaternion.Euler(0f, c.giro, 0f);
            var inv = Quaternion.Inverse(rot);
            var b = CaixaDe(c);   // (a de tábuas, 11/11/2026: a malha da porta ou da janela, no tamanho do vão)
            // (o muro e o portão da base, 24/11/2026: quem perdeu o jogador de vista atrás dele e procura ali também bate;
            // no teste, os zumbis encostados no muro paravam de bater assim que o jogador sumia atrás dele)
            // (e a mesa de oficina montada, 25/11/2026, a revisão: na frente de uma porta, o jogador fica fora da vista lá dentro)
            bool daBase = c.tipo == Item.MuroDeToras || c.tipo == Item.PortaoDeToras || c.tipo == Item.MesaDeFerramentas;
            int n = 0;
            foreach (var z in zm.Ativos)
            {
                if (z == null || z.Morto || !(z.Engajado || (daBase && z.Atual == Zumbi.Estado.Procurando))) continue;
                var local = inv * (z.transform.position - c.pos);
                var d = new Vector3(Mathf.Max(0f, Mathf.Abs(local.x - b.center.x) - b.extents.x), 0f, Mathf.Max(0f, Mathf.Abs(local.z - b.center.z) - b.extents.z));
                if (d.magnitude < 0.9f && Mathf.Abs(local.y) < 1.5f) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ os objetos

        void Atualizar()
        {
            _vistos.Clear();
            _barricadasDosVaos.Clear();   // (as portas e as janelas barricadas, 11/11/2026, a etapa 5b)
            foreach (var c in _lista)
            {
                _vistos.Add(c.id);
                if (!_objetos.ContainsKey(c.id)) _objetos[c.id] = Montar(c);
                if (c.tipo == Item.TabuasBarricada && c.vao != 0) _barricadasDosVaos[c.vao] = c.id;
            }
            _sobrando.Clear();
            foreach (var id in _objetos.Keys)
                if (!_vistos.Contains(id)) _sobrando.Add(id);
            foreach (var id in _sobrando)
            {
                if (_objetos[id] != null)
                {
                    AntesDeSumir(_objetos[id]);   // (a linha de fogo da cerca apaga devagar, 11/11/2026)
                    Destroy(_objetos[id]);
                }
                _objetos.Remove(id);
                EsquecerAArmadilha(id);
                EsquecerABarricada(id);
            }
            // (o assar, 18/11/2026: quem entra pode receber o que assa antes das fogueiras)
            if (IsSpawned) AtualizarAssando();
        }

        GameObject Montar(Construcao c)
        {
            // a barricada de tábuas (11/11/2026, a etapa 5b): a malha da porta ou da janela, esticada para o vão
            bool tabuas = c.tipo == Item.TabuasBarricada;
            var malha = tabuas ? MalhaDaBarricada(c) : MalhaDe(c.tipo);
            var go = new GameObject($"Construção {c.id} ({Itens.Nome(c.tipo)})");
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(c.pos, Quaternion.Euler(0f, c.giro, 0f));
            if (tabuas) go.transform.localScale = EscalaDoVao(c);
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = go.AddComponent<MeshRenderer>();
            // (a mesa de oficina, 25/11/2026: o material da paleta do modelo dela)
            var daMesa = c.tipo == Item.MesaDeFerramentas ? MaterialDaMesa : null;
            r.sharedMaterial = daMesa != null ? daMesa : material;
            r.shadowCastingMode = ShadowCastingMode.On;
            // (a de tábuas: o colisor é o da inteira, mesmo danificada)
            var inteira = tabuas ? ItensDasArmadilhas.Barricada(Janela(c), false) : malha;
            var b = inteira != null ? inteira.bounds : new Bounds(Vector3.up * 0.2f, Vector3.one * 0.4f);
            var col = go.AddComponent<BoxCollider>();
            col.center = b.center;
            col.size = b.size;
            // a fogueira e a cama não seguram ninguém (passa-se por cima); a barricada, sim (e as estacas, 11/11/2026, e a
            // de tábuas, na porta e na janela)
            // (a base, 24/11/2026: o núcleo e o muro seguram; o portão faz a dele no MontarDaBase)
            // (a mesa de ferramentas, 25/11/2026: segura, como um móvel)
            col.isTrigger = c.tipo != Item.Barricada && c.tipo != Item.Estacas && !tabuas && !Itens.EhDaBase(c.tipo) && c.tipo != Item.MesaDeFerramentas;
            var mira = go.AddComponent<ConstrucaoNaMira>();
            mira.mundo = this;
            mira.id = c.id;
            if (Itens.EhDaBase(c.tipo)) MontarDaBase(go, c);
            if (Itens.EhDoRefugio(c.tipo)) MontarDoRefugio(go, c, col);   // (10/12/2026, a Parte B: os colisores, a luz e o som)
            // (a de tábuas na porta também corta o NavMesh: os zumbis que querem entrar param nela; na janela, não precisa,
            // o peitoril já fica fora do NavMesh)
            if (c.tipo == Item.Barricada || c.tipo == Item.Estacas || c.tipo == Item.MesaDeFerramentas || (tabuas && !Janela(c)))
            {
                var obstaculo = go.AddComponent<NavMeshObstacle>();
                obstaculo.shape = NavMeshObstacleShape.Box;
                obstaculo.center = b.center;
                obstaculo.size = b.size + new Vector3(0.1f, 0f, 0.2f);
                // (a de tábuas começa a 17 cm do chão: o buraco desce até o chão)
                if (tabuas) obstaculo.center = new Vector3(b.center.x, b.max.y / 2f, b.center.z);
                if (tabuas) obstaculo.size = new Vector3(b.size.x + 0.1f, b.max.y, b.size.z + 0.2f);
                obstaculo.carving = true;
                obstaculo.carveOnlyStationary = false;
            }
            if (c.tipo == Item.Fogueira) Fogo(go.transform, new Vector3(0f, 0.12f, 0f), materialDoFogo, 1f, 16f, true, go.layer);
            if (c.tipo == Item.KitFogueira) Fogo(go.transform, ItensDoFogo.FogoDaFogueira, materialDoFogo, 0.9f, 16f, true, go.layer);   // a portátil (11/11/2026)   // a luz maior (01/11/2026, a pedido: era 7 m)
            if (Itens.EhArmadilha(c.tipo)) MontarArmadilha(go, c);   // as latas soltas e o rastro da cerca (11/11/2026, a etapa 5a)
            return go;
        }

        /// <summary>
        /// O fogo (a fogueira e a tocha): as chamas (partículas aditivas, as do clarão dos tiros) e, com
        /// <paramref name="alcance"/> &gt; 0, a luz laranja (a fogueira faz ela tremular). <paramref name="tamanho"/> escala as
        /// chamas; no mundo (<paramref name="noMundo"/>) elas ficam para trás quando o fogo anda.
        /// </summary>
        public static GameObject Fogo(Transform pai, Vector3 onde, Material material, float tamanho, float alcance, bool noMundo, int camada)
        {
            var fogo = new GameObject("Fogo") { layer = camada };
            fogo.transform.SetParent(pai, false);
            fogo.transform.localPosition = onde;
            fogo.transform.rotation = Quaternion.identity;
            if (alcance > 0f)
            {
                var luz = fogo.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.color = new Color(1f, 0.58f, 0.25f);
                luz.range = alcance;
                luz.intensity = 2.4f;
                luz.shadows = LightShadows.None;
            }
            var ps = fogo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f * Mathf.Sqrt(tamanho), 0.9f * Mathf.Sqrt(tamanho));
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f * tamanho, 1.1f * tamanho);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f * tamanho, 0.55f * tamanho);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.82f, 0.45f, 0.95f), new Color(1f, 0.62f, 0.25f, 0.85f));
            main.simulationSpace = noMundo ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = 80;
            var emissao = ps.emission;
            emissao.rateOverTime = 48f;
            var forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 12f;
            forma.radius = 0.16f * tamanho;
            forma.rotation = new Vector3(-90f, 0f, 0f);
            var aoLongo = ps.sizeOverLifetime;
            aoLongo.enabled = true;
            aoLongo.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            var cor = ps.colorOverLifetime;
            cor.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.08f), 0.5f), new GradientColorKey(new Color(0.5f, 0.1f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            cor.color = g;
            var render = fogo.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            // o som do fogo de verdade (19/11/2026, o Nature Sound FX): as chamas do mundo de 0,2 para cima (SomDasChamas);
            // as da primeira pessoa ficam perto da origem e não têm som (o da tocha do dono vem do corpo)
            if (noMundo) ZombieCityCleaner.Combat.SomDasChamas.Por(fogo, tamanho);
            return fogo;
        }
    }

    /// <summary>
    /// O objeto de uma construção: a mira acha o colisor, e E usa (a lenha na fogueira, recolher a cama, desmontar a barricada).
    /// Desde 04/12/2026 (a etapa 2 do Docs/28), cada ação é uma opção da lista do E, e a roda escolhe: pôr lenha, assar,
    /// sentar em volta da fogueira, dormir, recolher, consertar, desmontar, subir o núcleo, abrir o portão, criar na mesa. O
    /// clique esquerdo saiu: o que era dele (assar, a lenha na portátil, recolher a cama) é um toque no E, e o conserto da
    /// barricada de tábuas, que era segurar o clique, é segurar o E. Nada muda na rede: cada opção chama os pedidos de antes.
    /// </summary>
    public class ConstrucaoNaMira : Interagivel
    {
        public ConstrucoesNoMundo mundo;
        public ushort id;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        /// <summary>
        /// As opções (o número que o <see cref="UsarOpcao"/> recebe): <see cref="OpcaoUsar"/> é o pedido de sempre ao anfitrião
        /// (pôr lenha e acender a fogueira de lenha, reacender a tocha, recolher, desmontar a barricada solta e as estacas,
        /// subir o núcleo, abrir e fechar o portão); depois assar, a lenha na portátil, sentar, dormir, criar e, segurando,
        /// consertar e desmontar. A linha que diz o porquê no lugar de uma ação fica com o número dela (o toque faz o que fazia
        /// antes, e a escolha não pula quando a ação volta); as negativas só dizem como está (o E nelas não faz nada).
        /// </summary>
        public const int OpcaoUsar = 0, OpcaoAssar = 1, OpcaoPorLenha = 2, OpcaoSentar = 3, OpcaoDormir = 4, OpcaoCriar = 5,
                         OpcaoConsertar = 6, OpcaoDesmontar = 7, OpcaoDesmontarABase = 8, Aviso = -1, AvisoDaChuva = -2;

        /// <summary>As vagas dos textos guardados (<see cref="Guardado"/>): uma por linha da lista que tem número.</summary>
        internal const int VagaDeAssar = 0, VagaPrincipal = 1, VagaDoDesmontar = 2, VagaDoAviso = 3;

        /// <summary>Segurar o E na fogueira acesa para sentar (s; 18/11/2026).</summary>
        const float SegundosDeSentar = 0.6f;

        // a lenha (18/11/2026: a madeira ou o graveto, 1 de cada vez)
        static readonly string PorLenhaMadeira = $"Pôr lenha (1 madeira: +{ConstrucoesNoMundo.MinutosPorLenha:0} min)";
        static readonly string PorLenhaGraveto = $"Pôr lenha (1 graveto: +{ConstrucoesNoMundo.MinutosPorGraveto:0} min)";
        static readonly string AcenderMadeira = $"Acender a fogueira (1 madeira: +{ConstrucoesNoMundo.MinutosPorLenha:0} min)";
        static readonly string AcenderGraveto = $"Acender a fogueira (1 graveto: +{ConstrucoesNoMundo.MinutosPorGraveto:0} min)";

        static readonly List<OpcaoDoE> _paraADica = new List<OpcaoDoE>();
        string _dicaDo, _dica;
        bool _dicaSegura;

        // os textos com números (a porcentagem, os minutos, o nível): a lista é montada a cada quadro, e o texto só é refeito
        // quando o número muda
        readonly string[] _textos = new string[4];
        readonly int[] _chaves = new int[4];

        /// <summary>O texto guardado na vaga, se a chave é a mesma (null: refazer e guardar com o <see cref="Guardar"/>).</summary>
        internal string Guardado(int vaga, int chave) => _textos[vaga] != null && _chaves[vaga] == chave ? _textos[vaga] : null;

        /// <summary>Guarda o texto da vaga com a chave (o que muda nele) e o devolve.</summary>
        internal string Guardar(int vaga, int chave, string texto)
        {
            _chaves[vaga] = chave;
            return _textos[vaga] = texto;
        }

        // (revisão de 04/12/2026) a folha do portão de toras tem a mira dela, com o mesmo id (o E fecha o portão aberto): de
        // longe, a bolinha é uma só, a do portão (a mira da raiz), e não uma em cada parte
        UnityEngine.Object _grupo;
        bool _grupoVisto;

        public override UnityEngine.Object Grupo
        {
            get
            {
                if (!_grupoVisto)
                {
                    _grupoVisto = true;
                    var pai = transform.parent;
                    if (pai != null && pai.TryGetComponent<ConstrucaoNaMira>(out var raiz) && raiz.id == id) _grupo = raiz;
                }
                return _grupo != null ? _grupo : this;
            }
        }

        // a dica de antes é a primeira opção (a mira e as bolinhas só perguntam se há o que fazer); refeita só quando o texto muda
        public override string Dica(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count == 0) return null;
            var o = _paraADica[0];
            if (o.pronto) return o.texto;
            bool segura = o.segurar > 0f;
            if (!ReferenceEquals(o.texto, _dicaDo) || segura != _dicaSegura || _dica == null)
            {
                _dicaDo = o.texto;
                _dicaSegura = segura;
                _dica = (segura ? "[Segure E] " : "[E] ") + o.texto;
            }
            return _dica;
        }

        /// <summary>
        /// As opções de cada construção, a mais usada primeiro: a fogueira (assar, com a comida na mão; a lenha; recolher, na
        /// portátil; sentar; a comida que já está no fogo), a cama, as barricadas, as armadilhas, a base e a mesa de oficina.
        /// </summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var d = mundo != null ? mundo.Dados(id) : null;
            if (d == null || quem == null || quem.Inventario == null) return;
            var c = d.Value;
            if (Itens.EhDoRefugio(c.tipo)) { mundo.OpcoesDoRefugio(c, this, quem, lista); return; }   // (10/12/2026, a Parte B)
            switch (c.tipo)
            {
                case Item.Fogueira:
                case Item.KitFogueira:
                    OpcoesDoFogo(c, quem, lista);
                    break;
                case Item.Cama:
                    // (10/11/2026: só quem montou dorme e recolhe; o anfitrião confere também. Para os outros, de quem é)
                    if (Minha(c))
                    {
                        // (05/12/2026, a revisão do Docs/29) com o pneu nas mãos, não dorme: o porquê (como na fogueira)
                        if (quem.Inventario != null && quem.Inventario.MaosCheias)
                            lista.Add(new OpcaoDoE { texto = $"Largue {quem.Inventario.OQueCarrega} (G) para dormir", pronto = true, dono = this, id = Aviso });
                        else lista.Add(new OpcaoDoE { texto = "Dormir e salvar", dono = this, id = OpcaoDormir });
                        lista.Add(new OpcaoDoE { texto = "Recolher a cama", dono = this, id = OpcaoUsar });
                        lista.Add(new OpcaoDoE { texto = "Sua cama: você volta aqui quando cair", pronto = true, dono = this, id = Aviso });
                    }
                    else
                    {
                        // (o nome do dono, refeito uma vez por segundo: ele entra e sai da partida)
                        int segundo = Mathf.FloorToInt(Time.unscaledTime);
                        lista.Add(new OpcaoDoE
                        {
                            texto = Guardado(VagaDoAviso, segundo) ?? Guardar(VagaDoAviso, segundo, $"A cama de {NomeDoDono(c.dono)}"),
                            pronto = true, dono = this, id = Aviso,
                        });
                    }
                    break;
                case Item.Barricada:
                {
                    // (a vida em % da máxima desde 11/11/2026, a etapa 5b: o Armadilheiro e a Fortaleza aumentam a máxima)
                    float pct = c.valor / ConstrucoesNoMundo.MaximoDe(c) * 100f;
                    int p = Mathf.CeilToInt(pct);
                    bool inteira = pct >= ArmadilhasDoJogador.TabuasVoltamCom;
                    int chave = p * 2 + (inteira ? 1 : 0);
                    lista.Add(new OpcaoDoE
                    {
                        texto = Guardado(VagaPrincipal, chave)
                                ?? Guardar(VagaPrincipal, chave, inteira ? $"Desmontar a barricada ({p}%)" : $"Desmontar a barricada ({p}%, sobram 2 madeiras)"),
                        dono = this, id = OpcaoUsar,
                    });
                    break;
                }
                case Item.TabuasBarricada:
                    mundo.OpcoesDaBarricadaDeTabuas(c, this, quem, lista);   // (11/11/2026, a etapa 5b: ConstrucoesNoMundo.Barricadas.cs)
                    break;
                case Item.AlarmeLatas:
                case Item.TapetePregos:
                case Item.Estacas:
                case Item.CercaFogo:
                    mundo.OpcoesDaArmadilha(c, this, lista);   // (11/11/2026, a etapa 5a: ConstrucoesNoMundo.Armadilhas.cs)
                    break;
                case Item.NucleoDaBase:
                case Item.MuroDeToras:
                case Item.PortaoDeToras:
                    ConstrucoesNoMundo.OpcoesDaBase(c, this, quem, lista);   // (24/11/2026: ConstrucoesNoMundo.Base.cs)
                    break;
                case Item.MesaDeFerramentas:
                {
                    // (25/11/2026: o E abre a aba Criar, segurar desmonta; a vida, na revisão do mesmo dia: abaixo da metade,
                    // desmontada, ela vira 2 madeiras, como o muro vira uma tora)
                    lista.Add(new OpcaoDoE { texto = "Usar a mesa de oficina (criar)", dono = this, id = OpcaoCriar });
                    float pct = c.valor / ConstrucoesNoMundo.MaximoDe(c) * 100f;
                    int p = Mathf.CeilToInt(pct);
                    bool inteira = pct >= ConstrucoesNoMundo.MesaVoltaInteiraCom;
                    int chave = p * 2 + (inteira ? 1 : 0);
                    lista.Add(new OpcaoDoE
                    {
                        texto = Guardado(VagaDoDesmontar, chave)
                                ?? Guardar(VagaDoDesmontar, chave, inteira ? $"Desmontar a mesa de oficina ({p}%)" : $"Desmontar a mesa de oficina ({p}%, sobram 2 madeiras)"),
                        segurar = ConstrucoesNoMundo.SegundosDeDesmontarABase, dono = this, id = OpcaoDesmontarABase,
                    });
                    break;
                }
            }
        }

        // a fogueira de lenha e a portátil (18/11/2026: o assar, a lenha e o sentar): com a comida que assa na mão, assar
        // primeiro; depois a lenha (na de lenha, também acender e reacender a tocha; com a chuva ou sem lenha, o porquê),
        // recolher (a portátil), o porquê de não assar (a fogueira apagada, sem o espeto: depois da lenha, que é o que se
        // quer fazer), sentar e, por último, a comida que já está no fogo
        void OpcoesDoFogo(Construcao c, ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var inv = quem.Inventario;
            bool acesa = mundo.Acesa(c);
            int madeira = inv.Quantos(Item.Madeira), gravetos = inv.Quantos(Item.Gravetos);
            bool comComida = mundo.OpcaoDeAssar(c, this, quem, out var assar);   // (com a comida na mão: ConstrucoesNoMundo.Assar.cs)
            if (comComida && !assar.pronto) lista.Add(assar);
            if (c.tipo == Item.Fogueira)
            {
                string t;
                bool pronto = false;
                if (acesa && inv.TochaDaMaoApagada) t = "Reacender a tocha no fogo";
                else if (ConstrucoesNoMundo.ChuvaEm(c.pos))
                {
                    t = acesa ? "Fogueira acesa: a chuva está apagando (debaixo de um teto ela fica)" : "Fogueira apagada: na chuva o fogo não pega (só debaixo de um teto)";
                    pronto = true;
                }
                else if (madeira == 0 && gravetos == 0)
                {
                    t = acesa ? "Fogueira acesa (mais lenha: madeira ou gravetos)" : "Fogueira apagada: precisa de madeira ou de gravetos";
                    pronto = true;
                }
                else if (acesa) t = madeira > 0 ? PorLenhaMadeira : PorLenhaGraveto;
                else t = madeira > 0 ? AcenderMadeira : AcenderGraveto;
                lista.Add(new OpcaoDoE { texto = t, pronto = pronto, dono = this, id = OpcaoUsar });
            }
            else
            {
                // a portátil: a lenha (era o clique), e recolher ou reacender a tocha (ConstrucoesNoMundo.Molotov.cs)
                if (acesa && (madeira > 0 || gravetos > 0))
                    lista.Add(new OpcaoDoE { texto = madeira > 0 ? PorLenhaMadeira : PorLenhaGraveto, dono = this, id = OpcaoPorLenha });
                mundo.OpcaoDaPortatil(c, this, quem, lista);
            }
            if (comComida && assar.pronto) lista.Add(assar);
            if (acesa)
            {
                // segurar o E senta em volta dela (SentarNoFogo); sentado, a mesma linha diz como levantar
                if (SentarNoFogo.Sentado) lista.Add(new OpcaoDoE { texto = "Sentado (andar levanta)", pronto = true, dono = this, id = OpcaoSentar });
                // (05/12/2026, Docs/29) com o pneu nas mãos, não senta: o porquê
                else if (quem.Inventario != null && quem.Inventario.MaosCheias)
                    lista.Add(new OpcaoDoE { texto = $"Largue {quem.Inventario.OQueCarrega} (G) para sentar", pronto = true, dono = this, id = -1 });
                else lista.Add(new OpcaoDoE { texto = "Sentar em volta da fogueira", segurar = SegundosDeSentar, dono = this, id = OpcaoSentar });
                if (c.tipo == Item.KitFogueira && ConstrucoesNoMundo.ChuvaEm(c.pos))
                    lista.Add(new OpcaoDoE { texto = "A chuva está apagando a fogueira (debaixo de um teto ela fica)", pronto = true, dono = this, id = AvisoDaChuva });
            }
            mundo.OpcoesDaComida(c.id, lista);   // (a comida no fogo, cada uma com a bolinha dela: ConstrucoesNoMundo.Assar.cs)
        }

        // a cama do personagem deste jogador (pela chave dele)
        bool Minha(Construcao c) => c.tipo == Item.Cama && JogadorRede.Local != null && c.dono == JogadorRede.Local.Chave.Value;

        /// <summary>O nome do personagem dono da construção (pela chave dele), se ele estiver na partida; senão, "outro jogador".</summary>
        public static string NomeDoDono(ulong chave)
        {
            foreach (var j in JogadorRede.Todos)
                if (j != null && j.IsSpawned && j.Chave.Value == chave)
                {
                    string nome = j.Aparencia.Value.nome.ToString();
                    if (!string.IsNullOrWhiteSpace(nome)) return nome;
                }
            return "outro jogador";
        }

        /// <summary>O E de antes (os testes): a primeira opção, se ela é um toque.</summary>
        public override void Usar(ArmaJogador quem)
        {
            _paraADica.Clear();
            Opcoes(quem, _paraADica);
            if (_paraADica.Count > 0 && _paraADica[0].dono == this && _paraADica[0].segurar <= 0f) UsarOpcao(quem, _paraADica[0].id);
        }

        public override void UsarOpcao(ArmaJogador quem, int opcao)
        {
            var d = mundo != null ? mundo.Dados(id) : null;
            if (d == null || quem == null) return;
            var c = d.Value;
            if (Itens.EhDoRefugio(c.tipo) && opcao >= ConstrucoesNoMundo.OpcaoDoRefugio) { mundo.UsarOpcaoDoRefugio(c, quem, opcao); return; }   // (10/12/2026, a Parte B)
            switch (opcao)
            {
                case OpcaoUsar:
                    // o pedido de sempre (o anfitrião faz o que é de cada uma). A barricada de tábuas e a mesa não têm ele (só
                    // segurando), e a cama de outro jogador fica (10/11/2026: só quem montou recolhe; o anfitrião confere também)
                    if (c.tipo != Item.TabuasBarricada && c.tipo != Item.MesaDeFerramentas && (c.tipo != Item.Cama || Minha(c))) mundo.PedirUsar(id);
                    break;
                case OpcaoAssar:
                    // (o assar, 18/11/2026: com a comida que assa na mão; o anfitrião diz o que falta)
                    if (Itens.EhFogueira(c.tipo) && quem.Inventario != null && !quem.Inventario.MaosCheias
                        && ConstrucoesNoMundo.Assavel(quem.Inventario.NaMao)) mundo.PedirAssar(id);
                    break;
                case OpcaoPorLenha:
                    if (c.tipo == Item.KitFogueira) mundo.PedirPorLenha(id);   // (a portátil, 18/11/2026)
                    break;
                case OpcaoDormir:
                    // na própria cama, dormir e salvar (02/11/2026, o save)
                    if (!Minha(c) || (quem.Inventario != null && quem.Inventario.MaosCheias)) break;
                    Salvar.Salvamento.PedirDormir();
                    JogadorRede.Local?.Vida?.PedirDormir();   // a mente (06/11/2026): dormir de verdade (o cansaço, a noite passando)
                    break;
                case OpcaoCriar:
                    // (25/11/2026) a mesa de oficina: abre a aba Criar da mochila (nesta máquina)
                    if (c.tipo == Item.MesaDeFerramentas) quem.GetComponent<TelaDoInventario>()?.AbrirNaAbaCriar();
                    break;
            }
        }

        public override void SeguradoOpcao(ArmaJogador quem, int opcao)
        {
            var d = mundo != null ? mundo.Dados(id) : null;
            if (d == null || quem == null) return;
            var c = d.Value;
            if (Itens.EhDoRefugio(c.tipo) && opcao >= ConstrucoesNoMundo.OpcaoDoRefugio) { mundo.SeguradoOpcaoDoRefugio(c, quem, opcao); return; }   // (10/12/2026, a Parte B)
            switch (opcao)
            {
                case OpcaoSentar:
                    // segurar o E na fogueira acesa senta perto dela (18/11/2026, SentarNoFogo)
                    if (Itens.EhFogueira(c.tipo) && !SentarNoFogo.Sentado) quem.GetComponent<SentarNoFogo>()?.Sentar(c.pos);
                    break;
                case OpcaoConsertar:
                    // a barricada de tábuas (11/11/2026, a etapa 5b): o conserto do nível 2 (era segurar o clique)
                    if (mundo.PodeConsertar(c, quem)) mundo.PedirConsertar(id);
                    break;
                case OpcaoDesmontar:
                    // a barricada de tábuas: do lado em que foi pregada
                    if (mundo.PodeDesmontar(c, quem)) mundo.PedirDesmontar(id);
                    break;
                case OpcaoDesmontarABase:
                    // a base (24/11/2026) e a mesa de oficina (25/11/2026): o kit volta
                    if (Itens.EhDaBase(c.tipo) || c.tipo == Item.MesaDeFerramentas || Itens.EhDoRefugio(c.tipo)) mundo.PedirDesmontarDaBase(id);
                    break;
            }
        }

        public override string SegurandoOpcao(ArmaJogador quem, int opcao) => opcao switch
        {
            OpcaoSentar => "Sentando",
            OpcaoConsertar => "Pregando as tábuas soltas",
            OpcaoDesmontar => "Arrancando as tábuas",
            OpcaoDesmontarABase => ConstrucoesNoMundo.DesmontandoDaBase(mundo != null ? mundo.Dados(id) : null),
            _ when opcao >= ConstrucoesNoMundo.OpcaoDoRefugio => ConstrucoesNoMundo.SegurandoNoRefugio(opcao),
            _ => null,
        };
    }
}
