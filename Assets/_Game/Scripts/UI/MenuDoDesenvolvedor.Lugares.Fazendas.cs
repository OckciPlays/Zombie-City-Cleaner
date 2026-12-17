using System.Text;
using UnityEngine;
using ZombieCityCleaner.Documentos;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;
using ZombieCityCleaner.World;
using ZombieCityCleaner.Zombies;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C, lote 1: o C5) A parte do C5 na aba "Lugares" do F1 (a seção 17 do projeto): a linha "Fazenda
    /// aqui" e as ações 60 (vai à fazenda n, 9 = o sítio), 61 (lista as fazendas no log: "[Fazendas] Farm N: desenho,
    /// estado."), 62 (abre o bilhete mais perto: na máquina de quem apertou), 63 (o explorador descobre a próxima fazenda
    /// agora), 64 (onde está a perua) e 65 (os acampamentos da mata dentro de lugares: tem de dar 0). Os teleportes valem
    /// para o jogador do anfitrião.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        partial void LinhasDosLugaresFazendas(StringBuilder sb)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return;
            var aqui = OrigemDeLakewood.NoMapa(new Vector2(transform.position.x, transform.position.z));
            var l = chao.LugarEm(aqui.x, aqui.y);
            if (l != null && l.Tipo == TipoDoLugarC.Fazenda) sb.Append($"Fazenda aqui: {l.NomeNaTela}, {l.Desenho}, {l.EstadoDaFazenda}\n");
            else sb.Append("Fazenda aqui: nenhuma\n");
            int sabidas = SobreviventesDoMundo.FazendasSabidas(out int total);
            sb.Append($"Fazendas: {total} ativas, {sabidas} descobertas; bilhetes na cena: {ContarOsBilhetes()}\n");
        }

        static int ContarOsBilhetes()
        {
            int n = 0;
            foreach (var b in BilhetesDasFazendas.NaCena) if (b != null) n++;
            return n;
        }

        partial void SecaoDosLugaresFazendas(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int n = NDosLugares;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"Ir à fazenda {Mathf.Clamp(n, 1, 9)}", _botao)) TesteDosLugaresRpc(60, n);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Listar fazendas (log)", _botao)) TesteDosLugaresRpc(61, 0);
            y += 30 * u;
            // (o 62 abre aqui: a leitura é da tela de quem apertou)
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Ler o bilhete perto", _botao))
                Debug.Log($"[F1 Lugares] ação 62 (n 0): {LerOBilheteMaisPerto(transform.position)}");
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Explorador: a próxima", _botao)) TesteDosLugaresRpc(63, 0);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Onde está a perua", _botao)) TesteDosLugaresRpc(64, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Mata nos lugares", _botao)) TesteDosLugaresRpc(65, 0);
            y += 34 * u;
        }

        partial void AcaoDosLugaresFazendas(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            string meu;
            switch (acao)
            {
                case 60: meu = IrAFazendaDoC5(n); break;
                case 61: meu = ListarAsFazendas(); break;
                case 62: meu = IsOwner ? LerOBilheteMaisPerto(quem != null ? quem.transform.position : transform.position) : "A ação 62 abre na máquina de quem aperta (o botão do F1)."; break;
                case 63: meu = ExploradorDasFazendas(quem); break;
                case 64: meu = OndeEstaAPerua(); break;
                case 65: meu = MataNosLugares(); break;
                default: return;
            }
            aviso = string.IsNullOrEmpty(aviso) ? meu : $"{aviso}; {meu}";
        }

        // a Farm n do registro (9: o sítio da West Shore)
        static LugarDaParteC FazendaDoC5(ChaoDeLakewood chao, int n)
        {
            if (chao == null) return null;
            foreach (var l in chao.Lugares)
            {
                if (l.Tipo != TipoDoLugarC.Fazenda) continue;
                if (n == 9 ? l.Nome == LugaresDaParteC.NomeDoSitio : l.Numero == n) return l;
            }
            return null;
        }

        // o lote da casa do lugar (o primeiro que não é o celeiro)
        static LoteDoMapa CasaDoLugarC5(ChaoDeLakewood chao, LugarDaParteC l)
        {
            if (chao == null || l == null || l.Lotes == null) return null;
            foreach (int i in l.Lotes)
                if (i >= 0 && i < chao.TodosOsLotes.Count && chao.TodosOsLotes[i] != null && chao.TodosOsLotes[i].nome != "celeiro")
                    return chao.TodosOsLotes[i];
            return l.Lotes.Length > 0 && l.Lotes[0] >= 0 && l.Lotes[0] < chao.TodosOsLotes.Count ? chao.TodosOsLotes[l.Lotes[0]] : null;
        }

        // a ação 60: 3 m para dentro da frente do lote da casa, olhando para a casa
        string IrAFazendaDoC5(int n)
        {
            n = Mathf.Clamp(n, 1, 9);
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            var l = FazendaDoC5(chao, n);
            var lote = CasaDoLugarC5(chao, l);
            if (l == null || lote == null) return n == 9 ? "O sítio da West Shore não está no registro." : $"A Farm {n} não está no registro.";
            var ponto = lote.meio + lote.Frente * (lote.fundo * 0.5f - 3f);
            string aviso = null;
            if (!IrNoMapaDosLugares(ponto, lote.meio, ref aviso)) return aviso;
            return $"Na frente {(n == 9 ? "do sítio da West Shore" : "da " + l.NomeNaTela)} ({l.Desenho}, {l.EstadoDaFazenda}{(l.Ativo ? "" : ", desligada")}).";
        }

        // a ação 61: uma linha por fazenda no log
        string ListarAsFazendas()
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            var caixas = Object.FindObjectsByType<CaixaNaMira>(FindObjectsInactive.Exclude);
            var zm = ZombieManager.Instancia;
            var r = RefugioDoMundo.Instancia;
            var cadeia = BilhetesDasFazendas.Cadeia(chao);
            int n = 0;
            foreach (var l in chao.Lugares)
            {
                if (l.Tipo != TipoDoLugarC.Fazenda) continue;
                n++;
                int zumbis = 0;
                if (zm != null)
                    foreach (var z in zm.Ativos)
                        if (z != null && !z.Morto && z.DoLugar == l.Indice) zumbis++;
                int nCaixas = 0;
                foreach (var c in caixas)
                {
                    if (c == null) continue;
                    var p = c.transform.position;
                    if (CaixaNaMira.LugarDaCaixa(OrigemDeLakewood.NoMapa(new Vector2(p.x, p.z)), c.unidade) == l) nCaixas++;
                }
                string setor = chao.Mapa != null ? chao.Mapa.NomeDoSetorEm(l.Centro.x, l.Centro.y) : "?";
                string bilhete = cadeia.TryGetValue(l.Numero, out int alvo) ? $"; o bilhete aponta para {(alvo > 0 ? $"a Farm {alvo}" : "Fort Crowley")}" : "";
                string sabida = l.Numero > 0 ? (r != null && r.Sabe(SobreviventesDoMundo.ChaveDaFazenda(l)) ? "; descoberta" : "; não descoberta") : "";
                string nome = l.Numero > 0 ? $"Farm {l.Numero}" : l.Nome;
                Debug.Log($"[Fazendas] {nome}: {l.Desenho}, {l.EstadoDaFazenda}. {l.NomeNaTela}, setor {setor}, o lugar {SobreviventesDoMundo.EstadoDe(l.Indice)}"
                          + $"{(l.Ativo ? "" : " (desligado)")}, zumbis {zumbis}, caixas {nCaixas}{sabida}{bilhete}.");
            }
            return $"{n} fazendas no log ([Fazendas]).";
        }

        // a ação 62: o bilhete mais perto, aberto na tela desta máquina
        static string LerOBilheteMaisPerto(Vector3 aqui)
        {
            var b = BilhetesDasFazendas.MaisPerto(aqui, out float d);
            if (b == null || b.documento == null) return "Nenhum bilhete na cena (só fora do Antes, na Sullivan e nas fortificadas montadas).";
            LeituraDePapel.Abrir(b.documento, b.forma);
            return $"Aberto o \"{b.documento.id}\" ({b.documento.titulo}), a {d:0} m.";
        }

        // a ação 63: o passo 3b do explorador, agora (do núcleo do refúgio; sem ele, de onde o jogador está)
        static string ExploradorDasFazendas(JogadorRede quem)
        {
            var r = RefugioDoMundo.Instancia;
            if (r == null) return "Sem o RefugioDoMundo nesta cena.";
            Vector3 centro;
            if (ConstrucoesNoMundo.NucleoDoRefugio(out var nucleo)) centro = nucleo.pos;
            else if (r.temRefugio) centro = r.refugio;
            else if (quem != null) centro = quem.transform.position;
            else return "Sem o núcleo do refúgio e sem o jogador.";
            string texto = SobreviventesDoMundo.FazendaDoExplorador(r, centro, out bool marcou);
            if (texto == null) return "O explorador não tem fazenda nova: todas já são sabidas.";
            return $"O explorador descobriu: {texto}{(marcou ? " (com a marca no mapa)" : " (sem a marca nova)")}.";
        }

        // a ação 64: o lugar da perua (o qual 0) e o bit dela no save
        string OndeEstaAPerua()
        {
            var lw = Lakewood;
            if (lw == null) return "Sem o Lakewood nesta cena.";
            var lugares = lw.LugaresDosVeiculos;
            if (lugares != null)
                foreach (var v in lugares)
                {
                    if (v.qual != 0) continue;
                    bool nasceu = (lw.VeiculosDoMapaPostos & v.bit) != 0;
                    var m = OrigemDeLakewood.NoMapa(v.pos);
                    string setor = lw.ChaoNoMapa != null && lw.ChaoNoMapa.Mapa != null ? lw.ChaoNoMapa.Mapa.NomeDoSetorEm(m.x, m.z) : "?";
                    return $"A perua: {v.onde}, em ({m.x:0}; {m.z:0}), setor {setor}; o bit {v.bit} {(nasceu ? "ligado (já nasceu: é do save)" : "desligado (nasce quando alguém chegar a 150 m)")}.";
                }
            return "A perua não tem lugar (sem a Farm 2 e sem o sítio).";
        }

        // a ação 65
        static string MataNosLugares()
        {
            var a = AcampamentosDaMata.Instancia;
            if (a == null) return "Sem o AcampamentosDaMata nesta cena.";
            int n = a.DentroDosLugares(out string quais);
            return n == 0 ? $"Nenhum dos {a.Quantos} acampamentos da mata dentro de um lugar (a caixa + {AcampamentosDaMata.FolgaDosLugares:0} m)."
                          : $"{n} acampamento(s) da mata dentro de lugares: {quais}.";
        }
    }
}
