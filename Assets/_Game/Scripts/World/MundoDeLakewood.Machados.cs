using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.World
{
    /// <summary>
    /// Um machado cravado na madeira (05/12/2026, a pedido: "O machado ficar preso em alguns hits na árvore"; Docs/30, a
    /// etapa 4): quem estava com ele preso largou o cabo (andou, apertou o G, levou um golpe forte, entrou na água ou no
    /// carro). O item (o desgaste e as cores), a madeira (a chave da árvore em pé ou do tronco caído) e a pose dele, como
    /// estava na mão. Vai pela rede (<see cref="MundoDeLakewood"/>) e no save.
    /// </summary>
    [System.Serializable]
    public struct MachadoCravado : INetworkSerializeByMemcpy, System.IEquatable<MachadoCravado>
    {
        public ushort id;
        public Item item;
        public byte desgaste;
        public ulong cores;
        /// <summary>A chave da árvore (em pé) ou do tronco caído.</summary>
        public long chave;
        /// <summary>0: na árvore em pé; 1: no tronco caído.</summary>
        public byte onde;
        public Vector3 pos;
        public Quaternion giro;
        /// <summary>A escala da peça na mão (o machado fica do mesmo tamanho).</summary>
        public Vector3 escala;

        public bool Equals(MachadoCravado o) => id == o.id && item == o.item && desgaste == o.desgaste && cores == o.cores && chave == o.chave
                                                && onde == o.onde && pos.Equals(o.pos) && giro.Equals(o.giro) && escala.Equals(o.escala);
    }

    /// <summary>
    /// Os machados cravados na madeira do Lakewood (05/12/2026, Docs/30, a etapa 4): a lista (o anfitrião escreve), o E que
    /// pega de volta, e o machado que cai no chão quando a árvore cai ou o tronco é cortado. Cada máquina desenha os dela.
    /// </summary>
    public partial class MundoDeLakewood
    {
        NetworkList<MachadoCravado> _machados;
        ushort _proximoMachado = 1;
        readonly Dictionary<ushort, GameObject> _machadosNaCena = new Dictionary<ushort, GameObject>();
        public const float AlcanceDoMachadoCravado = 3.8f;

        void IniciarOsMachados()
        {
            _machados = new NetworkList<MachadoCravado>();
            _machados.OnListChanged += _ => AcertarMachados();
        }

        void AoNascerOsMachados() => AcertarMachados();

        void AoSumirOsMachados()
        {
            foreach (var go in _machadosNaCena.Values) if (go != null) Destroy(go);
            _machadosNaCena.Clear();
        }

        /// <summary>Os machados cravados (o save).</summary>
        public List<MachadoCravado> MachadosCravados()
        {
            var c = new List<MachadoCravado>(_machados != null ? _machados.Count : 0);
            if (_machados != null) foreach (var m in _machados) c.Add(m);
            return c;
        }

        /// <summary>No anfitrião: os machados cravados de um save (com ids novos).</summary>
        public void RestaurarMachados(IEnumerable<MachadoCravado> machados)
        {
            if (!IsServer || _machados == null) return;
            _machados.Clear();
            if (machados == null) return;
            foreach (var m in machados)
            {
                if (m.item != Item.Machado) continue;
                var c = m;
                if (!Finito(c.pos)) continue;   // (a revisão: um save estragado não põe nada no infinito)
                c.id = _proximoMachado++;
                if (_proximoMachado == 0) _proximoMachado = 1;
                float g2 = Quaternion.Dot(c.giro, c.giro);
                c.giro = Finito(c.giro) && g2 > 1e-6f && g2 < 1e6f ? Quaternion.Normalize(c.giro) : Quaternion.identity;
                if (!Finito(c.escala) || c.escala.x <= 0.001f || c.escala.y <= 0.001f || c.escala.z <= 0.001f
                    || c.escala.x > 20f || c.escala.y > 20f || c.escala.z > 20f) c.escala = Vector3.one;
                // (a madeira do save já foi embora: o machado fica no chão embaixo dele)
                if (!MadeiraExiste(c.chave, c.onde == 1) || _machados.Count >= 32)
                {
                    NoChao(c.item, c.pos, c.giro, c.desgaste, c.cores);
                    continue;
                }
                _machados.Add(c);
            }
        }

        // ------------------------------------------------------------------ cravar e pegar

        /// <summary>No dono: largou o cabo do machado preso (o id dele na mochila), que fica cravado na madeira, na pose da mão.</summary>
        public void PedirCravar(ushort idNaMochila, long chave, bool deitado, float inicio, Vector3 pos, Quaternion giro, Vector3 escala)
        {
            if (IsSpawned) CravarRpc(idNaMochila, chave, deitado, inicio, pos, giro, escala);
        }

        [Rpc(SendTo.Server)]
        void CravarRpc(ushort idNaMochila, long chave, bool deitado, float inicio, Vector3 pos, Quaternion giro, Vector3 escala, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            if (!NetworkManager.ConnectedClients.TryGetValue(quem, out var cliente) || cliente.PlayerObject == null) return;
            var inv = cliente.PlayerObject.GetComponent<InventarioJogador>();
            if (inv == null) return;
            inv.EsquecerOMachadoPreso();   // (o dono largou: o que ele avisou ao prender já não vale)
            Cravar(inv, idNaMochila, chave, deitado, inicio, pos, giro, escala, out _);
        }

        /// <summary>
        /// Só no anfitrião (a revisão de 05/12/2026, <see cref="InventarioJogador.SoltarOMachadoPreso"/>): um golpe forte, cair,
        /// desmaiar ou morrer largam o cabo pelo dono, do que ele avisou ao prender. Falso se o machado não estava na mochila;
        /// 'noChao': a madeira já tinha ido embora, e ele caiu no chão.
        /// </summary>
        public bool CravarPeloAnfitriao(InventarioJogador inv, ushort idNaMochila, long chave, bool deitado, float inicio, Vector3 pos, Quaternion giro,
                                        Vector3 escala, out bool noChao)
        {
            noChao = false;
            return IsServer && inv != null && Cravar(inv, idNaMochila, chave, deitado, inicio, pos, giro, escala, out noChao);
        }

        // no anfitrião: o machado 'idNaMochila' sai da mochila e fica cravado na madeira, na pose da mão; ou no chão, se ela foi
        // embora (a árvore caiu, o tronco acabou, ou uma tora saiu dele e o começo mudou: a revisão). Falso se não saiu da mochila
        bool Cravar(InventarioJogador inv, ushort idNaMochila, long chave, bool deitado, float inicio, Vector3 pos, Quaternion giro, Vector3 escala,
                    out bool noChao)
        {
            noChao = false;
            if (_machados == null) return false;
            var corpo = inv.transform.position;
            if (!Finito(pos) || (pos - corpo).sqrMagnitude > 4f * 4f) pos = corpo + Vector3.up;
            float g2 = Quaternion.Dot(giro, giro);
            if (!Finito(giro) || !(g2 > 1e-6f && g2 < 1e6f)) giro = Quaternion.identity;
            giro = Quaternion.Normalize(giro);
            if (!Finito(escala)) escala = Vector3.one;
            escala = new Vector3(Mathf.Clamp(escala.x, 0.05f, 20f), Mathf.Clamp(escala.y, 0.05f, 20f), Mathf.Clamp(escala.z, 0.05f, 20f));
            if (!inv.TirarParaCravar(idNaMochila, out var it)) return false;
            bool existe = deitado ? InicioDoTronco(chave, out float agora) && float.IsFinite(inicio) && Mathf.Abs(agora - inicio) < 0.01f
                                  : ArvoreEmPe(chave);
            if (!existe)
            {
                noChao = true;
                NoChao(it.item, pos, giro, it.desgaste, it.cores);
                return true;
            }
            while (_machados.Count >= 32) { var velho = _machados[0]; _machados.RemoveAt(0); NoChao(velho.item, velho.pos, velho.giro, velho.desgaste, velho.cores); }
            _machados.Add(new MachadoCravado
            {
                id = _proximoMachado++, item = it.item, desgaste = it.desgaste, cores = it.cores, chave = chave, onde = (byte)(deitado ? 1 : 0),
                pos = pos, giro = giro, escala = escala,
            });
            if (_proximoMachado == 0) _proximoMachado = 1;
            return true;
        }

        // (a revisão: float.IsFinite pega o NaN e o infinito; o IsNaN deixava passar o infinito)
        static bool Finito(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        static bool Finito(Quaternion q) => float.IsFinite(q.x) && float.IsFinite(q.y) && float.IsFinite(q.z) && float.IsFinite(q.w);

        // a madeira ainda está lá (em qualquer máquina): a árvore em pé, ou o tronco caído
        bool MadeiraExiste(long chave, bool deitado) => deitado ? InicioDoTronco(chave, out _) : ArvoreEmPe(chave);

        /// <summary>A árvore desta chave ainda está em pé (em qualquer máquina).</summary>
        public bool ArvoreEmPe(long chave) => _arvoresCortadas != null && !_arvoresCortadas.Contains(chave);

        /// <summary>O tronco caído desta chave está no chão, e onde ele começa agora (m do pé: muda quando uma tora sai).</summary>
        public bool InicioDoTronco(long chave, out float inicio)
        {
            inicio = 0f;
            if (_troncos == null) return false;
            // (a revisão: pelo índice; o foreach da NetworkList aloca, e isto roda a cada quadro com o machado preso)
            for (int i = 0; i < _troncos.Count; i++)
            {
                var t = _troncos[i];
                if (t.chave != chave) continue;
                inicio = t.inicio;
                return true;
            }
            return false;
        }

        /// <summary>No dono: o E no machado cravado.</summary>
        public void PedirPegarMachado(ushort id, InventarioJogador quem)
        {
            if (!IsSpawned || quem == null) return;
            quem.AvisarQuePegou();
            PegarMachadoRpc(id);
        }

        [Rpc(SendTo.Server)]
        void PegarMachadoRpc(ushort id, RpcParams parametros = default)
        {
            ulong quem = parametros.Receive.SenderClientId;
            if (_machados == null || !NetworkManager.ConnectedClients.TryGetValue(quem, out var cliente) || cliente.PlayerObject == null) return;
            int i = IndiceDoMachado(id);
            if (i < 0) return;
            var m = _machados[i];
            if ((cliente.PlayerObject.transform.position + Vector3.up - m.pos).sqrMagnitude > AlcanceDoMachadoCravado * AlcanceDoMachadoCravado) return;
            var inv = cliente.PlayerObject.GetComponent<InventarioJogador>();
            if (inv == null) return;
            if (!inv.Receber(m.item, 1, m.desgaste, m.cores))
            {
                AvisoRpc("Sem espaço na mochila para o machado", RpcTarget.Single(quem, RpcTargetUse.Temp));
                return;
            }
            _machados.RemoveAt(i);
        }

        int IndiceDoMachado(ushort id)
        {
            if (_machados == null) return -1;
            for (int i = 0; i < _machados.Count; i++) if (_machados[i].id == id) return i;
            return -1;
        }

        /// <summary>O machado cravado com este id está na lista (em todas as máquinas).</summary>
        public bool TemOMachado(ushort id) => IndiceDoMachado(id) >= 0;

        // no anfitrião: os machados cravados nesta madeira caem no chão (a árvore caiu, o tronco foi cortado ou acabou)
        void SoltarMachados(long chave, bool deitado)
        {
            if (!IsServer || _machados == null) return;
            byte onde = (byte)(deitado ? 1 : 0);
            for (int i = _machados.Count - 1; i >= 0; i--)
            {
                var m = _machados[i];
                if (m.chave != chave || m.onde != onde) continue;
                _machados.RemoveAt(i);
                NoChao(m.item, m.pos, m.giro, m.desgaste, m.cores);
            }
        }

        // o machado no chão embaixo de onde estava
        void NoChao(Item item, Vector3 pos, Quaternion giro, byte desgaste, ulong cores)
        {
            var chao = LakewoodNaCena.DasArvores != null && LakewoodNaCena.DasArvores.TemChao ? LakewoodNaCena.DasArvores : null;   // (06/12/2026: o chão plano das árvores do teste também)
            var apoio = pos;
            apoio.y = chao != null ? chao.AlturaDoChao(pos.x, pos.z) + 0.02f : pos.y - 1f;
            ItensNoMundo.Instancia?.Criar(item, apoio, giro.eulerAngles.y, 1, desgaste, cores);
        }

        // ------------------------------------------------------------------ o desenho (em cada máquina)

        void AcertarMachados()
        {
            var vistos = new HashSet<ushort>();
            if (_machados != null)
                foreach (var m in _machados)
                {
                    vistos.Add(m.id);
                    if (_machadosNaCena.TryGetValue(m.id, out var go) && go != null) continue;
                    _machadosNaCena[m.id] = NovoMachadoNaCena(m);
                }
            var foram = new List<ushort>();
            foreach (var kv in _machadosNaCena) if (!vistos.Contains(kv.Key)) foram.Add(kv.Key);
            foreach (var k in foram)
            {
                if (_machadosNaCena[k] != null) Destroy(_machadosNaCena[k]);
                _machadosNaCena.Remove(k);
            }
        }

        GameObject NovoMachadoNaCena(MachadoCravado m)
        {
            var go = new GameObject($"Machado cravado {m.id}");
            go.transform.SetPositionAndRotation(m.pos, m.giro);
            go.transform.localScale = m.escala.x > 0.001f && m.escala.y > 0.001f && m.escala.z > 0.001f ? m.escala : Vector3.one;
            var mf = go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.On;
            // a malha e o material da peça na mão do corpo (a mesma pose: a origem no cabo, onde a mão segura)
            if (JogadorRede.MalhaDaPecaNaMao(m.item, out var malha, out var materiais))
            {
                mf.sharedMesh = malha;
                r.sharedMaterials = materiais;
            }
            else if (ItensNoMundo.Instancia != null)
            {
                mf.sharedMesh = ItensNoMundo.Instancia.MalhaDe(m.item);
                r.sharedMaterials = ItensNoMundo.Instancia.MateriaisDe(m.item);
            }
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            if (mf.sharedMesh != null)
            {
                var b = mf.sharedMesh.bounds;
                col.center = b.center;
                col.size = Vector3.Max(b.size + Vector3.one * 0.06f, Vector3.one * 0.14f);
            }
            var e = go.AddComponent<MachadoCravadoNaMira>();
            e.mundo = this;
            e.id = m.id;
            e.item = m.item;
            return go;
        }
    }

    /// <summary>O E no machado cravado na madeira (05/12/2026, Docs/30): "Pegar o machado".</summary>
    public class MachadoCravadoNaMira : Interagivel
    {
        public MundoDeLakewood mundo;
        public ushort id;
        public Item item;

        public override string Dica(ArmaJogador quem)
        {
            var inventario = quem != null ? quem.Inventario : null;
            if (inventario == null || mundo == null || !mundo.TemOMachado(id)) return null;
            return inventario.DicaDePegar(item);
        }

        public override void Usar(ArmaJogador quem)
        {
            if (mundo != null && quem != null) mundo.PedirPegarMachado(id, quem.Inventario);
        }

        public const int Pegar = 0;
        string _dica, _texto;
        bool _cabe;

        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            string d = Dica(quem);
            if (d == null) return;
            if (d != _dica)
            {
                _dica = d;
                _cabe = d.StartsWith("[E]", System.StringComparison.Ordinal);
                _texto = _cabe ? d.Substring(3).TrimStart() : d;
            }
            lista.Add(new OpcaoDoE { texto = _texto, pronto = !_cabe, dono = this, id = _cabe ? Pegar : -1 });
        }

        public override void UsarOpcao(ArmaJogador quem, int opcao)
        {
            if (opcao == Pegar) Usar(quem);
        }
    }
}
