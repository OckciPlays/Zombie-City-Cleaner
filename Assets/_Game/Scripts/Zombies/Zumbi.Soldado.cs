using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Zombies
{
    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10b, o projeto 8.2 e 8.3) O soldado do Fort Crowley: um Oco de farda, com o capacete na
    /// cabeça e o colete no peito (as malhas do <see cref="EquipamentoDoSoldado"/>, o K3). É um Oco como os outros no Pensar (o sol
    /// também vale para ele); só o dano muda, no corpo do <see cref="ArmaduraDoLugar"/> (no anfitrião, no LevarTiro, depois do
    /// SoltarSePreso; o Brutamonte e o chefe saem antes):
    /// <list type="bullet">
    /// <item>na cabeça, com o capacete: o primeiro tiro não fere (dano 0) e o capacete cai (um corpo rígido solto por 20 s, sem
    /// rede); o golpe de arma branca na cabeça tira 60% e o capacete fica;</item>
    /// <item>no tronco: o colete tira a metade (sempre).</item>
    /// </list>
    /// Quem é soldado: o anfitrião marca no Povoar dos lugares (a VagaDoLugar.soldado, sorteada pela semente da vaga no
    /// ZumbisDoLugarC.DoForte) com <see cref="VirarSoldado"/>; a cópia recebe pelos 2 bits do byte do especial (o 1, soldado; o 2,
    /// sem o capacete), e o capacete da cópia cai no quadro em que o bit chega. Sai no pool (<see cref="TirarOSoldado"/>, pelo
    /// ZerarEspecial). As peças aparecem e somem com o corpo (o <see cref="SoldadoNoCorpo"/> copia o renderer da pele a cada quadro:
    /// o AtualizarRenderers do Zumbi.cs não é deste módulo).
    /// </summary>
    public partial class Zumbi
    {
        /// <summary>Um Oco de farda (o capacete e o colete).</summary>
        public bool Soldado { get; private set; }
        /// <summary>O capacete já caiu (o tiro na cabeça): a cabeça fica sem proteção.</summary>
        public bool SemCapacete { get; private set; }

        /// <summary>
        /// Onde as peças vão, no espaço do corpo em repouso, a partir do osso (o capacete: o meio da testa, a origem dele, acima e um
        /// pouco à frente do osso da cabeça; o colete: o meio do peito, um pouco acima do osso do peito). A conferir na foto do Play.
        /// </summary>
        public static readonly Vector3 CapaceteNoOsso = new Vector3(0f, 0.11f, 0.015f), ColeteNoOsso = new Vector3(0f, 0.05f, 0f);

        const string NomeDoCapacete = "Soldado: o capacete", NomeDoColete = "Soldado: o colete";
        /// <summary>Até onde um jogador com uma arma branca na mão conta como o golpe (m): o ArmaduraDoLugar não sabe a arma.</summary>
        const float GolpeAte = 3f;

        GameObject _capacete, _colete;
        SoldadoNoCorpo _soldadoNoCorpo;

        /// <summary>Os 2 bits do soldado no byte do especial (o Oco): 1 soldado, 2 sem o capacete.</summary>
        internal byte SoldadoNaRede => Soldado ? (byte)(1 | (SemCapacete ? 2 : 0)) : (byte)0;

        /// <summary>No anfitrião (o Povoar do lugar, o F1): o Oco vira soldado, com o capacete e o colete. Só nos Ocos.</summary>
        public void VirarSoldado()
        {
            if (tipo != TipoDeZumbi.Oco) return;
            TirarOSoldado();
            Soldado = true;
            SemCapacete = false;
            VestirOSoldado(true);
        }

        /// <summary>No pool (o ZerarEspecial) e quando o bit some: sem farda, sem as peças.</summary>
        public void TirarOSoldado()
        {
            Soldado = false;
            SemCapacete = false;
            ApagarAPeca(ref _capacete);
            ApagarAPeca(ref _colete);
            if (_soldadoNoCorpo != null)
            {
                _soldadoNoCorpo.pecas.Clear();
                _soldadoNoCorpo.enabled = false;
            }
        }

        // a cópia: os 2 bits chegaram (comEfeito: não é o primeiro pacote, o capacete cai com física)
        void ReceberSoldado(byte valor, bool comEfeito)
        {
            bool soldado = (valor & 1) != 0, semCapacete = (valor & 2) != 0;
            if (!soldado)
            {
                if (Soldado) TirarOSoldado();
                return;
            }
            if (!Soldado)
            {
                Soldado = true;
                SemCapacete = semCapacete;
                VestirOSoldado(!semCapacete);
                return;
            }
            if (semCapacete && !SemCapacete) DerrubarOCapacete(comEfeito);
        }

        // o corpo do gancho da Parte C (Zumbi.ParteC.cs; chamado no LevarTiro, só no anfitrião e só nos Ocos e nos Corredores)
        partial void ArmaduraDoLugar(RegiaoDoCorpo regiao, ref float dano)
        {
            if (!Soldado || tipo != TipoDeZumbi.Oco || dano <= 0f) return;
            if (regiao == RegiaoDoCorpo.Cabeca)
            {
                if (SemCapacete) return;
                float antes = dano;
                if (GolpeDeArmaBranca())
                {
                    dano *= RegrasDoLote3.CapaceteNaBranca;
                    Debug.Log($"[Soldado] o capacete segurou parte do golpe: {antes:0} → {dano:0} (zumbi {Id})");
                    return;
                }
                dano = 0f;
                DerrubarOCapacete(true);
                Debug.Log($"[Soldado] o capacete segurou o tiro (zumbi {Id})");
            }
            else if (regiao == RegiaoDoCorpo.Tronco)
            {
                float antes = dano;
                dano *= RegrasDoLote3.ColeteNoTronco;
                Debug.Log($"[Soldado] colete: {antes:0} → {dano:0}");
            }
        }

        // o golpe de arma branca: o ArmaduraDoLugar não recebe a arma nem o autor; um jogador a até 3 m com uma arma branca na mão
        // conta como o golpe (o tiro de tão perto, com a pistola na mão, não passa por aqui: a arma na mão é de fogo)
        bool GolpeDeArmaBranca()
        {
            if (_m == null) return false;
            var p = transform.position;
            for (int k = 0; k < _m.QuantosJogadores; k++)
            {
                var j = _m.Jogadores[k].jogador;
                if (j == null) continue;
                var d = _m.Jogadores[k].pes - p;
                d.y = 0f;
                if (d.sqrMagnitude <= GolpeAte * GolpeAte && Itens.EhBranca(j.NaMao)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ as peças

        // o capacete (se ainda está na cabeça) e o colete, presos aos ossos da cabeça e do peito, na pose do corpo em repouso (o
        // molde do EquipamentoNoCorpo.Por)
        void VestirOSoldado(bool comCapacete)
        {
            var material = MaterialDaFarda();
            if (material == null || raizDoModelo == null) return;
            var molde = _m != null && _m.modelos != null && modelo >= 0 && modelo < _m.modelos.Length ? _m.modelos[modelo] : null;
            var referencia = molde != null ? molde.raizDoModelo : null;
            var cabeca = Osso(CorpoDeZumbi.ParteCabeca, "head");
            var peito = Osso(1, "chest");
            if (comCapacete && cabeca != null) _capacete = PorNoOsso(referencia, cabeca, NomeDoCapacete, EquipamentoDoSoldado.Capacete(), material, CapaceteNoOsso);
            if (peito != null) _colete = PorNoOsso(referencia, peito, NomeDoColete, EquipamentoDoSoldado.Colete(), material, ColeteNoOsso);
            if (_soldadoNoCorpo == null)
            {
                _soldadoNoCorpo = gameObject.AddComponent<SoldadoNoCorpo>();
                _soldadoNoCorpo.zumbi = this;
            }
            _soldadoNoCorpo.pecas.Clear();
            if (_capacete != null) _soldadoNoCorpo.pecas.Add(_capacete.GetComponent<Renderer>());
            if (_colete != null) _soldadoNoCorpo.pecas.Add(_colete.GetComponent<Renderer>());
            _soldadoNoCorpo.enabled = true;
            _soldadoNoCorpo.Copiar(true);
        }

        // o osso da parte (Zumbi.partes, na ordem do CorpoDeZumbi.Partes: 1 o peito, 2 a cabeça); sem ele, pelo nome
        Transform Osso(int parte, string nome)
        {
            if (partes != null && parte < partes.Length && partes[parte] != null) return partes[parte];
            if (raizDoModelo == null) return null;
            foreach (var t in raizDoModelo.GetComponentsInChildren<Transform>(true))
                if (t.name == nome) return t;
            return null;
        }

        // uma peça presa ao osso: a origem dela no osso em repouso + o deslocamento, girada como o corpo (a frente em +z); sem o
        // molde, no osso como ele está agora
        GameObject PorNoOsso(Transform referencia, Transform osso, string nome, Mesh malha, Material material, Vector3 deslocamento)
        {
            if (malha == null) return null;
            var go = new GameObject(nome);
            go.layer = gameObject.layer;
            go.transform.SetParent(osso, false);
            Transform ossoRef = null;
            if (referencia != null)
                foreach (var t in referencia.GetComponentsInChildren<Transform>(true))
                    if (t.name == osso.name) { ossoRef = t; break; }
            if (ossoRef != null)
            {
                var ossoNoCorpo = referencia.worldToLocalMatrix * ossoRef.localToWorldMatrix;
                var pos = (Vector3)ossoNoCorpo.GetColumn(3) + deslocamento;
                var local = ossoNoCorpo.inverse * Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one);
                go.transform.localPosition = local.GetColumn(3);
                go.transform.localRotation = Quaternion.LookRotation(local.GetColumn(2), local.GetColumn(1));
                go.transform.localScale = new Vector3(((Vector3)local.GetColumn(0)).magnitude, ((Vector3)local.GetColumn(1)).magnitude, ((Vector3)local.GetColumn(2)).magnitude);
            }
            else
            {
                go.transform.position = osso.position + (raizDoModelo != null ? raizDoModelo.rotation : transform.rotation) * deslocamento;
                go.transform.rotation = raizDoModelo != null ? raizDoModelo.rotation : transform.rotation;
            }
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // o capacete sai da cabeça: com efeito (e o corpo à vista), um corpo rígido cai dali e some em 20 s (sem rede: cada
        // máquina derruba o seu)
        void DerrubarOCapacete(bool comEfeito)
        {
            SemCapacete = true;
            if (_capacete == null) return;
            var r = _capacete.GetComponent<Renderer>();
            if (comEfeito && r != null && r.enabled && _capacete.activeInHierarchy) CapaceteNoChao(_capacete.transform, r.sharedMaterial);
            if (_soldadoNoCorpo != null) _soldadoNoCorpo.pecas.Remove(r);
            ApagarAPeca(ref _capacete);
        }

        void CapaceteNoChao(Transform de, Material material)
        {
            var malha = EquipamentoDoSoldado.Capacete();
            if (malha == null) return;
            var go = new GameObject("Soldado: o capacete no chão");
            go.layer = CorpoDeZumbi.Camada;   // (bate no cenário e nos corpos; o tiro passa, os jogadores atravessam)
            go.transform.SetPositionAndRotation(de.position, de.rotation);
            go.transform.localScale = de.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var b = malha.bounds;
            var caixa = go.AddComponent<BoxCollider>();
            caixa.center = b.center;
            caixa.size = Vector3.Max(b.size, Vector3.one * 0.05f);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1.4f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var tras = -transform.forward;
            tras.y = 0f;
            var lado = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            rb.linearVelocity = Vector3.up * Random.Range(1.8f, 2.6f) + tras.normalized * Random.Range(0.6f, 1.4f) + lado * 0.6f;
            rb.angularVelocity = Random.insideUnitSphere * 8f;
            Destroy(go, RegrasDoLote3.SegundosDoCapaceteNoChao);
        }

        static void ApagarAPeca(ref GameObject peca)
        {
            if (peca == null) return;
            peca.SetActive(false);   // (o Destroy só vale no fim do quadro)
            Destroy(peca);
            peca = null;
        }

        // o material da paleta do kit (o das casas do Lakewood, na época); sem o Lakewood, o dos itens
        static Material MaterialDaFarda()
        {
            var lw = LakewoodNaCena.Instancia;
            if (lw != null)
            {
                var m = lw.materialDasCasas != null ? lw.materialDasCasas : lw.materialDaCidade;
                if (m != null) return LakewoodNaCena.NaEpoca(m);
            }
            return ItensNoMundo.Instancia != null ? ItensNoMundo.Instancia.material : null;
        }
    }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F10b) As peças do soldado aparecem e somem com o corpo dele: a cada quadro (depois do
    /// AtualizarRenderers), o ligado e a sombra da pele vão para elas. Ligado só no zumbi soldado (o resto do pool, desligado).
    /// Sem rede.
    /// </summary>
    sealed class SoldadoNoCorpo : MonoBehaviour
    {
        internal Zumbi zumbi;
        internal readonly List<Renderer> pecas = new List<Renderer>(2);
        bool _ligado = true;
        ShadowCastingMode _sombra = ShadowCastingMode.On;

        void LateUpdate() => Copiar(false);

        /// <summary>Copia o ligado e a sombra da pele (sempre, com 'forcar'; senão, só se mudou).</summary>
        internal void Copiar(bool forcar)
        {
            if (zumbi == null || zumbi.renderers == null || zumbi.renderers.Length == 0) return;
            var pele = zumbi.renderers[0];
            bool ligado = pele != null && pele.enabled;
            var sombra = pele != null ? pele.shadowCastingMode : ShadowCastingMode.On;
            if (!forcar && ligado == _ligado && sombra == _sombra) return;
            _ligado = ligado;
            _sombra = sombra;
            foreach (var r in pecas)
            {
                if (r == null) continue;
                r.enabled = ligado;
                r.shadowCastingMode = sombra;
            }
        }
    }
}
