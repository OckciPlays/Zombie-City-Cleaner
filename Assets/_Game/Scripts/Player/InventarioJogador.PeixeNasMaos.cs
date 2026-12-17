using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O peixe grande nas duas mãos (16/12/2026, a pedido do Pedro: "qualquer peixe acima de 40 kilos deveria ser pego e
    /// carregado pelas duas mãos igual funciona com o pneu, como se fosse pesado e difícil de carregar"). Como o pneu
    /// (<see cref="PneuNasMaos"/>): o peixe de <see cref="PeixeNaMochila.DagPesado"/> ou mais nunca entra na mochila; pescado
    /// ou pego do chão, vai para as mãos (com elas ocupadas, fica no chão). Com ele, as mãos ficam ocupadas (sem arma), o
    /// jogador anda devagar, sem correr nem pular, e não entra no carro nem no caiaque (<see cref="MaosCheias"/>); o corpo o
    /// segura de pé na frente da barriga, as mãos embaixo dele (PassageiroDoCarro.Pneu.cs). O G larga aos pés; um golpe forte
    /// o derruba; o comerciante de comida compra direto das mãos.
    /// </summary>
    public partial class InventarioJogador
    {
        /// <summary>
        /// O peixe grande nas mãos: 0, nenhum; senão, o item no byte de cima (os bits 56 a 63) e as cores do peixe
        /// (<see cref="PeixeNaMochila"/>: o peso, a versão, a espécie do místico) no resto. Escrito pelo anfitrião.
        /// </summary>
        public readonly NetworkVariable<ulong> PeixeNasMaos = new(0UL, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        const ulong CoresDoPeixe = 0x00FFFFFFFFFFFFFFUL;

        public bool CarregandoPeixe => IsSpawned && PeixeNasMaos.Value != 0UL;

        /// <summary>As duas mãos ocupadas: o pneu ou o peixe grande (sem arma, devagar, sem carro nem caiaque).</summary>
        public bool MaosCheias => CarregandoPneu || CarregandoPeixe;

        /// <summary>O que ele carrega nas mãos, para os avisos ("Largue o peixe (G) para dormir").</summary>
        public string OQueCarrega => CarregandoPeixe ? "o peixe" : "o pneu";

        public Item ItemDoPeixeNasMaos => CarregandoPeixe ? (Item)(byte)(PeixeNasMaos.Value >> 56) : Item.Nada;
        public ulong CoresDoPeixeNasMaos => PeixeNasMaos.Value & CoresDoPeixe;

        /// <summary>O peixe das mãos como um item da mochila (o Id 0: o comerciante e os detalhes).</summary>
        public ItemNaMochila PeixeDasMaos => new ItemNaMochila
        {
            id = 0, item = ItemDoPeixeNasMaos, qtd = (ushort)Mathf.Max(1, Itens.QuantidadePadrao(ItemDoPeixeNasMaos)), cores = CoresDoPeixeNasMaos,
        };

        /// <summary>O nome dele com o peso, para o canto da tela ("O ABISMO NAS MÃOS (63,2 KG)").</summary>
        public string TextoDoPeixeNasMaos
        {
            get
            {
                var it = PeixeDasMaos;
                string nome = it.item == Item.PeixeMistico ? JeitoDoPeixe.Do(it.item, it.cores).nome : Itens.NomeComArtigo(it.item);
                return $"{nome} nas mãos ({PeixeNaMochila.Kg(it.cores):0.0} kg)".ToUpper();
            }
        }

        /// <summary>A dica de pegar um peixe grande do chão.</summary>
        public string DicaDoPeixePesado(Item item, ulong cores)
        {
            string nome = item == Item.PeixeMistico ? JeitoDoPeixe.Do(item, cores).nome : Itens.NomeComArtigo(item);
            if (MaosCheias) return $"Largue {OQueCarrega} (G) para carregar {nome}";
            return $"[E] Carregar {nome} ({PeixeNaMochila.Kg(cores):0.0} kg): pesado, nas duas mãos";
        }

        /// <summary>Só no anfitrião: o peixe grande vai para as mãos (com elas ocupadas, não: false).</summary>
        public bool PegarPeixeNasMaos(Item item, ulong cores)
        {
            if (!IsServer || !IsSpawned || MaosCheias || item == Item.Nada) return false;
            PeixeNasMaos.Value = ((ulong)(byte)item << 56) | (cores & CoresDoPeixe);
            return true;
        }

        /// <summary>Só no anfitrião: o peixe sai das mãos (vendido, largado). Devolve o que ele era.</summary>
        public bool TirarPeixeDasMaos(out Item item, out ulong cores)
        {
            item = ItemDoPeixeNasMaos;
            cores = CoresDoPeixeNasMaos;
            if (!IsServer || item == Item.Nada) return false;
            PeixeNasMaos.Value = 0UL;
            return true;
        }

        /// <summary>Larga o peixe das mãos aos pés, logo na frente (G; e as teclas 1, 2 e 3, que largam e sacam).</summary>
        public void LargarPeixe()
        {
            if (!CarregandoPeixe) return;
            if (Nadando)
            {
                AvisoLocal("Saia da água para largar o peixe");
                return;
            }
            // (17/12/2026) o baque molhado do peixe no chão (o de 100 kg ou mais, mais pesado)
            PescaJogador.SomDaPesca(PeixeNaMochila.Dag(CoresDoPeixeNasMaos) >= 10000 ? "baquepesado_" : "baque_", PontoNaFrenteDosPes(), 0.8f, false, 20f, Efeitos.Largar);
            LargarPeixeRpc(PontoNaFrenteDosPes(), transform.eulerAngles.y + Random.Range(-50f, 50f));
        }

        [Rpc(SendTo.Server)]
        void LargarPeixeRpc(Vector3 ponto, float giro, RpcParams parametros = default)
        {
            if (parametros.Receive.SenderClientId != OwnerClientId || ItensNoMundo.Instancia == null) return;
            if ((ponto - transform.position).sqrMagnitude > 4f * 4f) ponto = transform.position;
            if (TirarPeixeDasMaos(out var item, out var cores))
                ItensNoMundo.Instancia.Criar(item, ponto, giro, Mathf.Max(1, Itens.QuantidadePadrao(item)), 0, cores);
        }

        /// <summary>Só no anfitrião: o golpe forte (o mesmo que derruba o pneu) derruba o peixe aos pés; nadando, não.</summary>
        void DerrubarPeixe()
        {
            if (!IsServer || !IsSpawned || !CarregandoPeixe || Nadando) return;
            SoltarPeixeAosPes();
        }

        // no anfitrião: o peixe das mãos cai aos pés (o golpe, e o TirarTudo: a morte e a troca de personagem)
        void SoltarPeixeAosPes()
        {
            if (TirarPeixeDasMaos(out var item, out var cores))
                ItensNoMundo.Instancia?.Criar(item, PontoAosPes(0), transform.eulerAngles.y + 90f, Mathf.Max(1, Itens.QuantidadePadrao(item)), 0, cores);
        }

        void AoMudarPeixe(ulong antes, ulong depois)
        {
            // o corpo troca para o controlador das mãos livres (e volta para o da arma), como com o pneu
            if (_rede != null && (antes == 0UL) != (depois == 0UL)) _rede.AtualizarControladorDoCorpo();
            Mudou?.Invoke();
        }

        // ------------------------------------------------------------------ o que se vê

        GameObject _peixeNoCorpo, _peixeNoOlho;
        ulong _peixeMontado;

        public Renderer PeixeNoCorpo => _peixeNoCorpo != null ? _peixeNoCorpo.GetComponent<MeshRenderer>() : null;

        /// <summary>O que está nas mãos do corpo (o pneu ou o peixe grande): a pose de carregar segura este.</summary>
        public Renderer CargaNoCorpo => CarregandoPeixe ? PeixeNoCorpo : PneuNoCorpo;

        // em todas as cópias, como o pneu: o peixe de pé na frente da barriga (a pose o põe no lugar a cada quadro) e, só no
        // dono, o mesmo peixe embaixo na frente da câmera, na camada dos braços. O que estava na mão do corpo some
        void PeixeQueSeVe()
        {
            // (sentado no caiaque, o peixe vai deitado no barco: some das mãos, e a vara continua nelas)
            bool carrega = CarregandoPeixe && !(_rede.Passageiro != null && _rede.Passageiro.NoCarro) && !PassageiroDoCaiaque.Sentado(this);
            if (carrega && (_peixeNoCorpo == null || _peixeMontado != PeixeNasMaos.Value) && !MontarPeixe()) return;
            if (_peixeNoCorpo == null) return;
            if (_peixeNoCorpo.activeSelf != carrega)
            {
                _peixeNoCorpo.SetActive(carrega);
                bool sentado = (_rede.Passageiro != null && _rede.Passageiro.NoCarro) || PassageiroDoCaiaque.Sentado(this);
                if (carrega) { if (!sentado) _rede.EsconderNaMao(true); }
                else if (!sentado && !Nadando && !CarregandoPneu) _rede.EsconderNaMao(false);
            }
            else if (carrega && !_rede.NaMaoEscondida && !PassageiroDoCaiaque.Sentado(this)) _rede.EsconderNaMao(true);
            if (_peixeNoOlho != null && _peixeNoOlho.activeSelf != carrega) _peixeNoOlho.SetActive(carrega);
        }

        bool MontarPeixe()
        {
            var item = ItemDoPeixeNasMaos;
            ulong cores = CoresDoPeixeNasMaos;
            var mundo = ItensNoMundo.Instancia;
            var malha = PeixesDosModelos.MalhaDo(item, cores);
            if (malha == null && mundo != null) malha = mundo.MalhaDe(item);
            if (malha == null) return false;
            var material = PeixesDosModelos.MaterialDo(item, cores);
            if (material == null && mundo != null) material = mundo.MaterialDe(item);
            _peixeMontado = PeixeNasMaos.Value;
            // na primeira pessoa: embaixo na frente da câmera, de lado (a altura do corpo para cima), e no máximo 0,9 m de
            // comprimento (o de 1,8 m tampava a tela inteira)
            float escalaNoOlho = Mathf.Min(1f, 0.9f / Mathf.Max(0.1f, malha.bounds.size.x));
            if (_peixeNoCorpo == null)
            {
                _peixeNoCorpo = Peca("Peixe nas mãos", transform, new Vector3(0f, 0.95f, 0.32f), Quaternion.Euler(-90f, 90f, 0f), malha, material, gameObject.layer);
                var r = _peixeNoCorpo.GetComponent<MeshRenderer>();
                if (IsOwner && !_rede.CorpoVisivelNoDono)
                {
                    // como o corpo do dono: só a sombra, fora da sombra da lanterna dele
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                    r.renderingLayerMask = JogadorRede.MascaraDoDono;
                }
                if (IsOwner)
                {
                    var olho = _rede.cameraBracos != null ? _rede.cameraBracos.transform : _rede.cameraMundo != null ? _rede.cameraMundo.transform : null;
                    if (olho != null)
                    {
                        _peixeNoOlho = Peca("Peixe nas mãos (primeira pessoa)", olho, new Vector3(0f, -0.46f, 0.6f),
                            Quaternion.Euler(-72f, 0f, 0f), malha, material, JogadorRede.CamadaBracos);
                        _peixeNoOlho.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
            else
            {
                _peixeNoCorpo.GetComponent<MeshFilter>().sharedMesh = malha;
                _peixeNoCorpo.GetComponent<MeshRenderer>().sharedMaterial = material;
                if (_peixeNoOlho != null)
                {
                    _peixeNoOlho.GetComponent<MeshFilter>().sharedMesh = malha;
                    _peixeNoOlho.GetComponent<MeshRenderer>().sharedMaterial = material;
                }
            }
            if (_peixeNoOlho != null)
            {
                _peixeNoOlho.transform.localScale = Vector3.one * escalaNoOlho;
                // o meio da malha no ponto (ela começa na grossura 0: o meio vai para o centro)
                _peixeNoOlho.transform.localPosition = new Vector3(0f, -0.46f, 0.6f) - _peixeNoOlho.transform.localRotation * (malha.bounds.center * escalaNoOlho);
            }
            return true;
        }

        void SumirPeixeDasMaos()
        {
            if (_peixeNoCorpo != null) Destroy(_peixeNoCorpo);
            if (_peixeNoOlho != null) Destroy(_peixeNoOlho);
        }
    }
}
