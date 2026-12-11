using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.Combat;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O machado preso na madeira (05/12/2026, a pedido: "O machado ficar preso em alguns hits na árvore"; a escolha do Pedro:
    /// "Clicar para puxar"; Docs/30, a etapa 4). No Lakewood, cerca de 1 golpe em 4 na madeira (mais sem vigor) crava o machado
    /// onde o fio entrou: o golpe para no acerto (todos veem: <see cref="JogadorRede.MachadoPreso"/>), o corpo não anda nem
    /// gira, e não dá para golpear nem trocar de arma. Um clique puxa (a madeira range e solta lascas). Largar o cabo (o G,
    /// andar, pular, a água, o carro, cair, um golpe forte) deixa o machado cravado ali: o E pega de volta
    /// (World/MundoDeLakewood.Machados.cs). Quando a árvore cai ou o tronco é cortado, ele sai na mão (preso) ou cai no chão
    /// (cravado).
    /// </summary>
    public partial class ArmaJogador
    {
        /// <summary>
        /// A chance de o machado ficar preso num golpe na madeira (com vigor; sem, <see cref="ChanceDePrenderSemVigor"/>), com o
        /// machado todo gasto. (06/12/2026, o pedido do Pedro, INTEGRACAO.md §5: prende conforme o desgaste, como a arma de fogo
        /// emperra; o machado bom não prende: <see cref="FatorDoDesgaste"/>. Os números sugeridos pelo O Oco, a confirmar.)
        /// </summary>
        public const float ChanceDePrender = 0.40f;
        public const float ChanceDePrenderSemVigor = 0.60f;
        /// <summary>Até este desgaste (%) o machado não prende (nem na madeira nem no zumbi); dali até 100, cada vez mais.</summary>
        public const float DesgasteQuePrende = 30f;

        /// <summary>De 0 (até <see cref="DesgasteQuePrende"/>) a 1 (todo gasto): quanto da chance de prender vale.</summary>
        public static float FatorDoDesgaste(int desgaste) => Mathf.Clamp01((desgaste - DesgasteQuePrende) / (100f - DesgasteQuePrende));

        float FatorDoMachadoNaMao => FatorDoDesgaste(Inventario != null ? Inventario.DesgasteDe(_id) : 100);
        /// <summary>Segurando uma tecla de andar por este tempo (s), o jogador larga o cabo e sai andando.</summary>
        const float AndarLarga = 0.4f;
        /// <summary>No ar por este tempo (s) (pulou, escorregou), o jogador larga o cabo.</summary>
        const float NoArLarga = 0.25f;
        /// <summary>O puxão: depois do clique, o machado sai em (s; 06/12/2026: o fio sai no quadro 6 do Machado_Puxar).</summary>
        const float Puxando = 0.2f;
        /// <summary>(08/12/2026, a v2) Na tora, o Machado_Puxar_Tora tem 0,8 s, e o fio sai no quadro 7.</summary>
        const float PuxandoDaTora = 0.23f;
        /// <summary>A cabeça do machado na mão (o fim da peça no corpo) precisa estar a até isto (m) de onde o fio entrou.</summary>
        const float CabecaPerto = 0.5f;

        /// <summary>Os testes (pelo MCP): o próximo golpe na madeira prende o machado (sem sorteio e sem conferir a cabeça).</summary>
        public static bool PrenderNoTeste;
        /// <summary>Os testes: a distância (m) da cabeça do machado até o contato no último golpe na madeira (-1: sem a peça).</summary>
        public static float CabecaNoUltimoGolpe = -1f;

        /// <summary>O machado está preso na madeira (ou acabou de ser largado nela): sem golpe, sem troca, sem o E.</summary>
        public bool MachadoPreso => _preso || _largando;

        // o último golpe na madeira (o GolpeNaArvore): onde o fio entrou, para dentro da madeira, e qual
        bool _naMadeira, _madeiraDeitada, _golpeForte = true;
        // (a revisão de 06/12/2026) o golpe de agora pegou na madeira: o TalvezPrender apaga o _naMadeira antes de o
        // GolpearComBranca dar o tranco
        bool _bateuNaMadeira;
        long _madeiraChave;
        Vector3 _madeiraPonto, _madeiraDentro;
        float _madeiraInicio;
        // preso: a madeira, o ponto e o começo do tronco deitado (se ele muda, a tora saiu); largando: esperando o anfitrião
        // tirar o machado da mochila
        bool _preso, _largando;
        long _presoChave;
        bool _presoDeitado;
        Vector3 _presoPonto, _presoDentro;
        float _presoInicio, _presoDesde, _puxarEm = -1f, _andandoDesde = -1f, _noArDesde = -1f, _largouEm, _puxouEm = -99f;
        ushort _presoId;
        bool _poseAvisada;
        // (a verificação) a pose do machado cravado guardada quando prendeu e quando assentou: largar o cabo no ar (o pulo)
        // não crava o machado 0,8 m acima da madeira
        bool _temPose;
        Vector3 _posePos, _poseEscala;
        Quaternion _poseGiro;
        System.Func<Vector3, Vector3> _filtroAntes;
        InputAction _moverDoPreso;

        // no GolpeNaArvore (Lakewood): o golpe pegou na madeira, ali ('inicio': o começo do tronco deitado antes do golpe; no
        // anfitrião o golpe que solta a tora muda a lista na hora, e o machado prendia onde a tora estava)
        void MarcarMadeira(long chave, bool deitada, Vector3 ponto, Vector3 dentro, float inicio = 0f)
        {
            _naMadeira = true;
            _madeiraInicio = inicio;
            _madeiraChave = chave;
            _madeiraDeitada = deitada;
            _madeiraPonto = ponto;
            _madeiraDentro = dentro.sqrMagnitude > 1e-6f ? dentro.normalized : Vector3.down;
        }

        // no Golpear, depois do golpe do machado na madeira: às vezes ele fica preso
        void TalvezPrender()
        {
            bool marcado = _naMadeira;
            _bateuNaMadeira = marcado;
            _naMadeira = false;
            if (!marcado || _preso || _largando || MenuOnline.Bot || rede == null || !rede.IsOwner || !rede.IsSpawned) return;
            if (NaMao != Item.Machado || _id == 0 || MaosOcupadas || NaAgua) return;
            var mundo = MundoDeLakewood.DasArvores;
            if (mundo == null || MundoDaPartida.Instancia != null) return;   // (só no Lakewood: o mundo sorteado não tem a lista)
            if (Time.time - _puxouEm < 1.5f) return;   // (logo depois de puxar, não prende de novo)
            if (_corpo != null && !_corpo.isGrounded) return;   // (a verificação: o golpe no meio do pulo não prende)
            bool teste = PrenderNoTeste;
            PrenderNoTeste = false;
            // a cabeça do machado na mão do corpo perto do contato (o clipe velho do golpe nem sempre chega ao tronco: sem
            // isso, o machado ficaria parado no ar)
            var peca = PecaDoMachado();
            CabecaNoUltimoGolpe = peca != null ? Vector3.Distance(CabecaDoMachado(peca), _madeiraPonto) : -1f;
            if (!teste)
            {
                if (peca == null || CabecaNoUltimoGolpe > CabecaPerto) return;
                if (Random.value >= (_golpeForte ? ChanceDePrender : ChanceDePrenderSemVigor) * FatorDoMachadoNaMao) return;
            }
            // (a verificação) o começo do tronco de antes do golpe: se a tora saiu com ele, o machado sai na mão no próximo
            // quadro, igual no anfitrião e no cliente
            float inicio = _madeiraDeitada ? _madeiraInicio : 0f;
            // (a conferência: a tora já saiu nesta máquina, como no anfitrião, onde o golpe muda a lista na hora: não prende, e o
            // aviso da tora fica na tela; no cliente, prende e sai na mão quando a lista chegar)
            if (_madeiraDeitada && (!mundo.InicioDoTronco(_madeiraChave, out float agora) || Mathf.Abs(agora - inicio) >= 0.01f)) return;
            if (!_madeiraDeitada && !mundo.ArvoreEmPe(_madeiraChave)) return;
            _preso = true;
            _presoId = _id;
            _presoChave = _madeiraChave;
            _presoDeitado = _madeiraDeitada;
            _presoPonto = _madeiraPonto;
            _presoDentro = _madeiraDentro;
            _presoInicio = inicio;
            _presoDesde = Time.time;
            _puxarEm = -1f;
            _andandoDesde = _noArDesde = -1f;
            _segurando = null;
            if (rede.GolpeDoPreso.Value != _golpeDoMachado) rede.GolpeDoPreso.Value = _golpeDoMachado;   // (06/12/2026: qual golpe parar)
            if (!rede.MachadoPreso.Value) rede.MachadoPreso.Value = true;
            Prender(true);
            // (a revisão) o anfitrião guarda onde ele prendeu: um golpe forte ou a morte o largam ali sem esperar a resposta daqui
            _temPose = false;
            AvisarOPreso();
            _poseAvisada = false;
            InventarioJogador.AvisoLocal("O machado ficou preso na madeira: clique para puxar");
        }

        // o corpo parado (não anda e não gira com o olhar: o mouse vira só a cabeça) enquanto segura o cabo
        void Prender(bool sim)
        {
            if (movimento == null) return;
            if (sim)
            {
                if (movimento.FiltroDoPasso != (System.Func<Vector3, Vector3>)SemAndarPreso) _filtroAntes = movimento.FiltroDoPasso;
                movimento.FiltroDoPasso = SemAndarPreso;
                movimento.CorpoParado = true;
            }
            else
            {
                if (movimento.FiltroDoPasso == (System.Func<Vector3, Vector3>)SemAndarPreso) movimento.FiltroDoPasso = _filtroAntes;
                _filtroAntes = null;
                movimento.CorpoParado = false;
            }
        }

        static Vector3 SemAndarPreso(Vector3 desejada) => Vector3.zero;

        /// <summary>
        /// No Update, com o machado preso (antes do clique e do E): o puxão, largar o cabo (andar, pular, a água, o carro, o pneu,
        /// cair, morrer), a madeira que foi embora. Devolve se o resto do Update fica parado (preso, nada de golpe nem E).
        /// </summary>
        bool CuidarDoPreso(bool bot, bool controla, bool nadando, bool noVeiculo, bool ocupadas)
        {
            if (_largando)
            {
                // o anfitrião não tirou o machado da mochila (a resposta não veio): ele volta para a mão, solto
                if (NaMao != Item.Machado || _id != _presoId || Time.time - _largouEm > 2f)
                {
                    Livrar(false);
                    return false;
                }
                return true;   // (a revisão: até ele sair da mão, nada de golpe nem de E com ele)
            }
            if (!_preso) return false;
            if (bot || rede == null || !rede.IsOwner || NaMao != Item.Machado || _id != _presoId)
            {
                Livrar(false);
                return false;
            }
            _segurando = null;
            // a madeira foi embora (a árvore caiu, a tora saiu do tronco, o tronco acabou): o machado sai junto, na mão
            var mundo = MundoDeLakewood.DasArvores;
            bool noLugar = mundo != null && (_presoDeitado ? mundo.InicioDoTronco(_presoChave, out float inicio) && Mathf.Abs(inicio - _presoInicio) < 0.01f
                                                            : mundo.ArvoreEmPe(_presoChave));
            if (!noLugar)
            {
                Livrar(true);
                return false;
            }
            // (a revisão) a pose da mão assentou no acerto (o golpe parado): o anfitrião guarda a de agora. (A verificação: só no
            // chão, para não guardar a do pulo; e antes do clique, para o aviso não chegar depois do "livre")
            if (!_poseAvisada && Time.time - _presoDesde > 0.12f && _puxarEm < 0f && (_corpo == null || _corpo.isGrounded))
            {
                _poseAvisada = true;
                AvisarOPreso();
            }
            // largar o cabo: a água, o carro, o pneu nas mãos, caído ou morto
            var vida = rede.Vida;
            bool caido = vida != null && (vida.Caido.Value || vida.Vida.Value <= 0f);
            if (nadando || noVeiculo || ocupadas || caido)
            {
                SoltarDoCabo();
                return false;
            }
            // no ar (pulou, escorregou)
            if (_corpo != null && !_corpo.isGrounded)
            {
                if (_noArDesde < 0f) _noArDesde = Time.time;
                if (Time.time - _noArDesde >= NoArLarga)
                {
                    SoltarDoCabo();
                    return false;
                }
            }
            else _noArDesde = -1f;
            // (a conferência de 05/12/2026) o puxão começado termina sempre em 0,3 s, com ou sem tela aberta (o Esc, a mochila):
            // o anfitrião já esqueceu o machado no clique
            if (_puxarEm >= 0f && Time.time >= _puxarEm)
            {
                Livrar(true);
                return false;
            }
            if (!controla) return true;
            // segurando uma tecla de andar: larga o cabo e sai andando
            _moverDoPreso ??= InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
            bool andando = _moverDoPreso != null && _moverDoPreso.ReadValue<Vector2>().sqrMagnitude > 0.25f;
            if (andando)
            {
                if (_andandoDesde < 0f) _andandoDesde = Time.time;
                if (Time.time - _andandoDesde >= AndarLarga)
                {
                    SoltarDoCabo();
                    return false;
                }
            }
            else _andandoDesde = -1f;
            // o clique puxa (um clique novo: segurar o botão, que encadeia os golpes, não puxa)
            if (_puxarEm < 0f && Time.time - _presoDesde > 0.15f && (_atirar.WasPressedThisFrame() || CliqueDoTeste()))
            {
                _puxarEm = Time.time + (_presoDeitado ? PuxandoDaTora : Puxando);
                rede.AnunciarPuxao(_presoPonto);
                // (a verificação) o anfitrião esquece já no clique: um golpe forte no meio do puxão não crava o machado que
                // está saindo
                if (Inventario != null) Inventario.AvisarMachadoLivre();
                if (Random.value < 0.5f) rede.Voz(TipoDeVoz.Esforco, 0.8f);
            }
            return true;
        }

        // o machado sai da madeira na mão (puxou, ou a madeira foi embora), ou o estado acaba sem ele (trocou, largou)
        void Livrar(bool puxou)
        {
            bool estava = _preso || _largando;
            _preso = _largando = false;
            _puxarEm = -1f;
            if (estava) Prender(false);
            if (rede != null && rede.IsOwner && rede.IsSpawned)
            {
                if (rede.MachadoPreso.Value) rede.MachadoPreso.Value = false;
                if (estava && Inventario != null) Inventario.AvisarMachadoLivre();   // (a revisão: o anfitrião esquece onde ele prendeu)
            }
            if (puxou)
            {
                _puxouEm = Time.time;
                // (o resto do golpe toca a partir do acerto: o machado sai e volta; o próximo golpe espera ele voltar)
                // (08/12/2026, a revisão da v2) na tora o Puxar_Tora tem 0,8 s: espera o resto do clipe (0,52 s), não 0,35
                _proximoTiro = Mathf.Max(_proximoTiro, Time.time + (_presoDeitado ? 0.8f - PuxandoDaTora - 0.05f : 0.35f));
                Acao(FireId);
            }
        }

        /// <summary>
        /// No dono: larga o cabo do machado preso (o G, andar, pular, a água, o carro, cair, um golpe forte pelo anfitrião): ele
        /// fica cravado na madeira, na pose da mão, e sai da mochila. O E pega de volta.
        /// </summary>
        public void SoltarDoCabo()
        {
            if (!_preso || rede == null || !rede.IsOwner) return;
            var mundo = MundoDeLakewood.DasArvores;
            Vector3 pos, escala;
            Quaternion giro;
            if (_temPose)
            {
                pos = _posePos;
                giro = _poseGiro;
                escala = _poseEscala;
            }
            else PoseDoCravado(out pos, out giro, out escala);
            _preso = false;
            Prender(false);
            if (mundo == null || !rede.IsSpawned)
            {
                Livrar(false);
                return;
            }
            // o machado continua na mão (o golpe parado) até o anfitrião o tirar da mochila: aí o Trocar solta tudo
            _largando = true;
            MarcarLargando();
            _largouEm = Time.time;
            mundo.PedirCravar(_presoId, _presoChave, _presoDeitado, _presoInicio, pos, giro, escala);
            InventarioJogador.AvisoLocal("Você largou o machado cravado na madeira (E para pegar de volta)");
        }

        // (a revisão de 06/12/2026) o bit 0x40 do golpe parado diz a todos que o cabo já foi largado: o corpo sai da pose do
        // machado preso na hora (andar, nadar, pular), sem esperar o anfitrião confirmar e o MachadoPreso voltar a falso.
        // O próximo machado preso escreve o golpe de novo, sem o bit.
        void MarcarLargando()
        {
            if (rede != null && rede.IsOwner && rede.IsSpawned) rede.GolpeDoPreso.Value = (byte)(rede.GolpeDoPreso.Value | JogadorRede.GolpeLargando);
        }

        /// <summary>
        /// No dono (a revisão de 05/12/2026): o anfitrião largou o cabo por ele (um golpe forte, cair, desmaiar, morrer), e o
        /// machado ficou cravado onde estava (ou caiu no chão: a madeira já tinha ido embora). A mão ainda mostra o machado até a
        /// mochila chegar: aí o Trocar solta tudo.
        /// </summary>
        public void LargouPeloAnfitriao(bool noChao)
        {
            if (_preso)
            {
                _preso = false;
                Prender(false);
                _largando = true;
                _largouEm = Time.time;
                MarcarLargando();
            }
            InventarioJogador.AvisoLocal(noChao ? "Você largou o machado: ele caiu no chão" : "Você largou o machado cravado na madeira (E para pegar de volta)");
        }

        /// <summary>
        /// No dono (a verificação de 05/12/2026): o anfitrião pede para largar o cabo (um golpe forte) sem saber onde o machado
        /// está preso (o aviso daqui ainda não chegou). Preso e sem puxar, larga; senão, nada.
        /// </summary>
        public void LargarPedidoPeloAnfitriao()
        {
            if (_preso && _puxarEm < 0f) SoltarDoCabo();
        }

        // o dono guarda a pose do machado cravado (a da mão agora) e conta ao anfitrião onde ele está preso
        void AvisarOPreso()
        {
            PoseDoCravado(out _posePos, out _poseGiro, out _poseEscala);
            _temPose = true;
            if (rede == null || !rede.IsOwner || !rede.IsSpawned || Inventario == null) return;
            Inventario.AvisarMachadoPreso(_presoId, _presoChave, _presoDeitado, _presoInicio, _posePos, _poseGiro, _poseEscala);
        }

        // a pose do machado cravado: a da peça na mão agora, um pouco para dentro (a lâmina fica enterrada); sem a peça,
        // apontando para dentro da madeira
        void PoseDoCravado(out Vector3 pos, out Quaternion giro, out Vector3 escala)
        {
            var peca = PecaDoMachado();
            if (peca != null)
            {
                var t = peca.transform;
                pos = t.position + _presoDentro * 0.03f;
                giro = t.rotation;
                escala = t.lossyScale;
                return;
            }
            pos = _presoPonto - _presoDentro * 0.3f;
            giro = Quaternion.LookRotation(_presoDentro, Vector3.up);
            escala = Vector3.one;
        }

        // no Trocar e no OnDisable: a mão mudou (ou a arma foi desligada: o carro, o colapso)
        void TrocouComOPreso(Item novo, ushort id)
        {
            if (!_preso && !_largando) return;
            if (novo == Item.Machado && id == _presoId) return;   // (a mesma: o pneu saiu das mãos e o machado voltou)
            Livrar(false);
        }

        void DesligouComOPreso()
        {
            if (!_preso && !_largando) return;
            // (no carro, no colapso: larga o cabo; saindo da partida, só solta, sem pedir nada à rede)
            var nm = rede != null ? rede.NetworkManager : null;
            if (_preso && nm != null && nm.IsListening && !nm.ShutdownInProgress) SoltarDoCabo();
            Livrar(false);
        }

        // ------------------------------------------------------------------ no zumbi (05/12/2026: "Vivo, e ele leva", 1 em 10)

        /// <summary>Os testes (pelo MCP): o próximo golpe do machado no tronco de um zumbi crava (sem o sorteio).</summary>
        public static bool CravarNoZumbiNoTeste;

        /// <summary>Os testes (pelo MCP): a parte do zumbi que o último golpe pegou (região/membro).</summary>
        public static string ParteNoTeste = "";

        // (09/12/2026) a hitbox do tronco do zumbi, se o ponto (na cápsula do corpo inteiro) estiver a até 12 cm dela
        static Zombies.Hitbox TroncoPerto(Zombies.Zumbi z, Vector3 ponto)
        {
            if (z == null || z.hitboxes == null) return null;
            foreach (var h in z.hitboxes)
            {
                if (h == null || h.regiao != Zombies.RegiaoDoCorpo.Tronco || h.colisor == null || !h.colisor.enabled) continue;
                if ((h.colisor.ClosestPoint(ponto) - ponto).sqrMagnitude <= 0.12f * 0.12f) return h;
            }
            return null;
        }

        // no Golpear, depois do golpe do machado no tronco (a barriga, a cintura) de um zumbi: às vezes ele fica cravado ali, o
        // jogador solta na hora e o zumbi sai andando com ele. O anfitrião confere se o zumbi continua vivo depois do golpe (que
        // chegou antes) e tira o machado da mochila; aí a mão fica vazia. A pose: a da peça na mão agora, empurrada até a
        // cabeça entrar uns 4 cm no ponto, local no osso da hitbox (as outras máquinas prendem no mesmo osso)
        void TalvezCravarNoZumbi(Zombies.Hitbox h, Vector3 ponto)
        {
            if (MenuOnline.Bot || rede == null || !rede.IsOwner || !rede.IsSpawned || _id == 0 || _preso || _largando) return;
            var z = h != null ? h.zumbi : null;
            if (z == null || z.Morto || z.EhChefe || z.Petrificado || z.FaseDoEquilibrio == Zombies.Zumbi.Fase.Caindo) return;
            bool teste = CravarNoZumbiNoTeste;
            CravarNoZumbiNoTeste = false;
            if (!teste && Random.value >= Zombies.ZombieManager.ChanceDoMachadoNoZumbi * FatorDoMachadoNaMao) return;   // (06/12/2026: pelo desgaste)
            int osso = System.Array.IndexOf(z.hitboxes, h);
            if (osso < 0 || osso > 255) return;
            Vector3 dentro = ponto - (transform.position + Vector3.up * 1.2f);
            dentro = dentro.sqrMagnitude > 1e-4f ? dentro.normalized : transform.forward;
            // (06/12/2026) no Diagonal, o fio entra para onde ele aponta no acerto (fio_Diagonal.json: de cima para baixo)
            if ((_golpeDoMachado & 0x7F) == JogadorRede.GolpeDiagonal) dentro = transform.rotation * FioDoMachado.ApontaNoDiagonal;
            var peca = PecaDoMachado();
            Vector3 pos, escala;
            Quaternion giro;
            if (peca != null)
            {
                var cabeca = CabecaDoMachado(peca);
                pos = peca.transform.position + (ponto + dentro * 0.04f - cabeca);
                giro = peca.transform.rotation;
                escala = peca.transform.lossyScale;
            }
            else
            {
                pos = ponto - dentro * 0.3f;
                giro = Quaternion.LookRotation(dentro, Vector3.up);
                escala = Vector3.one;
            }
            var o = h.transform;
            Zombies.ZombieManager.PedirCravarMachado(z, (byte)osso, o.InverseTransformPoint(pos), Quaternion.Inverse(o.rotation) * giro, escala, _id);
        }

        // a peça do machado na mão do corpo (a malha: o MeshFilter dela)
        MeshFilter PecaDoMachado()
        {
            if (rede == null || rede.naMaoCorpo == null) return null;
            int k = Itens.MaoDe(Item.Machado);
            if (k < 0 || k >= rede.naMaoCorpo.Length || rede.naMaoCorpo[k] == null) return null;
            var mf = rede.naMaoCorpo[k].GetComponentInChildren<MeshFilter>(true);
            return mf != null && mf.sharedMesh != null ? mf : null;
        }

        // a ponta da peça mais longe da origem (a mão segura perto da origem; a cabeça fica no fim do cabo), no mundo
        static Vector3 CabecaDoMachado(MeshFilter mf)
        {
            var b = mf.sharedMesh.bounds;
            Vector3 s = b.size;
            int eixo = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            Vector3 a = b.center, c = b.center;
            a[eixo] = b.min[eixo];
            c[eixo] = b.max[eixo];
            return mf.transform.TransformPoint(a.sqrMagnitude > c.sqrMagnitude ? a : c);
        }
    }
}
