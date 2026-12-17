using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D6b, a seção 8.4 do projeto) As invasões do refúgio na folha da direita das anotações,
    /// logo depois dos moradores: o título "Invasões" e os 5 relatórios mais novos, do mais novo para o mais velho ("Dia 14, 3h:
    /// 5 do clã, enquanto você estava fora. O refúgio aguentou. 2 deles caíram. A Ana Souza se feriu. ..."). O texto é montado em
    /// cada máquina (os relatórios e as fichas chegam pela rede; os nomes com o artigo pelo sexo da ficha) e refeito no máximo a
    /// cada meio segundo, como o dos moradores.
    /// </summary>
    public partial class CadernoDeMissoes
    {
        static readonly List<string> _linhasDasInvasoes = new List<string>();
        static readonly List<string> _linhasNovasDasInvasoes = new List<string>();
        static readonly List<string> _quebraDasInvasoes = new List<string>();
        static bool _invasoesMudaram = true;
        static float _textoDasInvasoesEm = -1f, _larguraDasInvasoes = -1f;
        static GUIStyle _estiloDasInvasoes;
        static readonly StringBuilder _sbDasInvasoes = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAsInvasoes()
        {
            _linhasDasInvasoes.Clear();
            _linhasNovasDasInvasoes.Clear();
            _quebraDasInvasoes.Clear();
            _invasoesMudaram = true;
            _textoDasInvasoesEm = -1f;
            _larguraDasInvasoes = -1f;
            _estiloDasInvasoes = null;
        }

        // (do CadernoDeMissoes.Anotacoes.cs, logo depois do LinhasDoRefugio) o título e os relatórios, desenhados
        static void LinhasDasInvasoes(float x, float largura, float altura, ref float y)
        {
            if (_linhaDaPagina == null || _faseDaPagina == null) return;
            if (Time.unscaledTime - _textoDasInvasoesEm > 0.5f || _textoDasInvasoesEm < 0f)
            {
                _textoDasInvasoesEm = Time.unscaledTime;
                MontarAsLinhasDasInvasoes();
            }
            if (_linhasDasInvasoes.Count == 0) return;
            if (_invasoesMudaram || !Mathf.Approximately(largura, _larguraDasInvasoes) || _estiloDasInvasoes != _linhaDaPagina)
            {
                _invasoesMudaram = false;
                _larguraDasInvasoes = largura;
                _estiloDasInvasoes = _linhaDaPagina;
                _quebraDasInvasoes.Clear();
                for (int i = 0; i < _linhasDasInvasoes.Count; i++)
                {
                    if (i > 0) _quebraDasInvasoes.Add("");
                    Quebrar(_linhasDasInvasoes[i], largura, _linhaDaPagina, _quebraDasInvasoes, false);
                }
            }
            y += altura;
            GUI.color = Tinta;
            GUI.Label(new Rect(x, y, largura, altura * 1.3f), "Invasões", _faseDaPagina);
            y += altura * 1.3f;
            foreach (var l in _quebraDasInvasoes)
            {
                if (l.Length > 0)
                {
                    GUI.color = Tinta;
                    GUI.Label(new Rect(x, y, largura, altura), l, _linhaDaPagina);
                    y += altura;
                }
                else y += altura * 0.4f;
            }
        }

        static void MontarAsLinhasDasInvasoes()
        {
            var novas = _linhasNovasDasInvasoes;
            novas.Clear();
            var lista = SobreviventesDoMundo.Relatorios;
            int ate = Mathf.Max(0, lista.Count - RegrasDoLote2.RelatoriosNoCaderno);
            for (int i = lista.Count - 1; i >= ate; i--) novas.Add(TextoDoRelatorio(lista[i]));
            bool iguais = novas.Count == _linhasDasInvasoes.Count;
            for (int i = 0; iguais && i < novas.Count; i++) iguais = novas[i] == _linhasDasInvasoes[i];
            if (iguais) return;
            _linhasDasInvasoes.Clear();
            _linhasDasInvasoes.AddRange(novas);
            _invasoesMudaram = true;
        }

        /// <summary>O texto de um relatório (a seção 16 do projeto; o que for zero não aparece). Qualquer máquina.</summary>
        internal static string TextoDoRelatorio(in RelatorioDaInvasao r)
        {
            var sb = _sbDasInvasoes;
            sb.Clear();
            sb.Append("Dia ").Append(r.dia).Append(", ").Append(r.hora).Append("h: ");
            if (r.Fim == FimDaInvasao.Adiada)
            {
                sb.Append("Os olheiros não voltaram: a invasão atrasou.");
                return sb.ToString();
            }
            sb.Append(r.invasores).Append(" do clã, ").Append(r.Como switch
            {
                ComoFoiAInvasao.APe => "a pé",
                ComoFoiAInvasao.DeCarro => "de carro",
                _ => "enquanto você estava fora",
            }).Append('.');
            sb.Append(' ').Append(r.Fim switch
            {
                FimDaInvasao.Entraram => "Eles chegaram ao núcleo.",
                FimDaInvasao.Fugiram => "Eles fugiram.",
                _ => "O refúgio aguentou.",
            });
            if (r.mortosDeles == 1) sb.Append(" 1 deles caiu.");
            else if (r.mortosDeles > 1) sb.Append(' ').Append(r.mortosDeles).Append(" deles caíram.");
            string f1 = ComArtigo(r.ferido1), f2 = ComArtigo(r.ferido2);
            if (f1 != null && f2 != null) sb.Append(' ').Append(Maiuscula(f1)).Append(" e ").Append(f2).Append(" se feriram.");
            else if (f1 != null || f2 != null) sb.Append(' ').Append(Maiuscula(f1 ?? f2)).Append(" se feriu.");
            string morto = ComArtigo(r.morto);
            if (morto != null) sb.Append(' ').Append(Maiuscula(morto)).Append(" morreu.");
            if (r.comidaLevada == 1) sb.Append(" Levaram 1 comida.");
            else if (r.comidaLevada > 1) sb.Append(" Levaram ").Append(r.comidaLevada).Append(" comidas.");
            if (r.muroPerdido > 0) sb.Append(r.eraPortao != 0 ? " O portão" : " O muro").Append(" ficou com ").Append(100 - r.muroPerdido).Append("%.");
            string heroi = ComArtigo(r.heroi);
            if (heroi != null) sb.Append(' ').Append(Maiuscula(heroi)).Append(" segurou o portão.");
            if (r.Como != ComoFoiAInvasao.NoPapel && r.semente != 0)
                sb.Append(" Quem mandava era ").Append(NomesDosNpcs.Nome(r.semente, (r.semente & 1) != 0)).Append('.');
            return sb.ToString();
        }

        // "a Ana Souza" / "o Caio Lima" pela ficha (null: ninguém, ou a ficha já saiu da lista)
        static string ComArtigo(ushort id)
        {
            if (id == 0) return null;
            var r = RefugioDoMundo.Instancia;
            if (r == null || !r.Ficha(id, out var f)) return null;
            return (f.mulher != 0 ? "a " : "o ") + RefugioDoMundo.NomeDaFicha(f);
        }

        // (o Maiuscula é o do CadernoDeMissoes.Fichas.cs)
    }
}
