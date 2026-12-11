using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Os pedidos dos acampamentos da mata (10/12/2026, a Parte B do Docs/32: a etapa 5), no anfitrião: o sorteio do pedido
    /// (junto com o acampamento), a entrega, a horda do "Limpar" e a conferência dela, a dica de outro acampamento (dos
    /// amigos e do carro quebrado ajudado) e o fogo amigo (o primeiro acerto só avisa; o segundo em 10 s, a morte ou um
    /// acerto antes da amizade deixa o acampamento hostil para sempre).
    /// </summary>
    public partial class AcampamentosDaMata
    {
        // as tabelas do pedido: o peso de cada tipo (Comida, Remédio, Item, Limpar) por tipo de acampamento
        static readonly int[][] PesosDoPedido =
        {
            new[] { 40, 35, 10, 15 },   // Família
            new[] { 10, 30, 35, 25 },   // Caçadores
            new[] { 30, 25, 15, 30 },   // Fugitivos
        };
        static readonly (Item item, int n)[] DeComida = { (Item.Sopa, 2), (Item.Feijao, 2), (Item.Milho, 3), (Item.Comida, 2) };
        static readonly (Item item, int n)[] DeRemedio = { (Item.Antibiotico, 1), (Item.KitMedico, 1), (Item.Atadura, 3), (Item.Remedio, 1) };
        // (a lanterna saiu da lista: o pedido levaria a da mão)
        static readonly (Item item, int n)[] DeItem = { (Item.Pilhas, 2), (Item.Corda, 1), (Item.KitDeReparo, 1), (Item.Galao, 1) };

        const float TempoDoAviso = 10f;          // o fogo amigo: o segundo acerto em até 10 s deixa hostil
        const float MesmoDisparo = 0.25f;        // (acertos mais juntos que isto são do mesmo disparo: um aviso só)
        const float DistanciaDaHorda = 55f;      // a horda do "Limpar" nasce a 55 m, do lado de trás do acampamento
        const float LimparDepoisDe = 20f, LimparRaio = 120f, LimparAbandona = 150f, LimparXpRaio = 80f;
        const int XpDaEntrega = 40, XpDoLimpar = 60;
        const float DicaDoCarro = 1500f, AvisoDoCarro = 30f;

        static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

        readonly Dictionary<int, float> _avisoDe = new Dictionary<int, float>();      // o fogo amigo: o Time.time do primeiro acerto
        readonly Dictionary<int, float> _limparDesde = new Dictionary<int, float>();  // o Time.time em que o "Limpar" começou

        // ------------------------------------------------------------------ o sorteio do pedido

        static void SortearOPedido(System.Random acaso, ref AcampamentoDaMata a)
        {
            var pesos = PesosDoPedido[Mathf.Clamp(a.tipo, 0, 2)];
            int total = 0;
            foreach (int p in pesos) total += p;
            int r = acaso.Next(total), tipo = 0;
            while (tipo < 3 && r >= pesos[tipo])
            {
                r -= pesos[tipo];
                tipo++;
            }
            a.pedido = (byte)tipo;
            if ((TipoDePedido)tipo == TipoDePedido.Limpar)
            {
                a.item = Item.Nada;
                a.quantos = (byte)acaso.Next(8, 13);
                return;
            }
            var lista = (TipoDePedido)tipo == TipoDePedido.Comida ? DeComida : (TipoDePedido)tipo == TipoDePedido.Remedio ? DeRemedio : DeItem;
            var (item, n) = lista[acaso.Next(lista.Length)];
            a.item = item;
            a.quantos = (byte)n;
        }

        // ------------------------------------------------------------------ a entrega, o limpar e a dica (dos Rpcs)

        /// <summary>No anfitrião: quem está perto entrega o pedido. Devolve a resposta (para o Responder).</summary>
        internal string Entregar(int a, JogadorRede j, InventarioJogador inv, Sobrevivente quemOuve)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count || inv == null) return null;
            var d = lista[a];
            var estado = (EstadoDaMata)d.estado;
            if (estado == EstadoDaMata.Amigos) return "Vocês já fizeram muito pela gente.";
            if (estado != EstadoDaMata.Pedindo || d.pedido == (byte)TipoDePedido.Limpar || d.item == Item.Nada || d.quantos == 0) return "Agora não.";
            // o que está na mão não conta (é o que ele está usando)
            int total = inv.Quantos(d.item);
            int naMao = 0;
            if (inv.NaMao == d.item && inv.Achar(inv.IdNaMao, out var it)) naMao = Itens.Quantos(d.item, it.qtd);
            int n = Mathf.Max(0, total - naMao);
            if (n < d.quantos)
                return total >= d.quantos
                    ? "Esse aí na sua mão você está usando. Guarda na mochila e me passa."
                    : $"Ainda não. A gente precisa de {Itens.ComNumero(d.item, d.quantos)}, e você tem {n}.";
            if (!inv.GastarItem(d.item, d.quantos)) return "Agora não.";
            MudarOEstado(a, EstadoDaMata.Amigos);
            _avisoDe.Remove(a);
            if (quemOuve != null) quemOuve.Falar(Frase.Agradecido, true);
            inv.GanharXp(XpDaEntrega, "acampamento ajudado");
            Debug.Log($"[Mata] Acampamento {a}: pedido entregue ({Itens.ComNumero(d.item, d.quantos)}) por {NomeDe(j)}; agora amigos.");
            return "Obrigado. De verdade. Você não imagina o que isso vale aqui.";
        }

        /// <summary>No anfitrião: o "Limpar" começa (a horda vem do lado de trás). Devolve a resposta, ou null (a local basta).</summary>
        internal string ComecarALimpar(int a, JogadorRede j)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return null;
            var d = lista[a];
            var estado = (EstadoDaMata)d.estado;
            if (estado == EstadoDaMata.Limpando) return "Eles já estão vindo!";
            if (estado != EstadoDaMata.Pedindo || d.pedido != (byte)TipoDePedido.Limpar) return "Agora não.";
            MudarOEstado(a, EstadoDaMata.Limpando);   // (a zona segura sai)
            _limparDesde[a] = Time.time;
            var dir = Quaternion.Euler(0f, d.giro + 180f, 0f) * Vector3.forward;
            var nasce = d.centro + dir * DistanciaDaHorda;
            nasce.y = AlturaDoChao(nasce.x, nasce.z, d.centro.y, false);
            var zm = ZombieManager.Instancia;
            int quantos = Mathf.Max(1, (int)d.quantos);
            int n = zm != null ? zm.CriarHordaPeloBarulho(nasce, d.centro, j, quantos, 30f) : 0;
            if (n <= 0)
            {
                _limparDesde.Remove(a);
                MudarOEstado(a, EstadoDaMata.Pedindo);
                Debug.Log($"[Mata] Acampamento {a}: limpar não começou (nenhum zumbi nasceu: o limite de zumbis).");
                return "Agora não tem nenhum por perto. Volta mais tarde.";
            }
            Pessoa(a, 0)?.Falar(Frase.Socorro, true);
            Debug.Log($"[Mata] Acampamento {a}: limpar começou, {n} de {quantos} zumbis nasceram a {DistanciaDaHorda:0} m.");
            return null;
        }

        /// <summary>No anfitrião: o amigo conta de outro acampamento (o mais perto ainda não descoberto). Devolve a resposta.</summary>
        internal string DarDica(int a)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return null;
            var d = lista[a];
            if (d.estado != (byte)EstadoDaMata.Amigos) return "Agora não.";
            if (d.dica != 0) return "Já te contei tudo o que eu sei.";
            int b = NaoDescobertoMaisPerto(d.centro, float.MaxValue, a, out float dist);
            d.dica = 1;
            lista[a] = d;
            if (b < 0)
            {
                Debug.Log($"[Mata] Acampamento {a}: dica dada (nenhum outro por descobrir).");
                return "Que eu saiba, só nós por aqui.";
            }
            Descobrir(b);
            Debug.Log($"[Mata] Acampamento {a}: dica do acampamento {b}, a {dist:0} m.");
            return $"Tem outro grupo a uns {(dist / 1000f).ToString("0.0", PtBr)} km daqui. Marquei no seu mapa.";
        }

        /// <summary>No anfitrião (do CarrosQuebradosDoMundo, o pneu trocado): eles viram fumaça; o acampamento mais perto ainda
        /// não descoberto, a até 1500 m do carro, entra no mapa, e quem está a até 30 m do carro fica sabendo.</summary>
        public void DarDicaDoCarro(Vector3 doCarro)
        {
            if (!NoAnfitriao || !RegrasDaParteB.Ligada) return;
            int b = NaoDescobertoMaisPerto(doCarro, DicaDoCarro, -1, out float dist);
            if (b < 0) return;
            Descobrir(b);
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado) continue;
                if ((j.transform.position - doCarro).sqrMagnitude > AvisoDoCarro * AvisoDoCarro) continue;
                j.Inventario?.AvisarDono("Eles viram fumaça na mata, para aquele lado. Está marcado no seu mapa.");
            }
            Debug.Log($"[Mata] Dica do carro quebrado: o acampamento {b}, a {dist:0} m do carro.");
        }

        // o acampamento mais perto ainda não descoberto (e não vazio), a até 'alcance' m (no plano); -1 se não há
        int NaoDescobertoMaisPerto(Vector3 p, float alcance, int menos, out float distancia)
        {
            distancia = alcance;
            var lista = Lista;
            int melhor = -1;
            if (lista == null) return -1;
            for (int b = 0; b < lista.Count; b++)
            {
                if (b == menos) continue;
                var x = lista[b];
                if (x.descoberto != 0 || x.estado == (byte)EstadoDaMata.Vazio) continue;
                float dx = x.centro.x - p.x, dz = x.centro.z - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d > distancia) continue;
                distancia = d;
                melhor = b;
            }
            return melhor;
        }

        // ------------------------------------------------------------------ a conferência do "Limpar" (a cada 1 s)

        void ConferirOLimpar(int a, AcampamentoDaMata d, float pertoDeUmJogador)
        {
            if (!_limparDesde.TryGetValue(a, out float inicio))
            {
                // (o save não grava o Limpando; só o F1 chega aqui sem o começo)
                _limparDesde[a] = Time.time;
                return;
            }
            float passou = Time.time - inicio;
            if (passou < LimparDepoisDe) return;
            int vivos = ZumbisVivosPerto(d.centro, LimparRaio);
            if (pertoDeUmJogador > LimparAbandona)
            {
                _limparDesde.Remove(a);
                MudarOEstado(a, EstadoDaMata.Pedindo);
                Debug.Log($"[Mata] Acampamento {a}: limpar abandonado ({vivos} zumbis vivos a {LimparRaio:0} m).");
                return;
            }
            if (vivos > 0) return;
            _limparDesde.Remove(a);
            _avisoDe.Remove(a);
            MudarOEstado(a, EstadoDaMata.Amigos);
            foreach (var j in JogadorRede.Todos)
            {
                if (j == null || !j.IsSpawned || !j.Criado) continue;
                if ((j.transform.position - d.centro).sqrMagnitude > LimparXpRaio * LimparXpRaio) continue;
                j.Inventario?.GanharXp(XpDoLimpar, "acampamento limpo");
                j.Inventario?.AvisarDono("O acampamento está livre dos zumbis.");
            }
            var quem = GrupoDe(a)?.Lider;
            if (quem != null) quem.Falar(Frase.Agradecido, true);
            Debug.Log($"[Mata] Acampamento {a}: limpo em {passou:0} s.");
        }

        static int ZumbisVivosPerto(Vector3 centro, float raio)
        {
            var zm = ZombieManager.Instancia;
            if (zm == null) return 0;
            var ativos = zm.Ativos;
            int n = 0;
            for (int k = 0; k < ativos.Count; k++)
            {
                var z = ativos[k];
                if (z == null || z.Morto) continue;
                if ((z.transform.position - centro).sqrMagnitude <= raio * raio) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ o fogo amigo e o hostil

        /// <summary>
        /// No anfitrião (do Ferir de quem é da mata): um jogador acertou alguém do acampamento. Pedindo (ainda desconfiados) ou
        /// a morte: hostil na hora. Limpando ou Amigos: o primeiro acerto só avisa; o segundo em até 10 s deixa hostil.
        /// </summary>
        public void AoFerir(int a, JogadorRede quem, bool morreu)
        {
            var lista = Lista;
            if (!NoAnfitriao || quem == null || lista == null || a < 0 || a >= lista.Count) return;
            var estado = (EstadoDaMata)lista[a].estado;
            if (estado == EstadoDaMata.Hostis || estado == EstadoDaMata.Vazio) return;
            if (estado == EstadoDaMata.Pedindo || morreu)
            {
                TornarHostil(a, quem);
                return;
            }
            float agora = Time.time;
            // (o mesmo disparo: os chumbos da espingarda em duas pessoas, ou uma rajada curta, contam como um acerto só)
            bool avisado = _avisoDe.TryGetValue(a, out float antes);
            if (avisado && agora - antes < MesmoDisparo) return;
            if (avisado && agora - antes <= TempoDoAviso)
            {
                Debug.Log($"[Mata] Acampamento {a}: fogo amigo de {NomeDe(quem)} (segundo acerto: hostil).");
                _avisoDe.Remove(a);
                TornarHostil(a, quem);
                return;
            }
            _avisoDe[a] = agora;
            // quem reclama: a pessoa do acampamento mais perto de quem atirou (o Ferir não diz quem foi ferido)
            var ferido = MaisPertoDe(a, quem.transform.position);
            if (ferido != null) ferido.Falar(Frase.CuidadoComAMira, true);
            quem.Inventario?.AvisarDono("Cuidado com a mira: eles estão do seu lado.");
            Debug.Log($"[Mata] Acampamento {a}: fogo amigo de {NomeDe(quem)} (aviso).");
        }

        /// <summary>No anfitrião: o acampamento fica hostil (para sempre; só o F1 desfaz) e o grupo parte para cima de quem feriu.</summary>
        public void TornarHostil(int a, JogadorRede quem)
        {
            var lista = Lista;
            if (!NoAnfitriao || lista == null || a < 0 || a >= lista.Count) return;
            var estado = (EstadoDaMata)lista[a].estado;
            if (estado == EstadoDaMata.Hostis || estado == EstadoDaMata.Vazio) return;
            _limparDesde.Remove(a);
            _avisoDe.Remove(a);
            MudarOEstado(a, EstadoDaMata.Hostis);   // (a zona segura sai)
            if (quem != null)
            {
                if (_grupos.TryGetValue(a, out var g)) g.Ver(quem, quem.transform.position, null);
                quem.Inventario?.AvisarDono("Você feriu alguém do acampamento: agora eles atiram em você.");
            }
            Debug.Log($"[Mata] Acampamento {a} ficou hostil (ferido por {(quem != null ? NomeDe(quem) : "ninguém: o teste")}).");
        }

        Sobrevivente MaisPertoDe(int a, Vector3 p)
        {
            if (!_grupos.TryGetValue(a, out var g)) return null;
            Sobrevivente melhor = null;
            float menor = float.MaxValue;
            foreach (var m in g.membros)
            {
                if (m == null || m.Morto) continue;
                float d = (m.transform.position - p).sqrMagnitude;
                if (d >= menor) continue;
                menor = d;
                melhor = m;
            }
            return melhor;
        }
    }
}
