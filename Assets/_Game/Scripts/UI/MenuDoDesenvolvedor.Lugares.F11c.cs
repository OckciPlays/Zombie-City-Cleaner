using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Lugares" do F1, o F11c (12/12/2026, a Parte C, lote 3, onda 2: a feira; a tabela da seção 19 do projeto): 220 a
    /// feira no log (as bancas contra a cidade, as 2 peças, os feirantes, o caminho do comércio, o estoque), 221 ir à feira (a
    /// frente da banca 0, olhando para o feirante; os feirantes nascem nos próximos 5 s mesmo com você vendo a banca) e 222 repor a
    /// feira (as linhas do estoque de volta, se faltarem, e a reposição do amanhecer agora). Tudo no anfitrião (o TesteDosLugaresRpc).
    /// A situação pronta: 197 (conquistar) e 193 com n 10 (as 10 h), depois 221.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void AcaoDoF11c(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            switch (acao)
            {
                case 220:
                    aviso = RelatorioDaFeira();
                    break;
                case 221:
                {
                    var pedreira = PedreiraDoMundo.Instancia;
                    EstadoDoLugar estado = EstadoDoLugar.Fechado;
                    if (pedreira == null || !pedreira.Pedreira(out _, out estado))
                    {
                        aviso = "Sem a pedreira (o lugar \"Pedreira\" do registro) nesta cena.";
                        break;
                    }
                    // na frente da banca 0, 2,5 m além do freguês, olhando para o feirante
                    var fregues = FeiraDaCidadeDoCla.FreguesNoQuadro(0);
                    var ponto = fregues + FeiraDaCidadeDoCla.Frente(0) * 2.5f;
                    if (!IrNoMapaDosLugares(FeiraDaCidadeDoCla.NoMapa(ponto), FeiraDaCidadeDoCla.NoMapa(FeiraDaCidadeDoCla.FeiranteNoQuadro(0)), ref aviso)) break;
                    MoradoresDaPedreira.Instancia?.FeiraSemVista(5f);
                    aviso = $"Na feira, de frente para a banca 0 (a pedreira {estado}; {(MoradoresDaPedreira.FeiraDeDia ? "hora de feira: os feirantes nascem em até 5 s" : AcampamentosDoMundo.FeiraAberta ? $"fora da hora ({CicloDoDia.Hora:00} h; a feira é das 8h às 18h: 193 com n 10)" : "a feira fechada: conquiste com a 197")}).";
                    break;
                }
                case 222:
                {
                    var f = FeiraDaPedreira.Instancia;
                    aviso = f != null ? f.ReporAgora() : "Sem a feira (a partida começou?).";
                    break;
                }
            }
        }

        // a ação 220: tudo da feira no log (e o resumo no aviso)
        static string RelatorioDaFeira()
        {
            var sb = new StringBuilder();
            bool aberta = AcampamentosDoMundo.FeiraAberta;
            sb.Append($"[Feira] A feira: {(aberta ? "aberta (a pedreira Conquistado)" : "fechada (a pedreira não é Conquistado, ou a Parte C desligada)")}, "
                + $"{CicloDoDia.Hora:00} h ({(MoradoresDaPedreira.HoraDaFeira(CicloDoDia.Hora) ? "hora de feira" : "fora da hora: 8h às 18h")}).\n");
            sb.Append($"  o caminho do comércio: o 1 (sem acampamento): o estoque no acampamento {AcampamentosDoMundo.AcampamentoDaFeira} da lista do comércio, "
                + $"o feirante pelo papel Comerciante e o índice {AcampamentosDoMundo.PrimeiraBancaNaIdentidade} + a banca; o Quantos não muda "
                + $"({(AcampamentosDoMundo.Instancia != null ? AcampamentosDoMundo.Instancia.Quantos.ToString() : "?")}).\n");
            // as bancas contra a cidade (o mesmo do teste de fora)
            bool passa = FeiraDaCidadeDoCla.Conferir(out string texto);
            sb.Append($"  as {FeiraDaCidadeDoCla.Bancas} bancas contra a cidade: {(passa ? "tudo ok" : "COM FALHAS")}\n");
            foreach (var linha in texto.Split('\n'))
                if (!passa || linha.StartsWith("ok    banca") && linha.Contains("na praça")) sb.Append("    ").Append(linha).Append('\n');
            // as 2 peças (montadas ou não)
            var lc = LugaresNaCena.Instancia;
            foreach (var nome in new[] { LugaresNaCena.PecaDaFeira, LugaresNaCena.PecaDaFeiraFechada })
            {
                PecaDoLugar peca = null;
                if (lc != null)
                    foreach (var m in lc.Montadores)
                        foreach (var p in m.Pecas)
                            if (p.Nome == nome) peca = p;
                sb.Append($"  a peça \"{nome}\": {(peca == null ? "não está na lista" : peca.Objeto != null ? $"montada ({peca.Triangulos} triângulos)" : peca.Falhou ? "FALHOU" : "fora da cena")}\n");
            }
            // os feirantes e o estoque
            var md = MoradoresDaPedreira.Instancia;
            sb.Append("  os feirantes:\n").Append(md != null ? md.FeirantesNoTexto() : "  sem o gerente dos moradores").Append('\n');
            var ac = AcampamentosDoMundo.Instancia;
            var f = FeiraDaPedreira.Instancia;
            sb.Append($"  o estoque ({(f != null ? f.Estado() : "sem a feira")}):\n").Append(ac != null ? ac.EstoqueDaFeiraNoTexto() : "  sem o AcampamentosDoMundo");
            Debug.Log(sb.ToString());
            return $"A feira {(aberta ? "aberta" : "fechada")}: as bancas {(passa ? "ok" : "COM FALHAS")}; o resto no log (o Console).";
        }

        partial void LinhasDoF11c(StringBuilder sb)
        {
            if (!IsServer || !RegrasDaParteC.Ligada) return;
            var md = MoradoresDaPedreira.Instancia;
            int feirantes = 0;
            foreach (var s in Sobrevivente.Todos)
                if (s != null && s.IsSpawned && !s.Morto && AcampamentosDoMundo.ComercioDaFeira(s.Identidade.Value, out _, out _, out _)) feirantes++;
            sb.Append($"Feira: {(AcampamentosDoMundo.FeiraAberta ? "aberta" : "fechada")}, {(MoradoresDaPedreira.FeiraDeDia ? "de dia" : "sem feira agora")}, "
                + $"{feirantes} feirante(s) na cena{(md == null ? " (sem o gerente dos moradores)" : "")}\n");
        }

        partial void SecaoDoF11c(float u, float x, float w, ref float y)
        {
            float terco = (w - 12 * u) / 3f;
            if (GUI.Button(new Rect(x, y, terco, 26 * u), "A feira (220)", _botao)) TesteDosLugaresRpc(220, 0);
            if (GUI.Button(new Rect(x + terco + 6 * u, y, terco, 26 * u), "Ir à feira (221)", _botao)) TesteDosLugaresRpc(221, 0);
            if (GUI.Button(new Rect(x + 2 * (terco + 6 * u), y, terco, 26 * u), "Repor a feira (222)", _botao)) TesteDosLugaresRpc(222, 0);
            y += 34 * u;
        }
    }
}
