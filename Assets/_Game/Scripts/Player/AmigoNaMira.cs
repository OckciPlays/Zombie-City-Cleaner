using System.Collections.Generic;
using UnityEngine;

namespace ZombieCityCleaner.Player
{
    /// <summary>
    /// O amigo na lista do E (04/12/2026, a etapa 2 do Docs/28: "tratar o amigo"). Fica na raiz de cada outro jogador, junto
    /// da cápsula dele (o CharacterController, o colisor que a mira do E pega), posto pelo <see cref="TratarOAmigo"/> do
    /// jogador local. As opções são os curativos que dá para fazer nele com o que está na SUA mochila, o pior primeiro
    /// ("Segure E - Enfaixar o braço esquerdo de Ana com a atadura"), ou, com ele desmaiado ou dormindo, "Acordar Ana"; a
    /// roda escolhe, e segurar o E faz o mesmo de antes (<see cref="Tratamento.ComecarNoAmigo"/>,
    /// <see cref="InventarioJogador.AcordarOAmigo"/>). Machucado e sem curativo que sirva, a linha diz o porquê. Inteiro,
    /// nada: sem a bolinha em cada amigo que passa perto. Antes, o TratarOAmigo lia o E sozinho e desenhava a própria lista
    /// embaixo da mira (tocar o E trocava a opção, segurar começava).
    /// </summary>
    public class AmigoNaMira : Interagivel
    {
        /// <summary>A opção de acordar o amigo (as dos curativos são o item e a parte: <see cref="IdDoCurativo"/>).</summary>
        public const int Acordar = 0x10000;

        JogadorRede _amigo;
        // quem pede a lista (o jogador local) e o TratarOAmigo dele, guardados
        ArmaJogador _quem;
        TratarOAmigo _tratar;
        // as linhas da lista e os curativos delas, refeitos a cada 0,25 s (não a cada quadro), com a dica e o texto da barra
        readonly List<OpcaoDoE> _linhas = new List<OpcaoDoE>();
        readonly List<TratarOAmigo.Curativo> _curativos = new List<TratarOAmigo.Curativo>();
        string _dica, _acordando;
        float _proxima;
        bool _deitadoAntes;

        JogadorRede Amigo => _amigo != null ? _amigo : (_amigo = GetComponent<JogadorRede>());

        // desmaiado ou dormindo: só acordar, como antes
        bool Deitado
        {
            get
            {
                var a = Amigo;
                return a != null && a.Vida != null && (a.Vida.Desmaiado.Value || a.Vida.Dormindo.Value);
            }
        }

        /// <summary>O número da opção de um curativo: o item e a parte (o kit e o que vai pela boca, sem a parte).</summary>
        public static int IdDoCurativo(Loot.Item item, ParteDoCorpo parte) =>
            ((int)item << 8) | (PartesDoCorpo.CorpoTodo(item) || PartesDoCorpo.PelaBoca(item) ? 0xFF : (int)parte);

        // ------------------------------------------------------------------ a lista do E

        public override string Dica(ArmaJogador quem) => Linhas(quem).Count > 0 ? _dica : null;

        /// <summary>Os curativos (o pior primeiro) ou o acordar; sem curativo que sirva no amigo machucado, o porquê.</summary>
        public override void Opcoes(ArmaJogador quem, List<OpcaoDoE> lista)
        {
            var l = Linhas(quem);
            for (int i = 0; i < l.Count; i++) lista.Add(l[i]);
        }

        // a primeira opção que faz algo (os robôs e os testes)
        public override void Usar(ArmaJogador quem)
        {
            var l = Linhas(quem);
            for (int i = 0; i < l.Count; i++)
                if (l[i].id >= 0)
                {
                    Fazer(quem, l[i].id);
                    return;
                }
        }

        // (no jogo, o toque só chega aqui na linha do porquê, com o -1, que não faz nada: as outras opções se seguram, e o
        // toque nelas vem só dos testes)
        public override void UsarOpcao(ArmaJogador quem, int id) => Fazer(quem, id);

        public override void SeguradoOpcao(ArmaJogador quem, int id) => Fazer(quem, id);

        // (o curativo tem a barra dele logo depois, com o texto: aqui, só a do acordar)
        public override string SegurandoOpcao(ArmaJogador quem, int id) => id == Acordar ? _acordando : null;

        /// <summary>Pela proximidade, sem a mira em cima, só deitado (desmaiado ou dormindo): de pé, vale a mira, como antes.</summary>
        public override bool PorPerto => Deitado;

        public override Object Grupo => Amigo != null ? Amigo : this;

        /// <summary>A bolinha no peito dele (deitado, ela desce junto).</summary>
        public override Vector3 Ancora
        {
            get
            {
                var a = Amigo;
                if (a != null && a.ossoPeito != null) return a.ossoPeito.position;
                return transform.position + Vector3.up * 1.2f;
            }
        }

        // ------------------------------------------------------------------ por dentro

        // o TratarOAmigo de quem pede (o jogador local), guardado
        TratarOAmigo De(ArmaJogador quem)
        {
            if (quem != _quem)
            {
                _quem = quem;
                _tratar = quem != null ? quem.GetComponent<TratarOAmigo>() : null;
                _proxima = 0f;
            }
            return _tratar;
        }

        // quem pede pode cuidar dele agora (de pé, sem a tela, sem outro curativo correndo; ele vivo, perto e fora do carro)
        bool Pode(ArmaJogador quem, out TratarOAmigo t)
        {
            t = De(quem);
            return t != null && t.PodeCuidar && t.Alcanca(Amigo);
        }

        // as linhas da lista: refeitas a cada 0,25 s, na hora em que ele deita ou levanta, ou já ('agora': antes de fazer)
        List<OpcaoDoE> Linhas(ArmaJogador quem, bool agora = false)
        {
            if (!Pode(quem, out var t))
            {
                _linhas.Clear();
                _curativos.Clear();
                _proxima = 0f;
                return _linhas;
            }
            bool deitado = Deitado;
            if (!agora && Time.time < _proxima && deitado == _deitadoAntes) return _linhas;
            _proxima = Time.time + TratarOAmigo.RefazerACada;
            _deitadoAntes = deitado;
            _linhas.Clear();
            _curativos.Clear();
            var a = Amigo;
            string nome = TratarOAmigo.NomeDe(a);
            if (deitado)
            {
                _linhas.Add(new OpcaoDoE { texto = TratarOAmigo.TextoDeAcordar(a, nome), segurar = TratarOAmigo.SegurarPor, dono = this, id = Acordar });
                _acordando = $"Acordando {(nome ?? "o amigo")}";
            }
            else
            {
                t.Curativos(a, _curativos);
                for (int i = 0; i < _curativos.Count; i++)
                {
                    var c = _curativos[i];
                    _linhas.Add(new OpcaoDoE
                    {
                        texto = TratarOAmigo.Acao(c.item, c.parte, nome), segurar = TratarOAmigo.SegurarPor, dono = this,
                        id = IdDoCurativo(c.item, c.parte),
                    });
                }
                // machucado, sem nada da mochila que sirva: o porquê (inteiro, nada)
                if (_curativos.Count == 0 && (a.Vida.Corpo.Value.AlgoErrado || a.Vida.Vida.Value < a.Vida.vidaMaxima - 0.5f))
                    _linhas.Add(new OpcaoDoE { texto = TratarOAmigo.SemCurativo(nome), pronto = true, dono = this, id = -1 });
            }
            if (_linhas.Count > 0)
            {
                var o = _linhas[0];
                _dica = o.pronto ? o.texto : "[Segure E] " + o.texto;
            }
            return _linhas;
        }

        // a opção 'id' (o mesmo que o E segurado fazia antes): acordar, ou começar o curativo do item e da parte dela
        void Fazer(ArmaJogador quem, int id)
        {
            if (id < 0 || !Pode(quem, out var t)) return;
            var a = Amigo;
            if (id == Acordar)
            {
                if (Deitado) t.Acordar(a);
                return;
            }
            if (Deitado) return;
            // (refeitas agora: a pilha da mochila e a parte de agora)
            Linhas(quem, true);
            for (int i = 0; i < _curativos.Count; i++)
            {
                var c = _curativos[i];
                if (IdDoCurativo(c.item, c.parte) != id) continue;
                t.Comecar(a, c);
                return;
            }
        }
    }
}
