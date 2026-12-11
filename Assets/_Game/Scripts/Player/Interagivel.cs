using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// Uma coisa que o jogador usa com E, olhando para ela de perto: uma arma do painel, a porta do bunker, um
    /// interruptor. A mira (<see cref="ArmaJogador"/>) procura o colisor dela; a dica aparece embaixo da mira.
    /// </summary>
    public abstract class Interagivel : MonoBehaviour
    {
        /// <summary>O texto embaixo da mira ("[E] ..."), ou null se agora não dá para usar.</summary>
        public abstract string Dica(ArmaJogador quem);

        /// <summary>O jogador local apertou E olhando para isto.</summary>
        public abstract void Usar(ArmaJogador quem);

        // (04/12/2026, a etapa 2 do Docs/28: "tudo pelo E") saíram o UsaClique e o Clicar: o clique esquerdo nas coisas (o
        // macaco apoiado subindo e descendo o carro, a lenha e o assar na fogueira) virou opção da lista do E

        /// <summary>
        /// Isto está dentro do que a mira achou antes (no mesmo raio) e ganha dele: o saque de um móvel, atrás da caixa de
        /// colisão dele ou dentro da gaveta aberta (o gatilho dela é maior que ela). 'ponto': onde o raio bateu no de antes;
        /// 'antes': ele, se é uma coisa que se usa (null: um colisor sólido sem nada). Falso na maioria.
        /// </summary>
        public virtual bool GanhaDe(Vector3 ponto, Interagivel antes) => false;

        /// <summary>
        /// Segurar o E: quantos segundos (0: não se segura; o E aperta, <see cref="Usar"/>). Com mais que 0, o E começa a
        /// segurar (uma barra embaixo da mira), e só depois do tempo, com o E ainda apertado e a mira nisto, vem o
        /// <see cref="Segurado"/>: arrombar a porta trancada.
        /// </summary>
        public virtual float Segurar(ArmaJogador quem) => 0f;

        /// <summary>O jogador local segurou o E pelo tempo de <see cref="Segurar"/> olhando para isto.</summary>
        public virtual void Segurado(ArmaJogador quem) { }

        /// <summary>O texto da barra de segurar ("Arrombando com a gazua").</summary>
        public virtual string Segurando(ArmaJogador quem) => null;

        /// <summary>
        /// Um toque no E (soltar logo depois de apertar), com o segurar começado, usa a coisa (<see cref="Usar"/>; 11/11/2026, a
        /// etapa 5b): a porta com as tábuas na mochila abre no toque e é pregada segurando. Falso na maioria (o toque não faz
        /// nada: arrombar).
        /// </summary>
        public virtual bool ToqueUsa(ArmaJogador quem) => false;

        // ------------------------------------------------------------------ a lista do E (04/12/2026, a etapa 2 do Docs/28)

        /// <summary>
        /// As opções desta coisa, na ordem da lista (a primeira é a que aparece em destaque ao mirar). A de antes embrulha a dica
        /// de sempre numa opção só (o E de sempre: toque, segurar, o toque que usa); as que já foram convertidas listam cada
        /// ação ("Abrir a gaveta de cima", "Abrir a gaveta do meio"...).
        /// </summary>
        public virtual void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            string dica = Dica(quem);
            if (dica == null) return;
            // (a cada quadro: a mesma dica de antes não é refeita)
            if (dica != _ultimaDica)
            {
                _ultimaDica = dica;
                _ultimoTexto = SemATecla(dica, out _ultimoPronto);
            }
            lista.Add(new OpcaoDoE
            {
                texto = _ultimoTexto, pronto = _ultimoPronto, segurar = Segurar(quem), toqueUsa = ToqueUsa(quem),
                dono = this, id = 0,
            });
        }

        static string _ultimaDica, _ultimoTexto;
        static bool _ultimoPronto;

        /// <summary>O E (um toque) na opção 'id' desta coisa. A de antes: o <see cref="Usar"/>.</summary>
        public virtual void UsarOpcao(ArmaJogador quem, int id) => Usar(quem);

        /// <summary>O E segurado até o fim na opção 'id'. A de antes: o <see cref="Segurado"/>.</summary>
        public virtual void SeguradoOpcao(ArmaJogador quem, int id) => Segurado(quem);

        /// <summary>O texto da barra segurando a opção 'id'. A de antes: o <see cref="Segurando"/>.</summary>
        public virtual string SegurandoOpcao(ArmaJogador quem, int id) => Segurando(quem);

        /// <summary>
        /// Aparece pela proximidade, sem a mira em cima (o carro, a caçamba, o item no chão). As gavetas e portas dos móveis e
        /// o saque dentro deles, não: numa cozinha, vale só o que está na mira.
        /// </summary>
        public virtual bool PorPerto => true;

        /// <summary>As coisas do mesmo grupo têm uma bolinha só (as portas e gavetas de um móvel).</summary>
        public virtual Object Grupo => this;

        /// <summary>
        /// (04/12/2026) Onde isto fica, para a escolha feita com a roda: a mira que anda entre coisas do mesmo compartimento
        /// (do item A para o item B da mesma gaveta aberta, do item para a própria gaveta) não desfaz a opção escolhida; para
        /// outro compartimento (a gaveta do lado), vale a mira de novo. O padrão é o grupo (o carro inteiro, por exemplo).
        /// </summary>
        public virtual Object CompartimentoDoE => Grupo;

        /// <summary>Onde fica a bolinha (e a lista, quando ela vem pela proximidade).</summary>
        public virtual Vector3 Ancora
        {
            get
            {
                var c = GetComponent<Collider>();
                return c != null ? c.bounds.center : transform.position;
            }
        }

        /// <summary>
        /// A dica de antes sem a tecla do começo ("[E] Abrir a porta" vira "Abrir a porta"). Com outras teclas no meio (várias
        /// ações numa linha, com "·"), fica inteira, com as teclas no jeito novo ("E - ", "Segure E - "), e 'pronto' volta true.
        /// </summary>
        public static string SemATecla(string dica, out bool pronto)
        {
            pronto = false;
            string t = dica.Trim();
            foreach (var tecla in Teclas)
                if (t.StartsWith(tecla.de))
                {
                    string resto = t.Substring(tecla.de.Length).TrimStart();
                    if (resto.IndexOf('[') < 0 && tecla.para == "E - ") return resto;
                    break;
                }
            pronto = true;
            foreach (var tecla in Teclas) t = t.Replace(tecla.de + " ", tecla.para).Replace(tecla.de, tecla.para);
            return t;
        }

        static readonly (string de, string para)[] Teclas =
        {
            ("[Segure E]", "Segure E - "), ("[segure E]", "Segure E - "), ("[E]", "E - "), ("[Clique]", "Clique - "),
            ("[clique]", "Clique - "),
        };
    }
}
