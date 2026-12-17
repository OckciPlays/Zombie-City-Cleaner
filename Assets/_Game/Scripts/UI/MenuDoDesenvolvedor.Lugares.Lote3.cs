using System.Collections;
using System.Text;
using Unity.Netcode;
using UnityEngine;
using ZombieCityCleaner.Mundo;
using ZombieCityCleaner.Network;
using ZombieCityCleaner.Player;
using ZombieCityCleaner.Salvar;
using ZombieCityCleaner.Sobreviventes;

namespace ZombieCityCleaner.UI
{
    /// <summary>
    /// A aba "Lugares" do F1, o esqueleto do lote 3 (12/12/2026, a Parte C, lote 3: o F0, o projeto 5.7 e 19). O
    /// TesteDosLugaresRpc manda para cá as ações de 160 em diante; aqui ficam as do F0 (160 os lugares e os lotes do lote 3, 161
    /// ir ao ponto n da régua, 162 salvar e recarregar, 237 a memória simples) e as outras vão para o método parcial de cada
    /// módulo: 170–179 o F10a, 180–189 o F10b, 190–191 o F11a, 192–199 o F11b, 200–209 o F12, 210–219 o F13, 220–229 o F11c e
    /// 230–239 o R3 (a 237 do R3 substitui a do F0 na onda 2). Um método parcial só aceita uma implementação: um por módulo, e
    /// cada um responde só às suas ações (o aviso fica null nas outras). As linhas do resumo e os botões, idem.
    /// </summary>
    public partial class MenuDoDesenvolvedor
    {
        /// <summary>Do TesteDosLugaresRpc (no anfitrião), para as ações de 160 em diante.</summary>
        void AcaoDoLote3(byte acao, int n, JogadorRede quem, ref string aviso)
        {
            Debug.Log($"[F1 Lote 3] Ação {acao}: {NomeDaAcaoDoLote3(acao)}.");
            if (acao <= 169) AcaoDoF0(acao, n, ref aviso);
            else if (acao <= 179) AcaoDoF10a(acao, n, quem, ref aviso);
            else if (acao <= 189) AcaoDoF10b(acao, n, quem, ref aviso);
            else if (acao <= 191) AcaoDoF11a(acao, n, quem, ref aviso);
            else if (acao <= 199) AcaoDoF11b(acao, n, quem, ref aviso);
            else if (acao <= 209) AcaoDoF12(acao, n, quem, ref aviso);
            else if (acao <= 219) AcaoDoF13(acao, n, quem, ref aviso);
            else if (acao <= 229) AcaoDoF11c(acao, n, quem, ref aviso);
            else if (acao <= 239)
            {
                AcaoDoR3(acao, n, quem, ref aviso);
                if (aviso == null && acao == 237) aviso = MemoriaDoLote3();   // (a simples do F0, até o R3 entrar)
            }
            if (aviso == null) aviso = $"A ação {acao} ainda não existe (o módulo dela não entrou).";
        }

        /// <summary>O nome da ação (a tabela da seção 19), para o log "[F1 Lote 3] Ação A: nome."</summary>
        static string NomeDaAcaoDoLote3(byte acao) => acao switch
        {
            160 => "lugares do lote 3",
            161 => "ir ao ponto n",
            162 => "salvar e recarregar",
            170 => "ir ao portão do forte",
            171 => "conferir a cerca",
            172 => "de carro pelo portão",
            175 => "ir ao setor n",
            176 => "as caixas do forte",
            177 => "a sala trancada",
            180 => "limpar o setor n",
            181 => "reforço do setor n",
            182 => "sortear 20 caixotes de armas",
            185 => "soldados perto",
            186 => "soldado na frente",
            187 => "o chefe do heliponto",
            188 => "as vagas do setor n",
            190 => "ir à cidade",
            191 => "os lotes da cidade",
            192 => "os moradores",
            193 => "hora n",
            194 => "matar a casa n",
            195 => "matar os guardas",
            197 => "conquistar",
            198 => "desconquistar (teste)",
            200 => "luta agora",
            201 => "pular a fase",
            202 => "soltar a corrente",
            203 => "matar o chefe da arena",
            204 => "ir ao mirante",
            205 => "30 Ocos no fosso",
            206 => "ir ao fundo do fosso",
            210 => "ir à usina",
            211 => "ir ao salão",
            212 => "estado da usina n",
            213 => "galão",
            214 => "os zumbis da usina",
            215 => "limpar a usina",
            220 => "a feira",
            221 => "ir à feira",
            222 => "repor a feira",
            236 => "régua do lote 3",
            237 => "memória",
            238 => "ir ao ponto n da régua",
            _ => "sem nome na tabela",
        };

        // as ações de cada módulo (cada um no seu arquivo: MenuDoDesenvolvedor.Lugares.F10a.cs, .F10b.cs, .F11a.cs, .F11b.cs e,
        // na onda 2, .F12.cs, .F13.cs, .F11c.cs e .R3.cs); cada um deixa o aviso null nas ações que não são dele
        partial void AcaoDoF10a(byte acao, int n, JogadorRede quem, ref string aviso);   // 170–179
        partial void AcaoDoF10b(byte acao, int n, JogadorRede quem, ref string aviso);   // 180–189
        partial void AcaoDoF11a(byte acao, int n, JogadorRede quem, ref string aviso);   // 190, 191
        partial void AcaoDoF11b(byte acao, int n, JogadorRede quem, ref string aviso);   // 192–199
        partial void AcaoDoF12(byte acao, int n, JogadorRede quem, ref string aviso);    // 200–209 (onda 2)
        partial void AcaoDoF13(byte acao, int n, JogadorRede quem, ref string aviso);    // 210–219 (onda 2)
        partial void AcaoDoF11c(byte acao, int n, JogadorRede quem, ref string aviso);   // 220–229 (onda 2)
        partial void AcaoDoR3(byte acao, int n, JogadorRede quem, ref string aviso);     // 230–239 (onda 2)

        // ------------------------------------------------------------------ as ações do F0 (160–169)

        void AcaoDoF0(byte acao, int n, ref string aviso)
        {
            switch (acao)
            {
                case 160: aviso = LugaresDoLote3(); break;
                case 161: aviso = IrAoPontoDoLote3(n); break;
                case 162: aviso = SalvarERecarregar(); break;
            }
        }

        // 160: o registro (os 7, a ordem, as caixas, o centro da mãe) e os 8 lotes da cidade, no log; o resumo no aviso
        string LugaresDoLote3()
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            var sb = new StringBuilder();
            var lugares = chao.Lugares;
            int pedreira = -1, primeiro = -1, usina = -1, teste = -1, novos = 0;
            for (int i = 0; i < lugares.Count; i++)
            {
                var l = lugares[i];
                if (l.Nome == LugaresDaParteC.NomeDaPedreira) pedreira = i;
                else if (l.Nome == LugaresDaParteC.NomeDoTeste) teste = i;
                else if (l.Nome == LugaresDaParteC.NomeDaUsina) usina = i;
                if (l.Tipo != TipoDoLugarC.FortCrowley && l.Tipo != TipoDoLugarC.Usina) continue;
                if (primeiro < 0) primeiro = i;
                novos++;
                sb.Append($"\n  {i} {l.Nome} ({l.NomeNaTela}): {l.Tipo} {l.Numero}, o centro ({l.Centro.x:0.0}; {l.Centro.y:0.0}), a meia ({l.MeiaCaixa.x:0.0}; {l.MeiaCaixa.y:0.0}), "
                    + $"o giro {l.GiroDoPar:0.0}, o raio {l.Raio:0}, a unidade {l.Unidade}, {(l.Ativo ? "ativo" : "DESLIGADO")}, "
                    + $"{(l.SemPovoamento ? "sem povoamento" : "com povoamento")}{(l.SemFauna ? ", sem fauna" : "")}{(l.SemNascer ? $", sem nascer (+{l.FolgaDeNascer:0} m)" : "")}; "
                    + $"o estado {SobreviventesDoMundo.EstadoDe(i)} (o inicial {l.EstadoInicial})");
            }
            bool ordem = novos == 7 && pedreira >= 0 && primeiro == pedreira + 1 && usina == primeiro + 6 && teste == usina + 1;
            // os setores não se sobrepõem (as caixas sem giro)
            int sobrepostos = 0;
            for (int a = 1; a <= DesenhoDoLote3.QuantosSetores; a++)
                for (int b = a + 1; b <= DesenhoDoLote3.QuantosSetores; b++)
                {
                    var sa = DesenhoDoLote3.Setor(a);
                    var sb2 = DesenhoDoLote3.Setor(b);
                    if (Mathf.Abs(sa.Centro.x - sb2.Centro.x) < sa.Meia.x + sb2.Meia.x && Mathf.Abs(sa.Centro.y - sb2.Centro.y) < sa.Meia.y + sb2.Meia.y)
                    {
                        sobrepostos++;
                        sb.Append($"\n  OS SETORES {a} E {b} SE SOBREPÕEM");
                    }
                }
            DesenhoDoLote3.Mae(out var meio, out var meia);
            int dentro = 0;
            foreach (var v in DesenhoDoLote3.Vertices())
                if (Mathf.Abs(v.x - meio.x) <= meia.x && Mathf.Abs(v.y - meio.y) <= meia.y) dentro++;
            // os 8 lotes da cidade no TodosOsLotes
            int lotes = 0, primeiroLote = -1;
            for (int i = 0; i < chao.TodosOsLotes.Count; i++)
            {
                var l = chao.TodosOsLotes[i];
                if (!LotesDaCidadeDoCla.DaCidade(l)) continue;
                if (primeiroLote < 0) primeiroLote = i;
                lotes++;
            }
            bool lotesOk = LotesDaCidadeDoCla.Conferir(out string textoDosLotes);
            string cabeca = $"[Lote3] {novos} lugares: Fort Crowley 1…5, Fort Crowley, Usina ({(ordem ? "depois da Pedreira, antes do Teste" : "A ORDEM NÃO BATE")}); "
                + $"a mãe ({meio.x:0.0}; {meio.y:0.0}) ± ({meia.x:0.0}; {meia.y:0.0}), {dentro} de {DesenhoDoLote3.QuantosVertices} vértices dentro; "
                + $"{sobrepostos} par(es) de setores sobrepostos; a cerca: {DesenhoDoLote3.Pedacos().Count} pedaços, o contorno {DesenhoDoLote3.Contorno():0} m; "
                + $"{lotes} lotes da cidade do clã no TodosOsLotes (do índice {primeiroLote}; o asset tem {chao.LotesDoAsset}){(lotesOk ? "" : "; OS LOTES NÃO BATEM")}";
            Debug.Log(cabeca + sb + "\n" + textoDosLotes);
            return $"Lote 3: {novos} lugares ({(ordem ? "a ordem certa" : "A ORDEM NÃO BATE")}), {lotes} lotes da cidade{(lotesOk ? "" : " (NÃO BATEM)")}; "
                + $"a mãe ({meio.x:0}; {meio.y:0}) ± ({meia.x:0}; {meia.y:0}). O resto no log.";
        }

        // 161: os pontos da seção 14 (n = 1 o F1 … 9 o F9, 10 o P1; os da onda 2 ainda não existem)
        string IrAoPontoDoLote3(int n)
        {
            var chao = Lakewood != null ? Lakewood.ChaoNoMapa : null;
            if (chao == null) return "Sem o Lakewood nesta cena.";
            string aviso = null;
            var centro = DesenhoDoLote3.Centro;
            switch (n)
            {
                case 1:
                    return IrNoMapaDosLugares(DesenhoDoLote3.Portao, centro, ref aviso) ? "F1: o portão do Fort Crowley, olhando para dentro (parado 20 s, de dia e de noite)." : aviso;
                case 2:
                {
                    var s5 = DesenhoDoLote3.Setor(5).Centro;
                    return IrNoMapaDosLugares(s5, s5 + Vector2.up * 10f, ref aviso) ? "F2: o meio do S5 (parado 20 s; 40 Ocos pela ação 9)." : aviso;
                }
                case 3:
                    return IrNoMapaDosLugares(DesenhoDoLote3.Portao, DesenhoDoLote3.Setor(1).Centro, ref aviso)
                        ? "F3: no portão; agora a pé (6 m/s): o portão → S1 → S5 → S3 → a cerca norte (a outra diagonal, F3b: S2 → S5 → S4)." : aviso;
                case 4:
                    return "F4: a Crowley Road do sul até o portão, de carro (22 m/s): a ação 172 do F10a põe o carro.";
                case 5: case 6: case 7: case 8: case 9:
                {
                    var s = DesenhoDoLote3.Setor(n - 4);
                    return IrNoMapaDosLugares(s.Centro, centro + (s.Centro - centro) * 2f + Vector2.up, ref aviso)
                        ? $"F{n}: o centro do setor {s.Numero} ({s.Apelido}); parado 20 s, de noite." : aviso;
                }
                case 10:
                {
                    var p = LotesDaCidadeDoCla.NoMapa(LotesDaCidadeDoCla.MeioDaPraca);
                    var olhar = LotesDaCidadeDoCla.NoMapa(new Vector2(0f, -3f));
                    return IrNoMapaDosLugares(p, olhar, ref aviso) ? "P1: a praça da cidade do clã, olhando a rua (parado 20 s, com as casas cheias: a ação 192)." : aviso;
                }
                case 11: case 12: case 13:
                    // (16/12/2026, o conserto do Play, D6 da arena) os pontos P2, U1 e U2 (a arena e a usina): o mesmo da ação 238 do R3
                    return IrAoPontoDaRegua3(n);
                default:
                    return "n: 1 F1 (o portão), 2 F2 (o S5), 3 F3 (as diagonais), 4 F4 (de carro), 5–9 F5–F9 (os setores 1–5), 10 P1 (a praça); 11–13 a onda 2.";
            }
        }

        // 162: salva, sai da partida e entra de novo no mesmo mundo (só o jogador do anfitrião; o personagem escolhido fica)
        string SalvarERecarregar()
        {
            if (!IsOwner) return "Salvar e recarregar só vale para o jogador do anfitrião.";
            var s = Salvamento.Instancia;
            var mundo = Salvamento.Atual;
            var sessao = SessaoOnline.Instancia;
            if (s == null || mundo == null || sessao == null) return "Sem o salvamento ou sem um mundo salvo nesta partida.";
            if (!mundo.lakewood) return "Só no Lakewood.";
            if (string.IsNullOrEmpty(mundo.id)) return "O mundo desta partida não tem id.";
            // (a cópia em memória: o lote 3 passa pelo JsonUtility e volta igual?)
            string eco = "";
            try
            {
                var m = new MundoSalvo();
                SobreviventesDoMundo.Instancia?.CopiarAParteC(m);
                var volta = JsonUtility.FromJson<MundoSalvo>(JsonUtility.ToJson(m));
                bool igual = volta.lote3 != null && JsonUtility.ToJson(volta.lote3) == JsonUtility.ToJson(m.lote3);
                eco = $" O lote 3 no JSON: {(igual ? "volta igual" : "NÃO VOLTA IGUAL")} ({JsonUtility.ToJson(m.lote3)}).";
                Debug.Log("[Lote3] F1 162:" + eco);
            }
            catch (System.Exception e) { Debug.LogException(e); }
            if (!s.Salvar("o F1, salvar e recarregar")) return "O mundo não salvou agora (o Dia 0, a fuga ou o mundo ainda não pronto)." + eco;
            if (!RecarregarDoF1.Comecar(mundo.id, sessao.Local)) return "Já está recarregando." + eco;
            return "Salvo: saindo e entrando de novo no mesmo mundo." + eco;
        }

        // 237 (a simples, até o R3): a memória desta máquina
        static string MemoriaDoLote3()
        {
            const float MB = 1024f * 1024f;
            long total = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            long reservada = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong();
            long mono = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
            long gc = System.GC.GetTotalMemory(false);
            var texturas = Resources.FindObjectsOfTypeAll<Texture>();
            long emTexturas = 0;
            foreach (var t in texturas) emTexturas += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
            var malhas = Resources.FindObjectsOfTypeAll<Mesh>();
            long emMalhas = 0;
            foreach (var m in malhas) emMalhas += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);
            string texto = $"[Lote3] memória: total {total / MB:0} MB (reservada {reservada / MB:0}), mono {mono / MB:0} MB (GC {gc / MB:0}), "
                + $"texturas {texturas.Length} ({emTexturas / MB:0} MB), malhas {malhas.Length} ({emMalhas / MB:0} MB)";
            Debug.Log(texto);
            return texto.Substring("[Lote3] ".Length) + ".";
        }

        // ------------------------------------------------------------------ o painel (o PainelDosLugares chama)

        /// <summary>As linhas do lote 3 no resumo do painel: a do F0 (a rede do lote 3) e a de cada módulo.</summary>
        void LinhasDoLote3(StringBuilder sb)
        {
            var sdm = SobreviventesDoMundo.Instancia;
            if (sdm != null) sb.Append(sdm.ResumoDoLote3()).Append('\n');
            LinhasDoF10a(sb);
            LinhasDoF10b(sb);
            LinhasDoF11a(sb);
            LinhasDoF11b(sb);
            LinhasDoF12(sb);
            LinhasDoF13(sb);
            LinhasDoF11c(sb);
            LinhasDoR3(sb);
        }

        partial void LinhasDoF10a(StringBuilder sb);
        partial void LinhasDoF10b(StringBuilder sb);
        partial void LinhasDoF11a(StringBuilder sb);
        partial void LinhasDoF11b(StringBuilder sb);
        partial void LinhasDoF12(StringBuilder sb);
        partial void LinhasDoF13(StringBuilder sb);
        partial void LinhasDoF11c(StringBuilder sb);
        partial void LinhasDoR3(StringBuilder sb);

        /// <summary>Os botões do lote 3, abaixo dos do lote 2: o título, os do F0 e a seção de cada módulo.</summary>
        void SecaoDoLote3(float u, float x, float w, ref float y)
        {
            GUI.Label(new Rect(x, y, w, 20 * u), "Lote 3 (ações 160–239)", _texto);
            y += 22 * u;
            float meio = (w - 6 * u) / 2f, x2 = x + meio + 6 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Lugares do lote 3 (160)", _botao)) TesteDosLugaresRpc(160, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Ir ao ponto n (161)", _botao)) TesteDosLugaresRpc(161, NDosLugares);
            y += 30 * u;
            if (GUI.Button(new Rect(x, y, meio, 26 * u), "Salvar e recarregar (162)", _botao)) TesteDosLugaresRpc(162, 0);
            if (GUI.Button(new Rect(x2, y, meio, 26 * u), "Memória (237)", _botao)) TesteDosLugaresRpc(237, 0);
            y += 34 * u;
            SecaoDoF10a(u, x, w, ref y);
            SecaoDoF10b(u, x, w, ref y);
            SecaoDoF11a(u, x, w, ref y);
            SecaoDoF11b(u, x, w, ref y);
            SecaoDoF12(u, x, w, ref y);
            SecaoDoF13(u, x, w, ref y);
            SecaoDoF11c(u, x, w, ref y);
            SecaoDoR3(u, x, w, ref y);
        }

        partial void SecaoDoF10a(float u, float x, float w, ref float y);
        partial void SecaoDoF10b(float u, float x, float w, ref float y);
        partial void SecaoDoF11a(float u, float x, float w, ref float y);
        partial void SecaoDoF11b(float u, float x, float w, ref float y);
        partial void SecaoDoF12(float u, float x, float w, ref float y);
        partial void SecaoDoF13(float u, float x, float w, ref float y);
        partial void SecaoDoF11c(float u, float x, float w, ref float y);
        partial void SecaoDoR3(float u, float x, float w, ref float y);
    }

    /// <summary>
    /// (12/12/2026, a Parte C, lote 3: o F0, a ação 162) Sai da partida e entra de novo no mesmo mundo salvo, como o "Continuar"
    /// do menu (o MenuOnline.JogarNoMundo): espera o pedido de salvar chegar a todos (0,6 s, o mesmo do Salvamento.SairDepois),
    /// sai, espera a rede fechar e hospeda de novo (local ou pela sessão, como antes) com o MundoSalvo lido do disco. Um objeto
    /// solto (fora da rede, DontDestroyOnLoad) que se apaga no fim. O personagem escolhido continua o mesmo.
    /// </summary>
    sealed class RecarregarDoF1 : MonoBehaviour
    {
        static RecarregarDoF1 _atual;
        string _id;
        bool _local;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ZerarAoComecar() => _atual = null;

        /// <summary>Começa (falso se já há um recarregando).</summary>
        public static bool Comecar(string id, bool local)
        {
            if (_atual != null) return false;
            var go = new GameObject("Recarregar (F1, ação 162)");
            DontDestroyOnLoad(go);
            _atual = go.AddComponent<RecarregarDoF1>();
            _atual._id = id;
            _atual._local = local;
            _atual.StartCoroutine(_atual.Rodar());
            return true;
        }

        IEnumerator Rodar()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            var sessao = SessaoOnline.Instancia;
            if (sessao == null)
            {
                Acabar("sem a SessaoOnline");
                yield break;
            }
            Debug.Log($"[Lote3] F1 162: saindo da partida (o mundo {_id}, {(_local ? "local" : "pela sessão")}).");
            sessao.Sair();
            float limite = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < limite)
            {
                var nm = NetworkManager.Singleton;
                if (sessao.Atual == SessaoOnline.Estado.Desconectado && (nm == null || (!nm.IsListening && !nm.ShutdownInProgress))) break;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1.5f);
            var m = MundoSalvo.Ler(_id);
            if (m == null)
            {
                Acabar($"o mundo {_id} não abriu do disco");
                yield break;
            }
            Salvamento.Atual = m;
            Debug.Log($"[Lote3] F1 162: entrando de novo no mundo {_id} (o lote 3 do save: {JsonUtility.ToJson(m.lote3)}).");
            if (_local) sessao.HospedarLocal();
            else sessao.Hospedar();
            Acabar(null);
        }

        void Acabar(string erro)
        {
            if (erro != null) Debug.LogWarning($"[Lote3] F1 162: parou ({erro}).");
            if (_atual == this) _atual = null;
            Destroy(gameObject);
        }
    }
}
