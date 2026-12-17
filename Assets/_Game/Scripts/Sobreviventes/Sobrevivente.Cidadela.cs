using UnityEngine;
using ZombieCityCleaner.World;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// A vida na cidadela (11/12/2026, a Parte C, lote 2: o D7a, as etapas 7 e 8; o projeto, 9.5), no anfitrião, pelos ganchos
    /// do D6a (Sobrevivente.Lento.cs: o EstaNaCidadela e o PensarNaCidadelaParcial, chamado no Pensar antes do FicarNoPosto):
    ///  - o <b>morador</b> escolhe um ponto livre da cidadela a cada 60 a 120 s (a roda da fogueira, a porta de um barraco, o
    ///    tanque, o canto da reza; <see cref="PlantaDaCidadela.Pontos"/>), anda até ele e fica na pose; de noite (22h às 6h),
    ///    dorme num barraco (o lugar de cada um sai do índice dele);
    ///  - os <b>serradores</b> (os moradores 0 e 1 da serraria, com o machado), de dia, ficam de pé na pilha de toras batendo
    ///    (o mesmo jeito do lenhador da mata, Sobrevivente.Mata.cs: só a cena, sem dano nem toras);
    ///  - o <b>comerciante</b>, no horário (7h às 19h), fica no balcão (o FicarNoPosto de hoje); fora dele, arruma a estante da
    ///    lojinha e, de noite, dorme;
    ///  - os <b>guardas</b> ficam nos postos (o FicarNoPosto de hoje: a passarela, o portão e os andaimes).
    /// Com o acampamento hostil, nada disso: o Pensar de hoje (o combate, o esconderijo).
    /// </summary>
    public partial class Sobrevivente
    {
        // o ponto de atividade da cidadela em que ele está (o índice em PlantaDaCidadela.Pontos; -1: nenhum) e a hora da troca
        int _pontoDaCidadela = -1;
        AtividadeDoNpc _poseDaCidadela;
        float _trocaNaCidadela;

        /// <summary>O comerciante fica no balcão das 7h às 19h; o dia dos pontos "de dia" e dos serradores é o mesmo.</summary>
        const float AbreAs = 7f, FechaAs = 19f;

        // em todas as máquinas (o AtividadeNoAnimador do D6a pergunta em todas): o acampamento só existe no anfitrião; no cliente,
        // ele sai do grupo da identidade (1000 + o índice, o mesmo da ChaveDoNpc)
        partial void EstaNaCidadela(ref bool sim)
        {
            int a = acampamento;
            if (a < 0)
            {
                int g = Identidade.Value.grupo;
                if (g >= AcampamentosDoMundo.GrupoBase && g < AcampamentosDoMundo.GrupoBase + 1000) a = g - AcampamentosDoMundo.GrupoBase;
            }
            sim = a >= 0 && AcampamentosDoMundo.EstiloDe(a) == EstiloDoAcampamento.Cidadela;
        }

        partial void PensarNaCidadelaParcial(float agora, ref bool feito)
        {
            var am = AcampamentosDoMundo.Instancia;
            if (am == null || acampamento < 0 || am.Hostil(acampamento)) return;
            var p = am.Planta(acampamento);
            var c = p != null ? p.Cidadela : null;
            if (c == null) return;
            int i = Identidade.Value.indice;
            var papel = p.PapelDe(i);
            if (papel == PapelDoSobrevivente.Guarda) return;   // (o posto de hoje)
            float hora = CicloDoDia.Hora;
            bool dormir = hora >= 22f || hora < 6f, dia = hora >= AbreAs && hora < FechaAs;
            if (papel == PapelDoSobrevivente.Comerciante)
            {
                if (dia)
                {
                    _pontoDaCidadela = -1;
                    return;   // (no balcão: o FicarNoPosto de hoje)
                }
                if (_mirando.Value) _mirando.Value = false;
                _pontoDaCidadela = -1;
                if (dormir) Dormir(p, c, i);
                else
                {
                    int k = i - p.PrimeiroComerciante;
                    if (k < 0 || k >= c.Estantes.Count) return;
                    FicarNoPostoDaBase(p.Mundo(c.Estantes[k].pos), p.GiroNoMundo(c.Estantes[k].giro), AtividadeDoNpc.Estante, 0.6f);
                }
                feito = true;
                return;
            }

            // o morador
            if (_mirando.Value) _mirando.Value = false;
            int m = i - p.PrimeiroMorador;
            if (dormir)
            {
                _pontoDaCidadela = -1;
                Dormir(p, c, i);
                feito = true;
                return;
            }
            if (dia && m >= 0 && m < c.Lenha.Count && Identidade.Value.branca == Loot.Item.Machado)
            {
                _pontoDaCidadela = -1;
                NaLenha(p, c.Lenha[m].pos, c.Lenha[m].pilha, agora);
                feito = true;
                return;
            }
            // o ponto de agora ainda vale? senão (ou na hora da troca), outro livre
            if (_pontoDaCidadela < 0 || _pontoDaCidadela >= c.Pontos.Count || agora >= _trocaNaCidadela || !PontoVale(c.Pontos[_pontoDaCidadela], dia))
            {
                _trocaNaCidadela = agora + Random.Range(RegrasDoLote2.PoseDe, RegrasDoLote2.PoseAte);
                _pontoDaCidadela = EscolherOPonto(c, dia);
                if (_pontoDaCidadela >= 0)
                {
                    var q = c.Pontos[_pontoDaCidadela];
                    _poseDaCidadela = q.outra != AtividadeDoNpc.Nada && Random.value < 0.5f ? q.outra : q.atividade;
                }
            }
            if (_pontoDaCidadela < 0) return;   // (nenhum livre: o posto de hoje, na roda)
            var ponto = c.Pontos[_pontoDaCidadela];
            FicarNoPostoDaBase(p.Mundo(ponto.pos), p.GiroNoMundo(ponto.giro), _poseDaCidadela, 0.6f);
            feito = true;
        }

        // o ponto vale agora (a lenha é só dos serradores; "de dia" e "de noite" pela hora)
        static bool PontoVale(in PlantaDaCidadela.PontoDeAtividade q, bool dia) => !q.lenha && (!q.deDia || dia) && (!q.deNoite || !dia);

        // um ponto livre (sem outro do grupo nele), sorteado entre os que valem agora; -1 sem nenhum
        int EscolherOPonto(PlantaDaCidadela c, bool dia)
        {
            int livres = 0, escolhido = -1;
            for (int k = 0; k < c.Pontos.Count; k++)
            {
                if (!PontoVale(c.Pontos[k], dia) || Ocupado(k)) continue;
                livres++;
                if (Random.Range(0, livres) == 0) escolhido = k;   // (um ao acaso, numa passada só)
            }
            return escolhido;
        }

        bool Ocupado(int k)
        {
            if (grupo == null) return false;
            foreach (var s in grupo.membros)
                if (s != null && s != this && !s.Morto && s._pontoDaCidadela == k) return true;
            return false;
        }

        // de noite, num barraco: o lugar de cada um sai do índice (2 por barraco fechado; os guardas não dormem)
        void Dormir(PlantaDoAcampamento p, PlantaDaCidadela c, int i)
        {
            if (c.Camas.Count == 0) return;
            int k = Mathf.Max(0, i - p.Guardas.Count) % c.Camas.Count;
            FicarNoPostoDaBase(p.Mundo(c.Camas[k].pos), p.GiroNoMundo(c.Camas[k].giro), AtividadeDoNpc.Dormindo, 0.6f);
        }

        // o serrador na pilha (o molde do lenhador da mata, Sobrevivente.Mata.cs): de pé, virado para a pilha, batendo com o machado
        void NaLenha(PlantaDoAcampamento p, Vector3 local, Vector3 pilha, float agora)
        {
            var pe = p.Mundo(local);
            var d = pe - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.8f * 0.8f)
            {
                Ir(pe, 1.3f, 0.3f);
                return;
            }
            Parar();
            var paraALenha = p.Mundo(pilha) - transform.position;
            paraALenha.y = 0f;
            var giro = paraALenha.sqrMagnitude > 0.01f ? Quaternion.LookRotation(paraALenha) : Quaternion.Euler(0f, giroDoPosto, 0f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, giro, 180f * Time.deltaTime);
            _querAtividade = AtividadeDoNpc.Nada;
            if (agora >= _proximoGolpeNaLenha)
            {
                _proximoGolpeNaLenha = agora + Random.Range(2f, 3f);
                GolpeRpc();
            }
        }

        /// <summary>(O F1, a ação 126) Onde ele está na cidadela: o ponto, a pose e o papel, numa linha.</summary>
        internal string OndeNaCidadela()
        {
            var am = AcampamentosDoMundo.Instancia;
            var p = am != null && acampamento >= 0 ? am.Planta(acampamento) : null;
            var c = p != null ? p.Cidadela : null;
            if (c == null) return $"{Nome}: fora da cidadela";
            string onde = _pontoDaCidadela >= 0 && _pontoDaCidadela < c.Pontos.Count ? $"o ponto {_pontoDaCidadela} ({c.Pontos[_pontoDaCidadela].atividade})"
                : "o posto";
            return $"{Nome} ({Identidade.Value.papel} {Identidade.Value.indice}): {onde}, pose {Atividade}";
        }
    }
}
