using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Os golpes do machado em 3ª pessoa (06/12/2026, Docs/30, a etapa 5; os clipes da sessão "O Oco", aprovados: o Lateral na
    /// árvore, o Vertical na tora deitada e o Diagonal no resto, D:\teste blender\Machado_3P\INTEGRACAO.md). O dono escolhe pela
    /// mira (ArmaJogador.GolpesDoMachado.cs) e anuncia; todas as máquinas tocam o estado pelo nome, nas duas camadas e no mesmo
    /// tempo (os de corpo inteiro), ou só na dos braços (o Diagonal andando). Sem o "Fire": o AnyState → Atirar da camada dos
    /// braços cortaria o golpe. Sem os estados no controlador (o menu "Montar o machado em 3ª pessoa" não rodou), o soco de
    /// sempre.
    /// </summary>
    public partial class JogadorRede
    {
        /// <summary>Os golpes do machado (o byte do RPC; com <see cref="GolpeAndando"/>, o Diagonal só do peito para cima).</summary>
        public const byte GolpeLateral = 1, GolpeVertical = 2, GolpeDiagonal = 3, GolpeAndando = 0x80;
        // (a revisão de 06/12/2026) o dono marca este bit no GolpeDoPreso ao largar o cabo do machado preso; o 0x80 do andando fica
        public const byte GolpeLargando = 0x40;

        /// <summary>Qual golpe prendeu o machado na madeira (do dono): o corpo fica parado nele, no acerto.</summary>
        public readonly NetworkVariable<byte> GolpeDoPreso = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        /// <summary>Algum corpo já tocou os golpes novos (o teste do F1 do Mixamo deixa o machado em paz).</summary>
        public static bool MachadoNovoNoCorpo { get; private set; }

        static readonly int LateralId = Animator.StringToHash("Machado_Lateral");
        static readonly int VerticalId = Animator.StringToHash("Machado_Vertical");
        static readonly int DiagonalId = Animator.StringToHash("Machado_Diagonal");
        static readonly int DiagonalAndandoId = Animator.StringToHash("Machado_Diagonal_Andando");
        static readonly int PresoId = Animator.StringToHash("Machado_Preso");
        static readonly int PresoToraId = Animator.StringToHash("Machado_Preso_Tora");
        static readonly int PuxarId = Animator.StringToHash("Machado_Puxar");
        static readonly int PuxarToraId = Animator.StringToHash("Machado_Puxar_Tora");
        static readonly int LocomocaoDoMachadoId = Animator.StringToHash("Locomoção");
        static readonly int SegurarDoMachadoId = Animator.StringToHash("Segurar");
        /// <summary>O Preso começa no quadro 14 do golpe (08/12/2026, a v2: o Preso e o Puxar saem do quadro 14 do Lateral e do Vertical).</summary>
        const float QuadroDoPreso = 14f / 30f;
        /// <summary>
        /// O Puxar dura 0,6 s (o fio sai no quadro 6, 0,2 s; ArmaJogador.Preso.cs, Puxando) e o Puxar_Tora 0,8 s (08/12/2026, a
        /// v2: o Pedro achou o de 0,6 s rápido e forte demais; o fio sai no quadro 7, ArmaJogador.Preso.cs, PuxandoDaTora).
        /// </summary>
        const float DuracaoDoPuxar = 0.6f, DuracaoDoPuxarTora = 0.8f;
        float _puxandoAte = -1f, _duracaoDoPuxao = DuracaoDoPuxar;
        /// <summary>O Diagonal acerta em 0,37 s (o quadro 11): o peito vira para a mira mais devagar e segura até depois do acerto.</summary>
        const float VagarDoDiagonal = 1.8f;

        static readonly int SoltarId = Animator.StringToHash("Machado_Soltar_Zumbi");
        static readonly int SoltarAndandoId = Animator.StringToHash("Machado_Soltar_Zumbi_Andando");
        /// <summary>O Machado_Soltar_Zumbi dura 0,5 s (15 quadros) e começa no acerto do Diagonal (o quadro 11).</summary>
        const float DuracaoDoSoltar = 0.5f;
        float _soltarEm = -10f;
        bool _soltarAndando;

        byte _golpeTocado;
        float _golpeTocadoEm = -10f;

        /// <summary>O controlador do corpo tem os golpes novos do machado.</summary>
        public bool TemOsGolpesDoMachado =>
            animadorCorpo != null && animadorCorpo.isActiveAndEnabled && animadorCorpo.runtimeAnimatorController != null
            && animadorCorpo.layerCount > 1 && animadorCorpo.HasState(0, LateralId) && animadorCorpo.HasState(1, DiagonalAndandoId);

        /// <summary>Chamado pelo dono no golpe do machado: o corpo dele e o dos outros tocam o golpe escolhido.</summary>
        public void AnunciarMachadada(byte golpe, float mira)
        {
            UltimoAtaque = Time.time;
            TocarMachadada(golpe, mira);
            MachadadaRpc(golpe, (sbyte)Mathf.RoundToInt(Mathf.Clamp(mira, -MiraDoGolpeMaxima, MiraDoGolpeMaxima)));
        }

        [Rpc(SendTo.NotMe)]
        void MachadadaRpc(byte golpe, sbyte mira)
        {
            UltimoAtaque = Time.time;
            TocarMachadada(golpe, mira);
            Efeitos.Som(Efeitos.SocoVento, transform.position + Vector3.up * 1.4f, 0.5f, true, 15f);
        }

        static int IdDoGolpe(int tipo) => tipo == GolpeLateral ? LateralId : tipo == GolpeVertical ? VerticalId : DiagonalId;

        void TocarMachadada(byte golpe, float mira)
        {
            _puxandoAte = -1f;   // (08/12/2026, a revisão da v2: o golpe novo não herda o fim do puxão no peito)
            _golpeTocado = golpe;
            _golpeTocadoEm = Time.time;
            if (animadorCorpo == null) return;
            int tipo = golpe & 0x7F;
            if (!TemOsGolpesDoMachado || tipo < GolpeLateral || tipo > GolpeDiagonal)
            {
                animadorCorpo.SetTrigger(FireId);
                ApontarOGolpe(mira);
                return;
            }
            MachadoNovoNoCorpo = true;
            if (tipo == GolpeDiagonal && (golpe & GolpeAndando) != 0)
            {
                animadorCorpo.CrossFadeInFixedTime(DiagonalAndandoId, 0.1f, 1, 0f);
                ApontarOGolpe(mira, VagarDoDiagonal);
                return;
            }
            int id = IdDoGolpe(tipo);
            animadorCorpo.CrossFadeInFixedTime(id, 0.12f, 0, 0f);
            animadorCorpo.CrossFadeInFixedTime(id, 0.12f, 1, 0f);
            if (tipo == GolpeDiagonal) ApontarOGolpe(mira, VagarDoDiagonal);
            else _peitoParado = true;   // (o Lateral e o Vertical: o clipe já põe o acerto onde a mira cai)
        }

        /// <summary>
        /// O machado preso e o cabo ainda na mão (a revisão de 06/12/2026): o dono marca o bit 0x40 do golpe ao largar, e o corpo
        /// sai da pose antes do anfitrião confirmar (o MachadoPreso só volta a falso depois).
        /// </summary>
        bool SegurandoOCaboDoMachado => MachadoPreso.Value && (GolpeDoPreso.Value & GolpeLargando) == 0;

        /// <summary>
        /// O quanto o peito dobra com o olhar (de 0 a 1): no Lateral e no Vertical, nada (eles já dobram o corpo no quadril e
        /// nos joelhos), entrando e saindo devagar; preso neles, nada.
        /// </summary>
        float PeitoNoGolpeDoMachado()
        {
            bool preso = SegurandoOCaboDoMachado;
            int tipo = (preso ? GolpeDoPreso.Value & 0x3F : _golpeTocado) & 0x7F;
            if (Time.time < _puxandoAte) return 1f - (_puxandoAte - Time.time) / _duracaoDoPuxao;   // (o puxão: volta devagar)
            if (tipo != GolpeLateral && tipo != GolpeVertical) return 1f;
            if (preso) return TemOsGolpesDoMachado ? 0f : 1f;
            float t = Time.time - _golpeTocadoEm;
            if (t >= FioDoMachado.DuracaoDoGolpe) return 1f;
            if (t < 0.12f) return 1f - t / 0.12f;
            float fim = FioDoMachado.DuracaoDoGolpe - 0.15f;
            return t > fim ? (t - fim) / 0.15f : 0f;
        }

        /// <summary>O machado preso nos golpes novos: o golpe que prendeu, parado no acerto (devolve se tocou).</summary>
        bool SegurarOGolpeDoMachado()
        {
            int g = GolpeDoPreso.Value & ~GolpeLargando;   // (só o bit de largar sai: o 0x80 do Diagonal andando fica)
            int tipo = g & 0x7F;
            if (tipo < GolpeLateral || tipo > GolpeDiagonal || !TemOsGolpesDoMachado) return false;
            if (Time.time < _puxandoAte) return true;   // (o puxão: o clipe segue)
            // (06/12/2026) com os clipes do preso: o golpe segue até o quadro 15 e passa para o Preso, em laço
            if ((tipo == GolpeLateral || tipo == GolpeVertical) && animadorCorpo.HasState(0, PresoId))
            {
                int golpeId = IdDoGolpe(tipo), presoId = tipo == GolpeLateral ? PresoId : PresoToraId;
                var agora = animadorCorpo.GetCurrentAnimatorStateInfo(0);
                bool noGolpe = agora.shortNameHash == golpeId && agora.normalizedTime < QuadroDoPreso;
                if (!noGolpe && animadorCorpo.IsInTransition(0))
                {
                    var depois = animadorCorpo.GetNextAnimatorStateInfo(0);
                    noGolpe = depois.shortNameHash == golpeId && depois.normalizedTime < QuadroDoPreso;
                }
                if (!noGolpe && !NoEstado(0, presoId))
                {
                    animadorCorpo.CrossFadeInFixedTime(presoId, 0.08f, 0, 0f);
                    animadorCorpo.CrossFadeInFixedTime(presoId, 0.08f, 1, 0f);
                }
                _peitoParado = true;
                return true;
            }
            float acerto = AcertoDoMachado;
            if (tipo == GolpeDiagonal && (g & GolpeAndando) != 0)
            {
                animadorCorpo.Play(DiagonalAndandoId, 1, acerto);
                return true;
            }
            int id = IdDoGolpe(tipo);
            animadorCorpo.Play(id, 0, acerto);
            animadorCorpo.Play(id, 1, acerto);
            if (tipo != GolpeDiagonal) _peitoParado = true;
            return true;
        }

        bool NoEstado(int camada, int id) =>
            animadorCorpo.GetCurrentAnimatorStateInfo(camada).shortNameHash == id
            || (animadorCorpo.IsInTransition(camada) && animadorCorpo.GetNextAnimatorStateInfo(camada).shortNameHash == id);

        /// <summary>O puxão (todas as máquinas, no clique do dono): o Puxar do golpe que prendeu, nas duas camadas.</summary>
        void TocarOPuxaoDoMachado()
        {
            int tipo = GolpeDoPreso.Value & 0x3F;
            if ((tipo != GolpeLateral && tipo != GolpeVertical) || !TemOsGolpesDoMachado || !animadorCorpo.HasState(0, PuxarId)) return;
            int id = tipo == GolpeLateral ? PuxarId : PuxarToraId;
            animadorCorpo.CrossFadeInFixedTime(id, 0.06f, 0, 0f);
            animadorCorpo.CrossFadeInFixedTime(id, 0.06f, 1, 0f);
            _duracaoDoPuxao = tipo == GolpeLateral ? DuracaoDoPuxar : DuracaoDoPuxarTora;
            _puxandoAte = Time.time + _duracaoDoPuxao;
            _peitoParado = true;
        }

        // ------------------------------------------------------------------ o machado no zumbi (08/12/2026, a v2)

        /// <summary>
        /// Só no anfitrião (ZombieManager.Machados.cs, pelo InventarioJogador): o machado deste jogador ficou cravado num zumbi
        /// vivo. Todos tocam o Machado_Soltar_Zumbi do O Oco (aprovado pelo Pedro em 06/12/2026; 15 quadros, do acerto do
        /// Diagonal até a guarda de mãos vazias): as mãos escorregam do cabo e os braços sobem num tranco. De corpo inteiro; andando
        /// (ou depois do Diagonal andando), só do peito para cima.
        /// </summary>
        public void AnunciarSoltarNoZumbi()
        {
            if (IsServer && IsSpawned) SoltarNoZumbiRpc();
        }

        [Rpc(SendTo.Everyone)]
        void SoltarNoZumbiRpc()
        {
            // a partir do acerto do último golpe (o pedido do dono e a volta levam um tempo; o clipe segue no tempo dele, até a
            // metade); sem um golpe recente, do começo
            float desde = Time.time - (_golpeTocadoEm + FioDoMachado.Acerto);
            if (desde < 0f || desde > 1f) desde = 0f;
            _soltarEm = Time.time - Mathf.Min(desde, DuracaoDoSoltar * 0.5f);
            _soltarAndando = (_golpeTocado & GolpeAndando) != 0 || Velocidade > 0.6f;
            TocarOSoltarDoZumbi(0.08f);
        }

        /// <summary>
        /// O Soltar no tempo de agora. De novo logo depois da troca do controlador do corpo (<see cref="AtualizarControladorDoCorpo"/>:
        /// o machado sai da mão, o controlador das mãos vazias entra e o Animator volta ao começo), sem transição.
        /// </summary>
        void TocarOSoltarDoZumbi(float transicao)
        {
            var a = animadorCorpo;
            if (a == null || !a.isActiveAndEnabled || a.runtimeAnimatorController == null || a.layerCount < 2) return;
            // (a revisão) só com a mão vazia ou o machado ainda nela (o RPC pode chegar antes da mochila): com outra coisa na
            // mão (trocou logo de item), o Soltar acabou
            if (Inventario != null && Inventario.NaMao != Item.Nada && Inventario.NaMao != Item.Machado)
            {
                _soltarEm = -10f;
                return;
            }
            float t = Time.time - _soltarEm;
            if (t < 0f || t >= DuracaoDoSoltar) return;
            if (_soltarAndando)
            {
                if (a.HasState(1, SoltarAndandoId)) a.CrossFadeInFixedTime(SoltarAndandoId, transicao, 1, t);
                return;
            }
            if (!a.HasState(0, SoltarId) || !a.HasState(1, SoltarId)) return;
            a.CrossFadeInFixedTime(SoltarId, transicao, 0, t);
            a.CrossFadeInFixedTime(SoltarId, transicao, 1, t);
        }

        /// <summary>O preso acabou sem o puxão (largou o cabo, trocou de item): o corpo sai do Preso, que não tem saída.</summary>
        void SairDoPresoDoMachado()
        {
            if (Time.time < _puxandoAte || animadorCorpo == null || !TemOsGolpesDoMachado || !animadorCorpo.HasState(0, PresoId)) return;
            for (int camada = 0; camada < 2; camada++)
                if (NoEstado(camada, PresoId) || NoEstado(camada, PresoToraId))
                    animadorCorpo.CrossFadeInFixedTime(camada == 0 ? LocomocaoDoMachadoId : SegurarDoMachadoId, 0.2f, camada);
        }
    }
}
