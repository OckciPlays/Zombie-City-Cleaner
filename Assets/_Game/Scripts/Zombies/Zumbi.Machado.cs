using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// O machado cravado neste zumbi (05/12/2026, Docs/30: "Vivo, e ele leva"): o desenho, preso no osso da hitbox onde pegou,
    /// em cada máquina (o anfitrião e as cópias). Quem decide é a lista do <see cref="ZombieManager"/> (ZombieManager.Machados.cs).
    /// Aparece e some com o corpo (como a mochila: <see cref="AtualizarRenderers"/>).
    /// </summary>
    public partial class Zumbi
    {
        readonly Dictionary<ushort, MeshRenderer> _machadosNoCorpo = new Dictionary<ushort, MeshRenderer>();

        internal bool TemOMachado(ushort chave) => _machadosNoCorpo.ContainsKey(chave);
        internal bool TemAlgumMachado => _machadosNoCorpo.Count > 0;
        internal Dictionary<ushort, MeshRenderer>.KeyCollection ChavesDosMachados => _machadosNoCorpo.Keys;   // (sem alocar no foreach)

        internal void PorOMachado(in MachadoNoZumbi m)
        {
            if (hitboxes == null || m.osso >= hitboxes.Length || hitboxes[m.osso] == null || _machadosNoCorpo.ContainsKey(m.chave)) return;
            var osso = hitboxes[m.osso].transform;
            var go = new GameObject($"Machado no zumbi {m.chave}");
            go.layer = gameObject.layer;
            go.transform.SetParent(osso, false);
            go.transform.localPosition = m.pos;
            go.transform.localRotation = m.giro;
            // (a escala de mundo da peça na mão, desfeita da escala do osso)
            var e = osso.lossyScale;
            go.transform.localScale = new Vector3(m.escala.x / Mathf.Max(1e-4f, Mathf.Abs(e.x)), m.escala.y / Mathf.Max(1e-4f, Mathf.Abs(e.y)),
                                                  m.escala.z / Mathf.Max(1e-4f, Mathf.Abs(e.z)));
            var mf = go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            // (a revisão: a sombra é a do corpo; de longe, ele não faz, e o machado fazia sozinho no chão)
            r.shadowCastingMode = renderers != null && renderers.Length > 0 && renderers[0] != null ? renderers[0].shadowCastingMode : ShadowCastingMode.On;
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
            r.enabled = renderers != null && renderers.Length > 0 && renderers[0] != null ? renderers[0].enabled : true;
            _machadosNoCorpo[m.chave] = r;
        }

        internal void TirarOMachado(ushort chave)
        {
            if (!_machadosNoCorpo.TryGetValue(chave, out var r)) return;
            _machadosNoCorpo.Remove(chave);
            if (r != null) Destroy(r.gameObject);
        }

        /// <summary>Todos os machados do desenho saem (de volta ao pool, o fim da partida).</summary>
        internal void TirarOsMachados()
        {
            foreach (var r in _machadosNoCorpo.Values) if (r != null) Destroy(r.gameObject);
            _machadosNoCorpo.Clear();
        }

        // o machado aparece e some com o corpo
        void MostrarOsMachados(bool ligado)
        {
            if (_machadosNoCorpo.Count == 0) return;
            foreach (var r in _machadosNoCorpo.Values) if (r != null) r.enabled = ligado;
        }

        // e faz sombra junto com ele (o AplicarNivel: perto, sim; de longe, não)
        void SombraDosMachados(ShadowCastingMode sombra)
        {
            if (_machadosNoCorpo.Count == 0) return;
            foreach (var r in _machadosNoCorpo.Values) if (r != null) r.shadowCastingMode = sombra;
        }
    }
}
