using System.Text;
using UnityEngine;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Lugares" do F1, o esqueleto do lote 2 (11/12/2026, a Parte C, lote 2: o D0). O TesteDosLugaresRpc manda para cá
    /// as ações de 100 em diante; aqui elas vão para o método parcial de cada módulo (a tabela da seção 19 do projeto):
    /// 100–119 o D6a e o D6b, 120–129 o D7a e o D7b, 130–139 o D8, 140–159 o D9a e o D9b, e a 151 (a vitrine) o K2. Um método
    /// parcial só aceita uma implementação: por isso um por módulo (e não um por faixa), e cada um responde só às suas ações
    /// (o aviso fica null nas outras, como as do lote 1). 160 em diante: o lote 3. As linhas do resumo e os botões, idem.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        /// <summary>Do TesteDosLugaresRpc (no anfitrião), para as ações de 100 em diante.</summary>
        void AcaoDoLote2(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            Debug.Log($"[F1 Lote 2] Ação {acao}: {NomeDaAcaoDoLote2(acao)}.");
            if (acao >= 160)
            {
                aviso = $"A ação {acao} é do lote 3.";
                return;
            }
            if (acao <= 119)
            {
                AcaoDoD6a(acao, n, quem, ref aviso);
                AcaoDoD6b(acao, n, quem, ref aviso);
            }
            else if (acao <= 129)
            {
                AcaoDoD7a(acao, n, quem, ref aviso);
                AcaoDoD7b(acao, n, quem, ref aviso);
            }
            else if (acao <= 139) AcaoDoD8(acao, n, quem, ref aviso);
            else if (acao == 151) AcaoDoK2(acao, n, quem, ref aviso);
            else
            {
                AcaoDoD9a(acao, n, quem, ref aviso);
                AcaoDoD9b(acao, n, quem, ref aviso);
            }
            if (aviso == null) aviso = $"A ação {acao} ainda não existe (o módulo dela não entrou).";
        }

        /// <summary>O nome da ação (a tabela da seção 19), para o log "[F1 Lote 2] Ação A: nome."</summary>
        static string NomeDaAcaoDoLote2(byte acao) => acao switch
        {
            100 => "invasão na vista",
            101 => "invasão no papel",
            102 => "20 no papel",
            103 => "rivais contra guardas",
            104 => "sentados",
            105 => "tirar o teste",
            106 => "o contador do cérebro",
            107 => "galão no muro",
            108 => "o ritmo",
            109 => "zerar o ritmo",
            120 => "ir à North Shore",
            121 => "o meio da cidadela",
            122 => "trocar o estilo",
            123 => "o pedido",
            124 => "hostil/amiga",
            125 => "as caras",
            126 => "o horário",
            130 => "ir à serraria",
            131 => "o galpão",
            132 => "a época",
            133 => "conferir os lotes",
            140 => "o alambrado",
            141 => "o portão",
            142 => "a borda",
            144 => "a volta por fora",
            145 => "invasão de carro",
            146 => "olheiros",
            147 => "o estado da pedreira",
            148 => "o holofote",
            151 => "a vitrine do K2",
            _ => acao >= 160 ? "do lote 3" : "sem nome na tabela",
        };

        // as ações de cada módulo (cada um no seu arquivo: MenuDoDesenvolvedor.Lugares.D6a.cs, .D6b.cs, .D7a.cs, .D7b.cs, .D8.cs,
        // .D9a.cs, .D9b.cs e .K2.cs); cada um deixa o aviso null nas ações que não são dele
        partial void AcaoDoD6a(byte acao, int n, JogadorRede quem, ref string aviso);   // 104, 105, 106
        partial void AcaoDoD6b(byte acao, int n, JogadorRede quem, ref string aviso);   // 100–103, 105 (os invasores), 107–109
        partial void AcaoDoD7a(byte acao, int n, JogadorRede quem, ref string aviso);   // 120–122, 125, 126
        partial void AcaoDoD7b(byte acao, int n, JogadorRede quem, ref string aviso);   // 123, 124
        partial void AcaoDoD8(byte acao, int n, JogadorRede quem, ref string aviso);    // 130–133
        partial void AcaoDoD9a(byte acao, int n, JogadorRede quem, ref string aviso);   // 140–142, 144, 147, 148
        partial void AcaoDoD9b(byte acao, int n, JogadorRede quem, ref string aviso);   // 145, 146
        partial void AcaoDoK2(byte acao, int n, JogadorRede quem, ref string aviso);    // 151

        // ------------------------------------------------------------------ o painel (o PainelDosLugares chama)

        /// <summary>As linhas do lote 2 no resumo do painel: a do D0 (os relatórios e as bases) e a de cada módulo.</summary>
        void LinhasDoLote2(StringBuilder sb)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm != null) sb.Append(sdm.ResumoDoLote2()).Append('\n');
            LinhasDoD6a(sb);
            LinhasDoD6b(sb);
            LinhasDoD7a(sb);
            LinhasDoD7b(sb);
            LinhasDoD8(sb);
            LinhasDoD9a(sb);
            LinhasDoD9b(sb);
            LinhasDoK2(sb);
        }

        partial void LinhasDoD6a(StringBuilder sb);
        partial void LinhasDoD6b(StringBuilder sb);
        partial void LinhasDoD7a(StringBuilder sb);
        partial void LinhasDoD7b(StringBuilder sb);
        partial void LinhasDoD8(StringBuilder sb);
        partial void LinhasDoD9a(StringBuilder sb);
        partial void LinhasDoD9b(StringBuilder sb);
        partial void LinhasDoK2(StringBuilder sb);

        /// <summary>Os botões do lote 2, abaixo dos do lote 1: o título, a vitrine do K2 e a seção de cada módulo.</summary>
        void SecaoDoLote2(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 20 * u), "Lote 2 (ações 100–159)", _texto);
            y += 22 * u;
            SecaoDoD6a(u, x, w, ref y);
            SecaoDoD6b(u, x, w, ref y);
            SecaoDoD7a(u, x, w, ref y);
            SecaoDoD7b(u, x, w, ref y);
            SecaoDoD8(u, x, w, ref y);
            SecaoDoD9a(u, x, w, ref y);
            SecaoDoD9b(u, x, w, ref y);
            if (GUI.Button(new Rect(x, y, w, 26 * u), "A vitrine do K2 (151)", _botao)) TesteDosLugaresRpc(151, NDosLugares);
            y += 34 * u;
        }

        partial void SecaoDoD6a(float u, float x, float w, ref float y);
        partial void SecaoDoD6b(float u, float x, float w, ref float y);
        partial void SecaoDoD7a(float u, float x, float w, ref float y);
        partial void SecaoDoD7b(float u, float x, float w, ref float y);
        partial void SecaoDoD8(float u, float x, float w, ref float y);
        partial void SecaoDoD9a(float u, float x, float w, ref float y);
        partial void SecaoDoD9b(float u, float x, float w, ref float y);
    }
}
