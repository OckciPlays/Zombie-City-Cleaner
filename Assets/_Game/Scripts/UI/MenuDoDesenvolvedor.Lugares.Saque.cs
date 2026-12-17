using System.Collections.Generic;
using System.Text;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// (11/12/2026, a Parte C do Docs/33, lote 1) A parte do C2b na aba "Lugares" do F1: a linha das caixas e as ações 16 (50
    /// sorteios da caixa de uma unidade, com o resumo por espécie no log) e 17 (um baú de teste à frente, sem obra, para abrir
    /// com o E). O n é a unidade (1010 a 1013; fora disso, a da fazenda).
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        /// <summary>A unidade do n (1010–1013); fora delas, a da fazenda.</summary>
        static int UnidadeDoN(int n) => n >= PontoDeMovel.Fazenda && n <= PontoDeMovel.Rival ? n : PontoDeMovel.Fazenda;

        partial void LinhasDosLugaresSaque(StringBuilder sb)
        {
            var s = SobreviventesDoMundo.Instancia;
            sb.Append("Caixas reviradas: ").Append(s != null ? s.QuantasCaixasReviradas : 0)
              .Append("; na cena: ").Append(CaixaNaMira.NaCena)
              .Append("; de teste: ").Append(CaixaNaMira.QuantasDeTeste).Append('\n');
        }

        partial void SecaoDosLugaresSaque(float u, float x, float w, ref float y)
        {
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            int unidade = UnidadeDoN(NDosLugares);
            if (GUI.Button(new Rect(x, y, meio, 26 * u), $"50 caixas ({unidade})", _botao)) TesteDosLugaresRpc(16, unidade);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), $"Baú de teste ({unidade})", _botao)) TesteDosLugaresRpc(17, unidade);
            y += 34 * u;
        }

        partial void AcaoDosLugaresSaque(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            if (acao == 16) aviso = SorteiosDaCaixa(UnidadeDoN(n));
            else if (acao == 17) aviso = BauDeTeste(UnidadeDoN(n), quem);
        }

        // ------------------------------------------------------------------ a ação 16

        /// <summary>
        /// 50 baús e 50 caixotes da unidade (as sementes fixas): quantos itens, as espécies que a caixa aceita, as raridades, a
        /// munição real (a fazenda não pode ter 9 mm, 5,56 nem 7,62), as armas reais e os cartuchos 12 (os baús da fazenda, ~15%).
        /// O resumo vai inteiro no log ("[Caixa] ...") e curto no aviso.
        /// </summary>
        static string SorteiosDaCaixa(int unidade)
        {
            const int Vezes = 50;
            var aceita = SaqueDoLugar.AceitaNaCaixa(unidade);
            if (aceita == EspecieDoSaque.Nenhuma) return $"A unidade {unidade} não tem a regra da caixa.";
            var lista = new List<ItemDoSaque>();
            var porEspecie = new SortedDictionary<string, int>();
            var porNome = new Dictionary<string, int>();
            var porRaridade = new int[5];
            int itensNosBaus = 0, itensNosCaixotes = 0, municaoReal = 0, armasReais = 0, bausComCartuchos = 0, caixotesComCartuchos = 0;
            var catalogo = new Dictionary<string, CatalogoDoSaque.Item>();
            foreach (var c in CatalogoDoSaque.Itens) if (!catalogo.ContainsKey(c.nome)) catalogo[c.nome] = c;
            for (int forma = 0; forma <= 1; forma++)
                for (int i = 0; i < Vezes; i++)
                {
                    lista.Clear();
                    SaqueDoLugar.SortearACaixa(unidade, (byte)forma, unchecked(i * 7919 + 1013 * (forma + 1) + unidade * 31), lista);
                    bool cartuchos = false;
                    foreach (var it in lista)
                    {
                        if (forma == 0) itensNosBaus++;
                        else itensNosCaixotes++;
                        porNome[it.nome] = porNome.TryGetValue(it.nome, out int k) ? k + 1 : 1;
                        porRaridade[(int)it.raridade]++;
                        if (it.nome == "Municao9mm" || it.nome == "Municao556" || it.nome == "Municao762") municaoReal++;
                        if (it.nome == "Municao12") cartuchos = true;
                        if (!catalogo.TryGetValue(it.nome, out var c)) continue;
                        if ((c.especie & (EspecieDoSaque.ArmaCurta | EspecieDoSaque.ArmaLonga)) != 0) armasReais++;
                        var e = c.especie & (aceita | EspecieDoSaque.Municao);
                        foreach (EspecieDoSaque f in System.Enum.GetValues(typeof(EspecieDoSaque)))
                            if (f != EspecieDoSaque.Nenhuma && (e & f) != 0) porEspecie[f.ToString()] = porEspecie.TryGetValue(f.ToString(), out int q) ? q + 1 : 1;
                    }
                    if (cartuchos)
                    {
                        if (forma == 0) bausComCartuchos++;
                        else caixotesComCartuchos++;
                    }
                }
            int total = itensNosBaus + itensNosCaixotes;
            var especies = new StringBuilder();
            foreach (var kv in porEspecie) especies.Append(especies.Length > 0 ? ", " : "").Append($"{kv.Key} {kv.Value} ({100f * kv.Value / Mathf.Max(1, total):0}%)");
            var nomes = new List<KeyValuePair<string, int>>(porNome);
            nomes.Sort((a, b) => b.Value.CompareTo(a.Value));
            var top = new StringBuilder();
            for (int i = 0; i < nomes.Count && i < 10; i++) top.Append(i > 0 ? ", " : "").Append($"{nomes[i].Key} {nomes[i].Value}");
            Debug.Log($"[Caixa] Os {Vezes} baús e {Vezes} caixotes da unidade {unidade} (aceita {aceita}): {itensNosBaus} itens nos baús ({itensNosBaus / (float)Vezes:0.0} por baú), "
                      + $"{itensNosCaixotes} nos caixotes ({itensNosCaixotes / (float)Vezes:0.0} por caixote).\n"
                      + $"Por espécie: {especies}.\n"
                      + $"Por raridade: normal {porRaridade[0]}, incomum {porRaridade[1]}, raro {porRaridade[2]}, épico {porRaridade[3]}, lendário {porRaridade[4]}.\n"
                      + $"9 mm/5,56/7,62: {municaoReal}; armas reais: {armasReais}; cartuchos 12: {bausComCartuchos} de {Vezes} baús ({100f * bausComCartuchos / Vezes:0}%), {caixotesComCartuchos} caixotes.\n"
                      + $"Os mais achados: {top}.");
            return $"{Vezes}+{Vezes} caixas da {unidade}: {total} itens ({itensNosBaus / (float)Vezes:0.0}/baú, {itensNosCaixotes / (float)Vezes:0.0}/caixote); "
                   + $"9 mm/5,56/7,62 {municaoReal}; armas {armasReais}; cartuchos 12 em {bausComCartuchos} baús ({100f * bausComCartuchos / Vezes:0}%) e {caixotesComCartuchos} caixotes; "
                   + $"espécies: {especies}.";
        }

        // ------------------------------------------------------------------ a ação 17

        /// <summary>Um baú de teste a 2,2 m à frente de quem pediu, no chão, virado para ele (só no anfitrião; fica até o fim do Play, também no Continuar: o C2.09).</summary>
        static string BauDeTeste(int unidade, JogadorRede quem)
        {
            if (quem == null) return "Sem o jogador.";
            var frente = quem.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 1e-4f) frente = Vector3.forward;
            frente.Normalize();
            var p = quem.transform.position + frente * 2.2f;
            // o chão embaixo (a colisão, fora os gatilhos; sem ela, o relevo)
            if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var chao, 4f, 1 << 0, QueryTriggerInteraction.Ignore)) p.y = chao.point.y;
            else if (Lakewood != null && Lakewood.ChaoNoMundo != null) p.y = Lakewood.ChaoNoMundo.Altura(p.x, p.z);
            float giro = Quaternion.LookRotation(-frente).eulerAngles.y;
            var c = CaixaNaMira.PorUmaDeTeste(p, giro, unidade);
            string revirada = SobreviventesDoMundo.CaixaRevirada(c.Chave) ? " (essa chave já foi revirada nesta partida)" : "";
            string parteB = RegrasDaParteB.Ligada ? "segure E para abrir" : "sem a Parte B ligada, o E não aparece";
            return $"Um baú de teste da unidade {unidade} a 2,2 m, a chave {c.Chave}{revirada}; {parteB}.";
        }
    }
}
