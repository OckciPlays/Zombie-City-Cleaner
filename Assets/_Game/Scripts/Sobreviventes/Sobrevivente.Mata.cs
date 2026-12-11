using UnityEngine;
using ZombieCityCleaner.Loot;

namespace ZombieCityCleaner.Sobreviventes
{
    /// <summary>
    /// Quem mora num acampamento da mata (10/12/2026, a Parte B do Docs/32: a etapa 5): o índice do acampamento, o posto e a
    /// pose de lá. No anfitrião, do Pensar (o despacho em Sobrevivente.Cabeca.cs, depois dos zumbis e do combate): vai ao
    /// posto e, lá, fica na pose dele (que troca entre as permitidas a cada 60 a 120 s). O lenhador (a pessoa 3 da Família e
    /// dos Caçadores, com o machado), de dia, fica de pé batendo na pilha de lenha: só a cena, sem dano nem toras.
    /// </summary>
    public partial class Sobrevivente
    {
        /// <summary>O acampamento da mata (no anfitrião; -1: não é da mata). Escrito antes do Spawn.</summary>
        internal int mata = -1;
        /// <summary>A pose do posto agora (no anfitrião).</summary>
        internal AtividadeDoNpc atividadeDoPosto;
        bool DaMata => mata >= 0;
        float _trocaDeAtividade, _proximoGolpeNaLenha;

        /// <summary>O lenhador: a pessoa 3 com o machado (pela identidade, igual em qualquer máquina).</summary>
        bool Lenhador => Identidade.Value.indice == 3 && Identidade.Value.branca == Item.Machado;

        // no anfitrião, do Pensar: ir ao posto; lá, a pose do posto
        void FicarNaMata(float agora)
        {
            if (_mirando.Value) _mirando.Value = false;
            var m = AcampamentosDaMata.Instancia;
            // o posto muda com a noite (quem dorme vai para a frente da barraca): o AcampamentosDaMata dá o de agora
            if (m != null && m.PostoDe(mata, Identidade.Value.indice, out var p, out float g))
            {
                posto = p;
                giroDoPosto = g;
            }
            var d = posto - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 0.8f * 0.8f)
            {
                Ir(posto, 1.3f, 0.3f);
                return;
            }
            Parar();
            bool noite = m != null ? m.NoiteNasPoses : RegrasDaParteB.Noite;
            if (Lenhador && !noite)
            {
                // de pé, virado para a lenha, o machado na mão
                var paraALenha = m != null ? m.LenhaDe(mata) - transform.position : Vector3.zero;
                paraALenha.y = 0f;
                var giro = paraALenha.sqrMagnitude > 0.01f ? Quaternion.LookRotation(paraALenha) : Quaternion.Euler(0f, giroDoPosto, 0f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, giro, 180f * Time.deltaTime);
                _querAtividade = AtividadeDoNpc.Nada;
                if (agora >= _proximoGolpeNaLenha)
                {
                    _proximoGolpeNaLenha = agora + Random.Range(2f, 3f);
                    GolpeRpc();
                }
                return;
            }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, giroDoPosto, 0f), 180f * Time.deltaTime);
            if (agora >= _trocaDeAtividade || m == null || !m.Permitida(mata, Identidade.Value.indice, atividadeDoPosto))
            {
                _trocaDeAtividade = agora + Random.Range(60f, 120f);
                if (m != null) atividadeDoPosto = m.AtividadeDe(mata, Identidade.Value.indice);
            }
            _querAtividade = atividadeDoPosto;
        }
    }
}
