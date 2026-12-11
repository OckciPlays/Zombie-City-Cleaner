using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Player;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// O convite para o refúgio (10/12/2026, a Parte B do Docs/32: a etapa 6): a chance (igual no cliente e no anfitrião, para
    /// o texto de cada argumento), o presente, a tentativa no anfitrião (aceitou, espera vaga ou recusou), a partida, a morte no
    /// caminho e os ganchos do carro quebrado (a geração, quem saiu, quem segura o carro e o carro vazio). Os estáticos com o
    /// Instancia nulo devolvem 0 ou falso.
    /// </summary>
    public partial class RefugioDoMundo
    {
        /// <summary>F1: de 0 a 100, substitui a chance só no anfitrião (-1: a normal). O cliente continua mostrando a normal.</summary>
        public static int ChanceForcada = -1;

        // ------------------------------------------------------------------ a chance (em qualquer máquina)

        public static int Chance(IRecrutavel r, ArgumentoDoRecrutamento arg, int tentativas)
        {
            if (r == null) return 0;
            int c = r.Chave.origem == OrigemDoNpc.Carro ? 35 : 25;
            var p = r.Prefere;
            if (arg == p) c += 40;
            else if (arg == Oposto(p)) c -= 15;
            else c += 5;
            switch (arg)
            {
                case ArgumentoDoRecrutamento.Seguranca: c += Mathf.Min(15, 5 * Mathf.Max(0, ConstrucoesNoMundo.NivelDoRefugio() - 1)); break;
                case ArgumentoDoRecrutamento.Comida: c += (ComidaNoDeposito() >= 6 ? 10 : 0) + (ConstrucoesNoMundo.TemNoRefugio(Item.Horta) ? 5 : 0); break;
                case ArgumentoDoRecrutamento.Amizade: c += tentativas > 0 ? 10 : 0; break;
                case ArgumentoDoRecrutamento.Presente: c += 10; break;
            }
            return Mathf.Clamp(c, 5, 95);
        }

        static ArgumentoDoRecrutamento Oposto(ArgumentoDoRecrutamento a) => a switch
        {
            ArgumentoDoRecrutamento.Seguranca => ArgumentoDoRecrutamento.Amizade,
            ArgumentoDoRecrutamento.Amizade => ArgumentoDoRecrutamento.Seguranca,
            ArgumentoDoRecrutamento.Comida => ArgumentoDoRecrutamento.Presente,
            _ => ArgumentoDoRecrutamento.Comida,
        };

        internal static string NomeDoArgumento(ArgumentoDoRecrutamento a) => a switch
        {
            ArgumentoDoRecrutamento.Seguranca => "segurança",
            ArgumentoDoRecrutamento.Comida => "comida",
            ArgumentoDoRecrutamento.Amizade => "amizade",
            _ => "presente",
        };

        // ------------------------------------------------------------------ o presente

        // do mais barato para o mais caro (o antibiótico por último: é a única cura da infecção)
        static readonly (Item item, int qtd)[] Presentes =
            { (Item.Sopa, 2), (Item.Pilhas, 2), (Item.KitMedico, 1), (Item.Antibiotico, 1) };
        static readonly string[] _textosDosPresentes = new string[4];

        /// <summary>O primeiro presente que o inventário tem (do mais barato para o mais caro). Falso: nenhum.</summary>
        internal static bool AcharPresente(InventarioJogador inv, out Item item, out int qtd, out string texto)
        {
            item = Item.Nada;
            qtd = 0;
            texto = null;
            if (inv == null) return false;
            for (int k = 0; k < Presentes.Length; k++)
            {
                var (it, n) = Presentes[k];
                if (inv.Quantos(it) < n) continue;
                item = it;
                qtd = n;
                texto = _textosDosPresentes[k] ??= n == 1 ? "um " + Itens.Nome(it) : Itens.ComNumero(it, n);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ a tentativa (no anfitrião)

        static string Decimal1(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        /// <summary>
        /// No anfitrião (o ConviteRpc e o F1): o convite a quem está vivo no mundo, pelo argumento. Devolve a resposta de quem
        /// foi convidado (toda saída responde: o cliente nunca fica no "..."). O jogador e o inventário são de quem convida.
        /// </summary>
        internal string Convidar(Sobrevivente s, ArgumentoDoRecrutamento arg, JogadorRede jogador, InventarioJogador inv)
        {
            var lista = Candidatos;
            if (lista == null || s == null || !s.IsSpawned || s.Morto) return "...";
            var chave = s.Chave;
            if (chave.origem == OrigemDoNpc.Nenhuma) return "Não tenho mais nada para falar com você.";
            int k = IndiceDoCandidato(chave);
            var cand = k >= 0 ? lista[k] : new CandidatoNaRede { chave = chave, estado = (byte)EstadoDoCandidato.Livre };
            switch ((EstadoDoCandidato)cand.estado)
            {
                case EstadoDoCandidato.Saiu: return "Já estou indo para o refúgio.";
                case EstadoDoCandidato.Esperando: return "Já disse que vou assim que abrir vaga.";
                case EstadoDoCandidato.Perdido: return "Não tenho mais nada para falar com você.";
                case EstadoDoCandidato.Recusou when RegrasDaParteB.Hoje <= cand.dia: return "Já falei: hoje não. Pergunta amanhã.";
            }
            if (!s.PodeSerConvidado) return "Agora não.";
            if (ConstrucoesNoMundo.NivelDoRefugio() == 0)
            {
                // (sem gastar a tentativa; o aviso no HUD também sai daqui, para o caso do F1)
                inv?.AvisarDono("Monte o núcleo da base para ter um refúgio");
                return "Que refúgio? Primeiro arruma um lugar de verdade, com fogo, muro e cama.";
            }
            string presente = null;
            if (arg == ArgumentoDoRecrutamento.Presente)
            {
                // o anfitrião gasta antes do sorteio
                if (!AcharPresente(inv, out var item, out int qtd, out presente) || !inv.GastarItem(item, qtd)) return "Então fica para outra hora.";
            }
            bool forcada = ChanceForcada >= 0;
            int chance = forcada ? Mathf.Clamp(ChanceForcada, 0, 100) : Chance(s, arg, cand.tentativas);
            int sorteio = Random.Range(0, 100);
            bool sim = sorteio < chance;
            CopiarAIdentidade(ref cand, s);
            string nome = s.Nome;
            string comeco = $"[Recrutamento] {nome} ({Origem(chave)}): convite por {NomeDoArgumento(arg)}{(presente != null ? $" ({presente})" : "")}, "
                            + (forcada ? $"chance forçada {chance}% (F1)" : $"chance {chance}%") + $", sorteou {sorteio}: ";
            string resposta;
            bool saiu = false;
            if (sim && TemVaga)
            {
                FixarORefugio();
                cand.estado = (byte)EstadoDoCandidato.Saiu;
                float horas = HorasDeViagem(s.transform.position);
                if (!NovaFicha(cand, horas, s))
                {
                    cand.estado = (byte)EstadoDoCandidato.Perdido;
                    resposta = "Não tenho mais nada para falar com você.";
                    Debug.Log(comeco + "aceitou, mas a origem não vale mais: candidato perdido.");
                }
                else
                {
                    saiu = true;
                    resposta = "Tá bom. Eu vou. Me espera lá.";
                    Debug.Log(comeco + $"aceitou; chega em {Decimal1(horas)} h; vagas {Ocupadas}/{Vagas}.");
                    AvisarTodos(horas < 0.75f ? $"{nome} aceitou ir para o refúgio. Chega em menos de uma hora."
                                              : $"{nome} aceitou ir para o refúgio. Chega em umas {Mathf.RoundToInt(horas)} h.");
                }
            }
            else if (sim)
            {
                cand.estado = (byte)EstadoDoCandidato.Esperando;
                cand.desde = RegrasDaParteB.HorasAgora;
                resposta = "Seu refúgio está cheio, né? Quando abrir lugar, eu vou. Fico esperando aqui.";
                Debug.Log(comeco + $"aceitou, mas o refúgio está cheio ({Ocupadas}/{Vagas}): espera no lugar (até {RegrasDaParteB.DiasDeEspera} dias).");
            }
            else
            {
                cand.estado = (byte)EstadoDoCandidato.Recusou;
                cand.dia = RegrasDaParteB.Hoje;
                if (cand.tentativas < byte.MaxValue) cand.tentativas++;
                resposta = "Não sei... hoje não. Pergunta amanhã.";
                Debug.Log(comeco + $"recusou (tentativa {cand.tentativas}).");
            }
            // grava o candidato (o índice pode ter andado: procura de novo)
            k = IndiceDoCandidato(chave);
            if (k >= 0) lista[k] = cand;
            else lista.Add(cand);
            if (saiu)
            {
                // a partida e a origem marcada (o carro: o candidato Saiu basta, o Povoar pergunta)
                s.Falar(Frase.Partindo, true);
                s.ComecarAPartir(PontoDeSaida(s));
                if (chave.origem == OrigemDoNpc.Mata) AcampamentosDaMata.Instancia?.MarcarSaida(chave.lugar, chave.indice);
            }
            return resposta;
        }

        /// <summary>No anfitrião (o DesistirRpc): quem esperava vaga desiste (sai da lista). Devolve a resposta.</summary>
        internal string Desistir(ChaveDoNpc chave)
        {
            var lista = Candidatos;
            int k = IndiceDoCandidato(chave);
            if (lista == null || k < 0 || lista[k].estado != (byte)EstadoDoCandidato.Esperando) return "Tudo bem. Eu entendo.";
            var c = lista[k];
            lista.RemoveAt(k);
            // (a espera não marca a saída na mata; se marcou, desfaz)
            if (chave.origem == OrigemDoNpc.Mata && AcampamentosDaMata.Instancia != null
                && (AcampamentosDaMata.Instancia.Dados(chave.lugar).saidos & (1 << Mathf.Clamp(chave.indice, 0, 7))) != 0)
                AcampamentosDaMata.Instancia.LimparSaida(chave.lugar, chave.indice);
            Debug.Log($"[Recrutamento] {NomeDe(c)} ({Origem(chave)}): o convite foi desfeito (não espera mais a vaga).");
            return "Tudo bem. Eu entendo.";
        }

        /// <summary>
        /// No anfitrião (do Morrer, com o Partindo): quem morreu partindo nunca chega. O candidato vira Perdido, a ficha Indo
        /// dele sai e todos são avisados. A viagem no papel pode acabar antes de o corpo sumir (15 min do jogo são 15 s): a
        /// ficha que já chegou (NaBase) vira Morto, como a morte na base (a vaga abre). O recrutado dispensado ou saindo para
        /// coletar (a origem Nenhuma) não é daqui.
        /// </summary>
        public void AoMorrerNoCaminho(Sobrevivente s)
        {
            if (s == null || _s == null || !_s.IsServer) return;
            var chave = s.Chave;
            if (chave.origem == OrigemDoNpc.Nenhuma) return;
            var lista = Candidatos;
            int k = IndiceDoCandidato(chave);
            if (lista != null && k >= 0)
            {
                var c = lista[k];
                c.estado = (byte)EstadoDoCandidato.Perdido;
                lista[k] = c;
            }
            var fichas = Fichas;
            int id = 0;
            for (int i = 0; fichas != null && i < fichas.Count; i++)
            {
                var f = fichas[i];
                if (!f.chave.Equals(chave) || f.estado == (byte)EstadoDoRecrutado.Morto) continue;
                id = f.id;
                if (f.estado == (byte)EstadoDoRecrutado.Indo) fichas.RemoveAt(i);
                else
                {
                    f.estado = (byte)EstadoDoRecrutado.Morto;
                    fichas[i] = f;
                }
                break;
            }
            AvisarTodos($"{s.Nome} morreu a caminho do refúgio.");
            Debug.Log($"[Recrutamento] {s.Nome} morreu partindo; a ficha {id} saiu.");
        }

        // ------------------------------------------------------------------ os ganchos do carro quebrado (CarrosQuebradosDoMundo.cs)

        /// <summary>No anfitrião: a geração do carro q (0 até a primeira mudança de lugar). Entra na semente do Povoar.</summary>
        public static int Geracao(int q)
        {
            var r = Instancia;
            r?.AplicarOSavePendente();
            return r != null && q >= 0 && q < r.geracoesDosCarros.Count ? r.geracoesDosCarros[q] : 0;
        }

        /// <summary>
        /// No anfitrião (o Povoar do carro): a pessoa foi para o refúgio (o candidato Saiu, com a chave inteira). Quem só espera
        /// vaga nasce normal (o nome ficou do contrato: verdadeiro só com Saiu).
        /// </summary>
        public static bool SaiuOuEspera(OrigemDoNpc o, int lugar, int indice, int semente)
        {
            var r = Instancia;
            if (r == null || lugar < 0 || lugar > ushort.MaxValue || indice < 0 || indice > 255) return false;
            var chave = new ChaveDoNpc { origem = o, lugar = (ushort)lugar, indice = (byte)indice, semente = semente };
            r.AplicarOSavePendente();
            // (o save ainda não aplicado também conta: fora da rede ele fica guardado)
            if (r._doSave != null)
                foreach (var c in r._doSave.candidatos)
                    if (c.chave.Equals(chave)) return c.estado == (byte)EstadoDoCandidato.Saiu;
            return r.CandidatoDe(chave, out var cand) && cand.estado == (byte)EstadoDoCandidato.Saiu;
        }

        /// <summary>
        /// No anfitrião (o MudarOsResolvidos): o carro q não muda de lugar agora. Segura quem espera vaga (a espera tem prazo de
        /// 5 dias) e quem recusou ontem ou hoje (a recusa adia a mudança até o fim do dia seguinte). O Perdido e o carro Hostis
        /// ou Mortos não seguram nada.
        /// </summary>
        public static bool SeguraOCarro(int q)
        {
            var r = Instancia;
            r?.AplicarOSavePendente();
            var lista = r != null ? r.Candidatos : null;
            if (lista == null || q < 0) return false;
            var carros = CarrosQuebradosDoMundo.Instancia;
            if (carros != null)
            {
                var e = carros.Estado(q);
                if (e == EstadoDoCarroQuebrado.Hostis || e == EstadoDoCarroQuebrado.Mortos) return false;
            }
            int hoje = RegrasDaParteB.Hoje;
            for (int k = 0; k < lista.Count; k++)
            {
                var c = lista[k];
                if (c.chave.origem != OrigemDoNpc.Carro || c.chave.lugar != q) continue;
                if (c.estado == (byte)EstadoDoCandidato.Esperando) return true;
                if (c.estado == (byte)EstadoDoCandidato.Recusou && hoje <= c.dia + 1) return true;
            }
            return false;
        }

        /// <summary>
        /// No anfitrião (o MudarDeLugar): o carro q foi para outra vaga. A geração sobe sempre (os do lugar novo são outras
        /// pessoas) e os candidatos dele saem; os que esperam vaga só saem forçando (o F1).
        /// </summary>
        public static void EsquecerOCarro(int q, bool forcar)
        {
            var r = Instancia;
            if (r == null || q < 0) return;
            r.AplicarOSavePendente();   // (senão o save, aplicado depois, desfaria a geração e traria de volta os candidatos)
            while (r.geracoesDosCarros.Count <= q) r.geracoesDosCarros.Add(0);
            r.geracoesDosCarros[q]++;
            var lista = r.Candidatos;
            int tirados = 0, esperando = 0;
            for (int k = lista != null ? lista.Count - 1 : -1; k >= 0; k--)
            {
                var c = lista[k];
                if (c.chave.origem != OrigemDoNpc.Carro || c.chave.lugar != q) continue;
                if (c.estado == (byte)EstadoDoCandidato.Esperando)
                {
                    if (!forcar)
                    {
                        esperando++;
                        continue;
                    }
                    Debug.Log($"[Recrutamento] {NomeDe(c)} ({Origem(c.chave)}) esperava a vaga, mas o carro mudou de lugar à força (F1): o convite foi esquecido.");
                }
                lista.RemoveAt(k);
                tirados++;
            }
            Debug.Log($"[Recrutamento] O carro {q} mudou de lugar: geração {r.geracoesDosCarros[q]}; {tirados} candidatos esquecidos"
                      + (esperando > 0 ? $" ({esperando} esperando a vaga continuam)." : "."));
        }

        /// <summary>
        /// Em qualquer máquina (o Ocupado do carro): os dois do carro q já não estão lá, cada um morto (o bit) ou com o
        /// candidato Saiu. O carro deixa de ser "deles".
        /// </summary>
        public static bool CarroVazio(int q, byte mortos)
        {
            var r = Instancia;
            var lista = r != null ? r.Candidatos : null;
            if (lista == null || q < 0) return false;
            bool zero = (mortos & 1) != 0, um = (mortos & 2) != 0;
            for (int k = 0; k < lista.Count && !(zero && um); k++)
            {
                var c = lista[k];
                if (c.chave.origem != OrigemDoNpc.Carro || c.chave.lugar != q || c.estado != (byte)EstadoDoCandidato.Saiu) continue;
                if (c.chave.indice == 0) zero = true;
                else if (c.chave.indice == 1) um = true;
            }
            return zero && um;
        }
    }
}
