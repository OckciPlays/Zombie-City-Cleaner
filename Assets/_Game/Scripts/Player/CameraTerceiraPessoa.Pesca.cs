using UnityEngine;
using UnityEngine.InputSystem;
using ZombieCityCleaner.UI;
using ZombieCityCleaner.Video;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// A primeira pessoa na pesca e no caiaque (16/12/2026, a pedido do Pedro: "na pesca eu quero que deixe em primeira pessoa
    /// também, igual o mecanismo do carro que dá para alterar a perspectiva" e "O caiaque também pode ter primeira pessoa").
    /// <para>
    /// A pé com uma vara na mão (<see cref="Varas.EhVara"/>), ou sentado no caiaque (com qualquer coisa na mão, sem as mãos
    /// cheias), o V troca a terceira e a primeira pessoa, como no carro. A escolha (<see cref="PrimeiraNaPesca"/>) é uma só para a pesca a pé e o
    /// caiaque, separada da do carro (<see cref="PassageiroDoCarro.CameraDeTrasNoVeiculo"/>), e começa cada Play na terceira
    /// pessoa. Fora disso (guardou a vara, trocou de item, as mãos cheias, nadando, sentado no fogo, caído, no carro), a pé
    /// volta a ser sempre a terceira pessoa; a escolha fica lembrada, e sacar a vara de novo volta a ela. Com arma na mão a pé,
    /// nada muda: só a terceira pessoa.
    /// </para>
    /// <para>
    /// Na primeira pessoa volta o que a pesca já fazia nela (27/11/2026): os braços da vara (<c>Resources/BracosVara</c>), a
    /// linha saindo da ponta da vara na tela (<see cref="PescaJogador"/>.Ponta), o lance pelo olho; no caiaque com o remo, o
    /// corpo sem a cabeça (07/11/2026). Nada vai pela rede: a câmera é só do dono, e os outros veem o mesmo corpo.
    /// </para>
    /// </summary>
    public partial class CameraTerceiraPessoa
    {
        /// <summary>A escolha do V na pesca e no caiaque: true, a primeira pessoa. Começa cada Play na terceira pessoa.</summary>
        public static bool PrimeiraNaPesca { get; set; }

        /// <summary>Para os testes no Play: um V da pesca neste quadro (lido e zerado no Update).</summary>
        public static bool VNoTeste { get; set; }

        // (o domínio não recarrega entre um Play e outro)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAPesca()
        {
            PrimeiraNaPesca = false;
            VNoTeste = false;
        }

        // (o VidaJogador põe o do caiaque e o da pesca em tempo de jogo: procurados até achar)
        PassageiroDoCaiaque _caiaque;
        PescaJogador _pesca;
        // a primeira pessoa da pesca no último quadro aplicado (para realinhar a mira quando ela vem ou vai sozinha)
        bool _pescaAntes;
        // sentado no caiaque no último quadro aplicado (a revisão: no quadro em que ele desce, a cabeça ainda tem o olhar do banco)
        bool _noCaiaqueAntes;

        bool NoCaiaque
        {
            get
            {
                if (_caiaque == null) _caiaque = GetComponent<PassageiroDoCaiaque>();
                return _caiaque != null && _caiaque.NoCaiaque;
            }
        }

        /// <summary>
        /// O V da pesca vale agora, sem as mãos cheias: sentado no caiaque (com qualquer coisa na mão) ou a pé com uma vara na
        /// mão (sem nadar e fora do fogo). Nunca no carro, caído, desmaiado, dormindo, morto ou fugindo no colapso, nem com a
        /// primeira pessoa a pé religada (<see cref="PrimeiraPessoaAPe"/>, que tem o V dela).
        /// </summary>
        public bool PodeTrocarNaPesca
        {
            get
            {
                // (só o dono)
                if (PrimeiraPessoaAPe || rede == null || !rede.IsSpawned || !rede.IsOwner) return false;
                if (rede.Passageiro != null && rede.Passageiro.NoCarro) return false;
                var v = rede.Vida;
                if (v != null && (v.Caido.Value || v.Desmaiado.Value || v.Dormindo.Value || v.Vida.Value <= 0f)) return false;
                if (ColapsoDoJogador.Local != null && ColapsoDoJogador.Local.Fugindo) return false;
                // (a revisão) as mãos cheias (o peixe grande, o pneu) também sentado: pescado no caiaque, o peixe vai para as mãos,
                // e o W pega o remo com ele (o corpo à mostra com o peixe e o _peixeNoOlho na tela ao mesmo tempo)
                if (arma != null && arma.MaosOcupadas) return false;
                if (NoCaiaque) return true;
                return arma != null && Varas.EhVara(arma.NaMao) && !arma.MaosOcupadas
                       && movimento != null && !movimento.Nadando && !SentarNoFogo.Sentado;
            }
        }

        /// <summary>A primeira pessoa da pesca vale neste quadro.</summary>
        bool PrimeiraNaPescaAgora => PrimeiraNaPesca && PodeTrocarNaPesca;

        // (a revisão) a vista presa na terceira pessoa ou tomada por outra câmera: a proteção, o craft, o capô aberto e as
        // lunetas (a da arma e a do mirante da arena, LunetaNaMira, que não abre tela). Nelas o V não troca a escolha às
        // escondidas e o aviso não aparece
        bool VistaPresa => NaProtecao || NoCraft || (capo != null && capo.Aberta) || AmbienteDoDia.NaLuneta;

        // o V da pesca (no Update, com o jogo no controle): só troca a escolha; o realinhar da mira fica no AntesDeAplicar
        void VNaPesca()
        {
            // (a revisão) (só o dono)
            if (rede == null || !rede.IsOwner) return;
            var teclado = Keyboard.current;
            bool v = VNoTeste || (teclado != null && teclado.vKey.wasPressedThisFrame);
            VNoTeste = false;
            if (!v || !PodeTrocarNaPesca || VistaPresa) return;
            PrimeiraNaPesca = !PrimeiraNaPesca;
        }

        // antes do Aplicar: quando a vista muda por causa da pesca (o V, guardar ou sacar a vara, as mãos cheias, nadar), a pé e
        // fora da briga, a nova câmera marca o mesmo ponto (como o V antigo). No caiaque não: o movimento fica desligado e o
        // caiaque gira a cabeça; nem no quadro em que ele desce (a cabeça ainda olha do banco: descia de costas ou olhando o
        // chão). Indo para a primeira pessoa, a saída do veículo de trás não vale mais (a câmera, quando voltar para trás, sai
        // da cabeça, como sempre)
        void AntesDeAplicar(bool querer, bool pesca)
        {
            bool noCaiaque = NoCaiaque;
            if (_conhecida && querer != _aplicada && pesca != _pescaAntes && !_realinhar.HasValue
                && !noCaiaque && !_noCaiaqueAntes && movimento != null && movimento.enabled && !movimento.NaBriga)
                _realinhar = PontoMirado();
            if (pesca && !querer) _doVeiculoDeTras = false;
            _pescaAntes = pesca;
            _noCaiaqueAntes = noCaiaque;
        }

        // o aviso do V, como o do carro ("V: 1ª pessoa" / "V: de fora"), embaixo no meio, em cima da barra das armas. Não na
        // pesca em si (lançando, esperando, na briga: o Pedro pediu a pesca sem nada escrito, 27/11/2026)
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (MenuOnline.Aberto || MenuOnline.ComTela || MenuOnline.Cinema || ModoVideo.Ligado || GravacaoNoMundo.SemHud) return;
            if (VistaPresa) return;
            if (!PodeTrocarNaPesca) return;
            if (_pesca == null) _pesca = GetComponent<PescaJogador>();
            if (_pesca != null && _pesca.Pescando) return;
            float u = Screen.height / 720f;
            float baixo = Screen.height - 8f * u;
            if (rede.Inventario != null) baixo = Mathf.Min(baixo, rede.Inventario.TopoDaBarra(u));
            var estilo = EstilosDoHud.Rotulo(Mathf.RoundToInt(14 * u), FontStyle.Normal, TextAnchor.LowerCenter);
            float largura = 320f * u;
            var r = new Rect(Screen.width / 2f - largura / 2f, baixo - 26f * u, largura, 24f * u);
            string texto = Ativa ? "V: 1ª pessoa" : "V: de fora";
            float s = Mathf.Max(1f, Mathf.Round(1.5f * u));
            estilo.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(r.x + s, r.y + s, r.width, r.height), texto, estilo);
            estilo.normal.textColor = new Color(0.8f, 0.78f, 0.72f);
            GUI.Label(r, texto, estilo);
        }
    }
}
