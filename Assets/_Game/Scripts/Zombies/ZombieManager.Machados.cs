using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// Um machado cravado num zumbi vivo (05/12/2026, a pedido: "seria interessante também essa mecanica no zumbi, como se
    /// estivesse preso nas visceras dele"; as escolhas do Pedro: "Vivo, e ele leva" e 1 em 10; Docs/30): o jogador solta na hora
    /// e o zumbi sai andando com ele na barriga. O osso é o da hitbox onde pegou (o índice dela no <see cref="Zumbi.hitboxes"/>,
    /// o mesmo modelo em todas as máquinas), com a pose local da peça da mão no instante do acerto.
    /// </summary>
    [System.Serializable]
    public struct MachadoNoZumbi : INetworkSerializeByMemcpy, System.IEquatable<MachadoNoZumbi>
    {
        /// <summary>Único na partida (o desenho em cada máquina).</summary>
        public ushort chave;
        public ushort zumbi;
        public byte geracao;
        /// <summary>O índice da hitbox (o osso dela) no zumbi.</summary>
        public byte osso;
        /// <summary>A posição e o giro locais no osso.</summary>
        public Vector3 pos;
        public Quaternion giro;
        /// <summary>A escala de mundo da peça na mão.</summary>
        public Vector3 escala;
        public Item item;
        public byte desgaste;
        public ulong cores;

        public bool Equals(MachadoNoZumbi o) => chave == o.chave && zumbi == o.zumbi && geracao == o.geracao && osso == o.osso && pos.Equals(o.pos)
                                               && giro.Equals(o.giro) && escala.Equals(o.escala) && item == o.item && desgaste == o.desgaste && cores == o.cores;
    }

    /// <summary>
    /// Os machados cravados nos zumbis vivos (05/12/2026, Docs/30): a lista na rede (o anfitrião escreve), o desenho em cada
    /// máquina (no osso do zumbi ou da cópia dele, <see cref="Zumbi"/>.Machado.cs), e para onde o machado vai: morto, ou de
    /// volta ao pool sem morrer, para o chão do lado dele (a revisão: o item no chão fica e vai no save; o corpo é um
    /// recipiente que some em 10 min, tem teto e não vai no save).
    /// </summary>
    public partial class ZombieManager
    {
        /// <summary>
        /// A chance de o machado ficar cravado num golpe no tronco de um zumbi vivo, com o machado todo gasto (a escolha do Pedro
        /// era 1 em 10; desde 06/12/2026 conforme o desgaste, ArmaJogador.FatorDoDesgaste: o bom não crava; a sugestão do O Oco, a
        /// confirmar).
        /// </summary>
        public const float ChanceDoMachadoNoZumbi = 0.15f;
        const int MachadosPorZumbi = 3, MaxMachadosNosZumbis = 32;

        readonly NetworkList<MachadoNoZumbi> _machadosNosZumbis = new NetworkList<MachadoNoZumbi>();
        ushort _proximoMachadoNoZumbi = 1;
        float _conferirMachadosEm;
        // os zumbis (o anfitrião ou as cópias) com um machado desenhado agora
        readonly HashSet<Zumbi> _comMachado = new HashSet<Zumbi>();
        // de quem é cada machado da lista agora (a chave e o zumbi, ou a cópia, que o desenha)
        readonly Dictionary<ushort, Zumbi> _donoDoMachado = new Dictionary<ushort, Zumbi>();
        readonly List<ushort> _sobrando = new List<ushort>();
        readonly List<Zumbi> _semMachado = new List<Zumbi>();

        void AoNascerOsMachados()
        {
            // (a revisão: o ZombieManager é um objeto da cena, e o Netcode não zera a lista entre uma partida e outra; os machados
            // da partida de antes ficavam nos zumbis de ids iguais, e no save)
            if (IsServer)
            {
                _machadosNosZumbis.Clear();
                _proximoMachadoNoZumbi = 1;
            }
            _machadosNosZumbis.OnListChanged -= AoMudarOsMachados;
            _machadosNosZumbis.OnListChanged += AoMudarOsMachados;
            AcertarMachadosNosZumbis();
        }

        void AoSumirOsMachados()
        {
            _machadosNosZumbis.OnListChanged -= AoMudarOsMachados;
            foreach (var z in _comMachado) if (z != null) z.TirarOsMachados();
            _comMachado.Clear();
        }

        void AoMudarOsMachados(NetworkListEvent<MachadoNoZumbi> _) => AcertarMachadosNosZumbis();

        // no Update (todas as máquinas): as cópias aparecem e somem com a distância; a cada 0,3 s, o desenho confere a lista
        void ConferirMachadosNosZumbis()
        {
            if (Time.time < _conferirMachadosEm) return;
            _conferirMachadosEm = Time.time + 0.3f;
            if (_machadosNosZumbis.Count > 0 || _comMachado.Count > 0) AcertarMachadosNosZumbis();
        }

        // (a revisão: pelo índice e sem a busca de cada chave; o foreach da NetworkList aloca, e isto roda a cada 0,3 s)
        void AcertarMachadosNosZumbis()
        {
            _donoDoMachado.Clear();
            for (int i = 0; i < _machadosNosZumbis.Count; i++)
            {
                var m = _machadosNosZumbis[i];
                if (m.zumbi >= MaxZumbis) continue;
                var z = _porId[m.zumbi];
                // (o Id e a geração: o objeto do pool pode ter virado outro)
                if (z == null || z.Geracao != m.geracao || z.Morto) continue;
                _donoDoMachado[m.chave] = z;
                if (z.TemOMachado(m.chave)) continue;
                z.PorOMachado(m);
                if (z.TemOMachado(m.chave)) _comMachado.Add(z);
            }
            _semMachado.Clear();
            foreach (var z in _comMachado)
            {
                if (z == null)
                {
                    _semMachado.Add(z);
                    continue;
                }
                _sobrando.Clear();
                foreach (var k in z.ChavesDosMachados) if (!_donoDoMachado.TryGetValue(k, out var dono) || dono != z) _sobrando.Add(k);
                for (int i = 0; i < _sobrando.Count; i++) z.TirarOMachado(_sobrando[i]);
                if (!z.TemAlgumMachado) _semMachado.Add(z);
            }
            for (int i = 0; i < _semMachado.Count; i++) _comMachado.Remove(_semMachado[i]);
        }

        // ------------------------------------------------------------------ cravar (o dono pede, o anfitrião confere)

        /// <summary>
        /// No dono: o golpe do machado no tronco de um zumbi vivo cravou (o sorteio é do dono; o anfitrião confere se ele
        /// continua vivo depois do golpe, que chegou antes). 'osso': o índice da hitbox; a pose é local nela.
        /// </summary>
        public static void PedirCravarMachado(Zumbi z, byte osso, Vector3 pos, Quaternion giro, Vector3 escala, ushort idNaMochila)
        {
            var m = Instancia;
            if (m == null || !m.IsSpawned || z == null || z.Id < 0 || z.Id >= MaxZumbis) return;
            m.CravarNoZumbiRpc((ushort)z.Id, z.Geracao, osso, pos, giro, escala, idNaMochila);
        }

        [Rpc(SendTo.Server)]
        void CravarNoZumbiRpc(ushort id, byte geracao, byte osso, Vector3 pos, Quaternion giro, Vector3 escala, ushort idNaMochila, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            if (id >= MaxZumbis || !NetworkManager.ConnectedClients.TryGetValue(quem, out var cliente) || cliente.PlayerObject == null) return;
            var z = _porId[id];
            // (o golpe chegou antes: se ele matou, derrubou ou petrificou, o machado fica na mão)
            // (a revisão: caindo também não; o golpe que derruba chega antes)
            if (z == null || z.Geracao != geracao || z.Morto || z.SemComando || z.Petrificado || z.EhChefe || z.FaseDoEquilibrio == Zumbi.Fase.Caindo) return;
            if (z.hitboxes == null || osso >= z.hitboxes.Length || z.hitboxes[osso] == null) return;
            var jogador = cliente.PlayerObject.transform;
            if ((z.transform.position - jogador.position).sqrMagnitude > 4.5f * 4.5f) return;
            int noZumbi = 0;
            for (int i = 0; i < _machadosNosZumbis.Count; i++) if (_machadosNosZumbis[i].zumbi == id && _machadosNosZumbis[i].geracao == geracao) noZumbi++;
            if (noZumbi >= MachadosPorZumbi) return;
            // (a revisão: float.IsFinite pega o NaN e o infinito)
            if (!Finito(pos) || pos.sqrMagnitude > 3f * 3f) pos = Vector3.zero;
            float g2 = Quaternion.Dot(giro, giro);
            if (!Finito(giro) || !(g2 > 1e-6f && g2 < 1e6f)) giro = Quaternion.identity;
            giro = Quaternion.Normalize(giro);
            if (!Finito(escala)) escala = Vector3.one;
            escala = new Vector3(Mathf.Clamp(escala.x, 0.05f, 20f), Mathf.Clamp(escala.y, 0.05f, 20f), Mathf.Clamp(escala.z, 0.05f, 20f));
            var inv = cliente.PlayerObject.GetComponent<InventarioJogador>();
            if (inv == null || !inv.TirarParaCravar(idNaMochila, out var it)) return;
            while (_machadosNosZumbis.Count >= MaxMachadosNosZumbis)
            {
                var velho = _machadosNosZumbis[0];
                _machadosNosZumbis.RemoveAt(0);
                NoChao(velho, PosicaoDoMachado(velho));
            }
            _machadosNosZumbis.Add(new MachadoNoZumbi
            {
                chave = _proximoMachadoNoZumbi++, zumbi = id, geracao = geracao, osso = osso, pos = pos, giro = giro, escala = escala,
                item = it.item, desgaste = it.desgaste, cores = it.cores,
            });
            if (_proximoMachadoNoZumbi == 0) _proximoMachadoNoZumbi = 1;
            inv.AvisarDoMachadoNoZumbi();
        }

        // ------------------------------------------------------------------ para onde o machado vai (no anfitrião)

        /// <summary>
        /// No anfitrião: o zumbi morreu (<see cref="SaqueDosZumbis.AoMorrer"/>, 'morto') ou voltou ao pool sem morrer (o
        /// Devolver: longe de todos, o fim da partida). Os machados cravados nele caem no chão, do lado do corpo (um de cada lado,
        /// para não sumirem embaixo dele). (A revisão: no chão, e não no recipiente do corpo, que some em 10 min, tem teto e não
        /// vai no save; o item no chão fica e vai no save.)
        /// </summary>
        internal void SoltarMachadosNoChao(Zumbi z, bool morto = false)
        {
            if (!IsServer || z == null || _machadosNosZumbis.Count == 0) return;
            var p = z.transform.position;
            var empurrao = morto ? Quaternion.Euler(0f, z.DirecaoDaMorte, 0f) * Vector3.forward : z.transform.forward;
            empurrao.y = 0f;
            empurrao = empurrao.sqrMagnitude > 1e-4f ? empurrao.normalized : Vector3.forward;
            var lado = Vector3.Cross(Vector3.up, empurrao);
            int n = 0;
            for (int i = _machadosNosZumbis.Count - 1; i >= 0; i--)
            {
                var m = _machadosNosZumbis[i];
                if (m.zumbi != z.Id || m.geracao != z.Geracao) continue;
                _machadosNosZumbis.RemoveAt(i);
                float s = (n & 1) == 0 ? 1f : -1f;
                var desvio = empurrao * (0.5f - 0.35f * (n / 2));
                NoChao(m, DoLadoDoCorpo(p, desvio + lado * (0.6f * s), desvio - lado * (0.6f * s)));
                n++;
            }
        }

        // (a verificação) o ponto do lado do corpo sem atravessar a parede, a porta ou o carro (colado na parede, ele ia para o
        // cômodo do outro lado ou para baixo do carro): o lado pedido, se não der o outro, e se não der o pé do corpo
        static Vector3 DoLadoDoCorpo(Vector3 p, Vector3 desvio, Vector3 outro)
        {
            if (Livre(p, desvio, out var q)) return q;
            if (Livre(p, outro, out q)) return q;
            // (a conferência: numa ponte estreita, metade do afastamento, antes do pé do corpo)
            if (Livre(p, desvio * 0.5f, out q)) return q;
            if (Livre(p, outro * 0.5f, out q)) return q;
            return p;
        }

        static bool Livre(Vector3 p, Vector3 desvio, out Vector3 q)
        {
            var de = p + Vector3.up * 0.5f;
            float d = desvio.magnitude;
            q = p + desvio;
            if (d < 1e-3f) return true;
            var rumo = desvio / d;
            if (Physics.SphereCast(de, 0.1f, rumo, out var bate, d, Solidos, QueryTriggerInteraction.Ignore))
            {
                float ate = bate.distance - 0.2f;
                if (ate < 0.15f) return false;
                q = p + rumo * ate;
            }
            // (a conferência de 05/12/2026: e com chão perto da altura do corpo; na beira do píer, o ponto do lado ficava sobre a
            // água, e o machado parava no ar ou ia para o fundo)
            return ChaoPerto(q, p.y);
        }

        static bool ChaoPerto(Vector3 q, float altura) =>
            Physics.Raycast(new Vector3(q.x, altura + 0.5f, q.z), Vector3.down, 1.2f, NoChaoDe, QueryTriggerInteraction.Ignore);

        // o que segura o machado no caminho (as paredes, as portas, os carros), sem a água, os zumbis, os corpos, os
        // jogadores, os sobreviventes e os bichos
        const int Solidos = ~((1 << 2) | (1 << 4) | (1 << 6) | (1 << 7) | (1 << 8) | (1 << JogadorRede.CamadaJogador) | (1 << 10) | (1 << 12) | (1 << 14) | (1 << 16));

        static void NoChao(in MachadoNoZumbi m, Vector3 onde) =>
            ItensNoMundo.Instancia?.Criar(m.item, Apoio(onde), Random.Range(0f, 360f), -1, m.desgaste, m.cores);

        const int NoChaoDe = ~((1 << 2) | (1 << 6) | (1 << 7) | (1 << 8) | (1 << JogadorRede.CamadaJogador) | (1 << 10) | (1 << Vehicles.Carro.CamadaVeiculo)
                               | (1 << 12) | (1 << 14) | (1 << 16));

        // o chão embaixo do ponto
        static Vector3 Apoio(Vector3 p)
        {
            // (a verificação: nem em cima do carro, do sobrevivente ou do bicho, que andam e deixavam o machado no ar)
            if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out var chao, 4f, NoChaoDe, QueryTriggerInteraction.Ignore))
                return chao.point + Vector3.up * 0.02f;
            return p;
        }

        // onde está o machado agora (o pé do zumbi dele; sem ele, a origem)
        Vector3 PosicaoDoMachado(in MachadoNoZumbi m)
        {
            var z = m.zumbi < MaxZumbis ? _porId[m.zumbi] : null;
            return z != null && z.Geracao == m.geracao ? z.transform.position : Vector3.zero;
        }

        /// <summary>No anfitrião, o save: os machados nos zumbis vão para o chão do save, no pé de cada um (o zumbi não volta).</summary>
        public List<(Item item, Vector3 apoio, float giro, byte desgaste, ulong cores)> MachadosParaOSave()
        {
            var lista = new List<(Item, Vector3, float, byte, ulong)>();
            if (!IsServer) return lista;
            for (int i = 0; i < _machadosNosZumbis.Count; i++)
            {
                var m = _machadosNosZumbis[i];
                var z = m.zumbi < MaxZumbis ? _porId[m.zumbi] : null;
                if (z == null || z.Geracao != m.geracao) continue;
                lista.Add((m.item, Apoio(z.transform.position), z.transform.eulerAngles.y, m.desgaste, m.cores));
            }
            return lista;
        }

        static bool Finito(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        static bool Finito(Quaternion q) => float.IsFinite(q.x) && float.IsFinite(q.y) && float.IsFinite(q.z) && float.IsFinite(q.w);

        /// <summary>Os testes: quantos machados estão cravados em zumbis agora.</summary>
        public int MachadosNosZumbis => _machadosNosZumbis.Count;
    }
}
