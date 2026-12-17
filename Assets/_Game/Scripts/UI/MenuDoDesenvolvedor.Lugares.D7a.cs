using System.Collections;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 2: o D7a) A parte do D7a na aba "Lugares" do F1 (a seção 19 do projeto): as ações 120 (ir à
    /// North Shore, 30 m fora do portão), 121 (a praça da base mais perto), 122 (trocar o estilo da base mais perto, forçado, com
    /// o log das categorias e dos papéis nos dois estilos), 125 (as caras: a semente e o nome de cada posto) e 126 (o horário:
    /// 8h, 14h, 18h30, 22h e 2h em sequência, e quem está em qual ponto), a linha do resumo e os botões. Só no anfitrião: o
    /// TesteDosLugaresRpc manda para cá.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        static readonly float[] HorasDaCidadela = { 8f, 14f, 18.5f, 22f, 2f };
        static int _proximaHoraDaCidadela;

        partial void AcaoDoD7a(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao != 120 && acao != 121 && acao != 122 && acao != 125 && acao != 126) return;
            var am = AcampamentosDoMundo.Instancia;
            var d = MundoDoJogo.Pronto;
            if (am == null || d == null)
            {
                aviso = "Sem os acampamentos (a partida não está pronta).";
                return;
            }
            var pe = quem != null ? quem.transform.position : transform.position;
            switch (acao)
            {
                case 120:
                {
                    int a = AcampamentoDoLugar(LugaresDaParteC.NomeDaNorthShore);
                    var p = a >= 0 ? am.Planta(a) : null;
                    if (p == null) { aviso = "Sem a North Shore no registro."; return; }
                    var fora = p.Mundo(new Vector3(0f, 0f, p.Meia + 30f));
                    var portao = p.Mundo(new Vector3(0f, 0f, p.Meia));
                    if (!IrNoMapaDosLugares(OrigemDeLakewood.NoMapa(new Vector2(fora.x, fora.z)), OrigemDeLakewood.NoMapa(new Vector2(portao.x, portao.z)), ref aviso)) return;
                    aviso = $"A 30 m do portão do {p.Lugar.Nome} ({AcampamentosDoMundo.EstiloDe(a)}).";
                    return;
                }
                case 121:
                {
                    int a = BaseMaisPerto(am, d, pe, out float dist);
                    var p = a >= 0 ? am.Planta(a) : null;
                    if (p == null) { aviso = "Nenhuma base aliada no mundo."; return; }
                    var c = p.Cidadela;
                    var meio = p.Mundo(c != null ? c.FogueiraGrande : Vector3.zero);
                    var lugar = p.Mundo(new Vector3(0f, 0f, PlantaDaCidadela.RaioDaPraca - 1f));
                    if (!IrNoMapaDosLugares(OrigemDeLakewood.NoMapa(new Vector2(lugar.x, lugar.z)), OrigemDeLakewood.NoMapa(new Vector2(meio.x, meio.z)), ref aviso)) return;
                    aviso = $"Na praça do {p.Lugar.Nome} ({AcampamentosDoMundo.EstiloDe(a)}; estava a {dist:0} m).";
                    return;
                }
                case 122:
                {
                    int a = BaseMaisPerto(am, d, pe, out _);
                    if (a < 0) { aviso = "Nenhuma base aliada no mundo."; return; }
                    var novo = AcampamentosDoMundo.ForcarOEstilo(a);
                    aviso = $"{d.Acampamentos[a].Nome}: o estilo forçado em {novo}. " + CompararOsEstilos(d, a);
                    return;
                }
                case 125:
                    aviso = AsCaras(am, d, pe);
                    return;
                case 126:
                {
                    var ciclo = CicloDoDia.Instancia;
                    if (ciclo == null) { aviso = "Sem o relógio do mundo."; return; }
                    int k = n >= 1 && n <= HorasDaCidadela.Length ? n - 1 : _proximaHoraDaCidadela;
                    _proximaHoraDaCidadela = (k + 1) % HorasDaCidadela.Length;
                    float h = HorasDaCidadela[k];
                    int dia = CicloDoDia.Dia;
                    if (CicloDoDia.Hora >= h) dia++;
                    ciclo.Definir(h, dia);
                    int a = BaseMaisPerto(am, d, pe, out _);
                    StartCoroutine(QuemEstaOnde(am, a, h, 8f));
                    aviso = $"Agora: dia {dia}, {h:00.0} h (o próximo: {HorasDaCidadela[_proximaHoraDaCidadela]:00.0} h). Quem está onde vai para o log em 8 s.";
                    return;
                }
            }
        }

        partial void LinhasDoD7a(StringBuilder sb)
        {
            var am = AcampamentosDoMundo.Instancia;
            var d = MundoDoJogo.Pronto;
            if (am == null || d == null) return;
            sb.Append("Cidadela: ");
            bool alguma = false;
            for (int a = 0; a < d.Acampamentos.Count; a++)
            {
                var l = SobreviventesDoMundo.BaseAliadaDoAcampamento(a);
                if (l == null) continue;
                if (alguma) sb.Append(", ");
                alguma = true;
                sb.Append(l.Nome).Append(' ').Append(a < am.Quantos ? AcampamentosDoMundo.EstiloDe(a).ToString() : "fora (a Parte C desligada)");
                if (AcampamentosDoMundo.EstiloForcado(a)) sb.Append(" (forçado)");
            }
            if (!alguma) sb.Append("nenhuma base aliada");
            sb.Append($"; {AcampamentosDoMundo.FogosDaCidadela} fogos acesos aqui.\n");
        }

        partial void SecaoDoD7a(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ir à North Shore (120)", _botao)) TesteDosLugaresRpc(120, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "A praça da cidadela (121)", _botao)) TesteDosLugaresRpc(121, n);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Trocar o estilo (122)", _botao)) TesteDosLugaresRpc(122, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "As caras (125)", _botao)) TesteDosLugaresRpc(125, n);
            y += 30 * u;
            string hora = n >= 1 && n <= HorasDaCidadela.Length ? $"{HorasDaCidadela[n - 1]:00.0} h" : "a próxima hora";
            if (GUI.Button(new Rect(x, y, w, 26 * u), $"O horário da cidadela (126): {hora}", _botao)) TesteDosLugaresRpc(126, n);
            y += 34 * u;
        }

        // ------------------------------------------------------------------ as contas

        // o acampamento do lugar (pelo nome no registro); -1 sem ele
        static int AcampamentoDoLugar(string nome)
        {
            var reg = SobreviventesDoMundo.RegistroDosLugares;
            if (reg == null) return -1;
            foreach (var l in reg)
                if (l != null && l.Ativo && l.Nome == nome) return l.Acampamento;
            return -1;
        }

        // a base aliada mais perto do ponto (o acampamento; -1 sem nenhuma)
        static int BaseMaisPerto(AcampamentosDoMundo am, IMundoDoJogo d, Vector3 ponto, out float distancia)
        {
            distancia = float.MaxValue;
            int melhor = -1;
            for (int a = 0; a < d.Acampamentos.Count; a++)
            {
                if (SobreviventesDoMundo.BaseAliadaDoAcampamento(a) == null) continue;
                float dist = Vector2.Distance(new Vector2(ponto.x, ponto.z), d.Acampamentos[a].Centro);
                if (dist < distancia)
                {
                    distancia = dist;
                    melhor = a;
                }
            }
            return melhor;
        }

        // a ação 122: as categorias por banca e os papéis por índice nos dois estilos (a correção K1: têm de ser iguais)
        static string CompararOsEstilos(IMundoDoJogo d, int a)
        {
            var comum = PlantaDoAcampamento.Da(d, d.Acampamentos[a], EstiloDoAcampamento.Comum);
            var cidadela = PlantaDoAcampamento.Da(d, d.Acampamentos[a], EstiloDoAcampamento.Cidadela);
            var sb = new StringBuilder();
            bool iguais = comum.Bancas.Count == cidadela.Bancas.Count && comum.Pessoas == cidadela.Pessoas && comum.Guardas.Count == cidadela.Guardas.Count;
            sb.Append("as categorias por banca: ");
            for (int b = 0; b < Mathf.Max(comum.Bancas.Count, cidadela.Bancas.Count); b++)
            {
                string c1 = b < comum.Bancas.Count ? comum.Bancas[b].categoria.ToString() : "-";
                string c2 = b < cidadela.Bancas.Count ? cidadela.Bancas[b].categoria.ToString() : "-";
                if (c1 != c2) iguais = false;
                sb.Append(b).Append('=').Append(c1 == c2 ? c1 : $"{c1}/{c2}").Append(' ');
            }
            sb.Append("; os papéis por índice: ");
            for (int i = 0; i < Mathf.Max(comum.Pessoas, cidadela.Pessoas); i++)
            {
                string p1 = i < comum.Pessoas ? comum.PapelDe(i).ToString() : "-";
                string p2 = i < cidadela.Pessoas ? cidadela.PapelDe(i).ToString() : "-";
                if (p1 != p2) iguais = false;
                sb.Append(i).Append('=').Append(p1 == p2 ? p1.Substring(0, 1) : $"{p1}/{p2}").Append(' ');
            }
            string texto = $"[Cidadela] {d.Acampamentos[a].Nome}: {(iguais ? "iguais" : "DIFERENTES")} nos dois estilos ({comum.Pessoas} pessoas; {sb.ToString().TrimEnd()}).";
            Debug.Log(texto);
            if (cidadela.Cidadela != null)
                Debug.Log($"[Cidadela] {d.Acampamentos[a].Nome}: {cidadela.Cidadela.Barracos.Count} barracos, {cidadela.Cidadela.Lojinhas} lojinhas, "
                    + $"{cidadela.Cidadela.Pontos.Count} pontos, {cidadela.Cidadela.Camas.Count} lugares de dormir, {cidadela.Cidadela.Barris.Count} barris.");
            return iguais ? "As categorias e os papéis iguais nos dois estilos (o log)." : "DIFERENTES nos dois estilos (o log).";
        }

        // a ação 125: a semente e o nome de cada posto da base mais perto (o nome só de quem apareceu)
        static string AsCaras(AcampamentosDoMundo am, IMundoDoJogo d, Vector3 pe)
        {
            int a = BaseMaisPerto(am, d, pe, out _);
            var p = a >= 0 ? am.Planta(a) : null;
            var l = a >= 0 ? SobreviventesDoMundo.BaseAliadaDoAcampamento(a) : null;
            if (p == null || l == null) return "Nenhuma base aliada no mundo.";
            int semente = PlantaDaCidadela.SementeDoNome(l.Nome);
            var g = am.Grupo(a);
            var sb = new StringBuilder();
            int vistos = 0;
            for (int i = 0; i < p.Pessoas; i++)
            {
                Sobrevivente vivo = null;
                if (g != null)
                    foreach (var s in g.membros)
                        if (s != null && s.Identidade.Value.indice == i) { vivo = s; break; }
                int esperada = unchecked(semente * 7919 + i);
                sb.Append($" {i} {p.PapelDe(i)} {esperada}");
                if (vivo != null)
                {
                    vistos++;
                    sb.Append($" = {vivo.Nome}{(vivo.Identidade.Value.semente != esperada ? " (OUTRA SEMENTE!)" : "")}");
                }
                sb.Append(';');
            }
            Debug.Log($"[Cidadela] As caras do {p.Lugar.Nome} ({vistos} de {p.Pessoas} à vista):{sb}");
            return $"As caras do {p.Lugar.Nome} no log ({vistos} de {p.Pessoas} à vista).";
        }

        // a ação 126: depois de uns segundos (eles decidem de novo pela hora), quem está em qual ponto
        static IEnumerator QuemEstaOnde(AcampamentosDoMundo am, int a, float hora, float espera)
        {
            yield return new WaitForSeconds(espera);
            if (am == null || a < 0) yield break;
            var g = am.Grupo(a);
            var p = am.Planta(a);
            if (g == null || p == null)
            {
                Debug.Log($"[Cidadela] {hora:00.0} h: ninguém à vista na base (chegue perto e repita).");
                yield break;
            }
            var sb = new StringBuilder();
            foreach (var s in g.membros)
                if (s != null && !s.Morto) sb.Append("\n  ").Append(s.OndeNaCidadela());
            Debug.Log($"[Cidadela] {p.Lugar.Nome} às {hora:00.0} h ({g.membros.Count} pessoas):{sb}");
        }
    }
}
