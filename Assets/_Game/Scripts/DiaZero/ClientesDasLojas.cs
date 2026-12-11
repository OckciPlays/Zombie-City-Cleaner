using System.Collections.Generic;
using UnityEngine;
using ZombieCityCleaner.Loot;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.DiaZero
{
    /// <summary>
    /// A gente nas lojas da Woodcreek no Dia 0 (02/12/2026, a etapa 2 do Docs/27-O-D0-Cheio-e-o-Drey-Rey.md; o Pedro: "Seria
    /// interessante ter mais NPCs na cidade também, npcs entrando nas lojas, fazendo compras, na lanchonete por exemplo").
    /// Quando a obra de uma loja entra (perto de alguém: <see cref="WoodcreekDoDiaZero.AbrirALoja"/>), ganha os clientes dela,
    /// filhos da obra (saem com ela). Como os outros NPCs do Dia 0, cada um está onde o relógio da partida diz (igual em todas
    /// as máquinas, nada pela rede: <see cref="NpcDoDiaZero"/>, com as <see cref="LugarDeNpc.paradas"/>):
    ///  - <b>quem compra</b> (<see cref="Rotina.Cliente"/>): vem pela calçada, entra pela porta, para em duas ou três
    ///    prateleiras (a mão na altura da fileira: o "Estante_*" do controlador dos moradores), para no caixa, sai com a
    ///    sacola na mão e segue pela calçada até o outro lado; volta depois, como outra pessoa;
    ///  - nas lojas só de vitrine, quem olha: para nos móveis do showroom (ou nas prateleiras dos brinquedos) e sai sem sacola;
    ///  - <b>na lanchonete</b>, quem come (<see cref="Rotina.Comendo"/>): sentado nas cadeiras e nos bancos das mesas, com o
    ///    hambúrguer e o refrigerante na mesa, e um que compra no balcão.
    /// Na noite do colapso (<see cref="WoodcreekDoDiaZero.VirarAFuga"/>), todos saem (<see cref="TirarTodos"/>).
    /// </summary>
    public static class ClientesDasLojas
    {
        static readonly List<GameObject> _vivos = new List<GameObject>();
        static readonly string[] Tipos = { "Civil", "Estudante", "Idoso", "Civil", "Trabalhador", "Civil", "Estudante" };

        /// <summary>Quantos clientes estão na cena (o teste).</summary>
        public static int Quantos
        {
            get
            {
                _vivos.RemoveAll(g => g == null);
                return _vivos.Count;
            }
        }

        public static void TirarTodos()
        {
            foreach (var g in _vivos) if (g != null) Object.Destroy(g);
            _vivos.Clear();
        }

        /// <summary>Os clientes da loja (em cada máquina, quando a obra dela entra).</summary>
        public static void Por(RuaDoDiaZero rua, LojaDoDiaZero loja, int semente)
        {
            var npcs = rua != null ? rua.GetComponent<NpcsDoDiaZero>() : null;
            if (npcs == null || npcs.npc == null || loja == null) return;
            var rnd = new System.Random(semente * 7 + 3);
            if (loja.Tipo == LojaDoDia.Lanchonete)
            {
                Comendo(rua, npcs, loja, rnd);
                if (loja.PontosDeCompra.Count > 0) Cliente(rua, npcs, loja, rnd, 1, true);
                return;
            }
            if (loja.Tipo == LojaDoDia.Moveis)
            {
                for (int k = 0; k < 2; k++) Olhando(rua, npcs, loja, rnd, loja.PontosDeOlhar);
                return;
            }
            if (loja.Tipo == LojaDoDia.Brinquedos)
            {
                Cliente(rua, npcs, loja, rnd, 3, false);
                return;
            }
            int quantos = loja.Tipo == LojaDoDia.Mercado ? 3 : loja.Tipo == LojaDoDia.Posto ? 1 : 2;
            for (int k = 0; k < quantos; k++) Cliente(rua, npcs, loja, rnd, 2 + rnd.Next(2), true);
        }

        // quem compra: a calçada, a porta, as prateleiras, o caixa (com a sacola dali em diante), a porta e a outra calçada
        static void Cliente(RuaDoDiaZero rua, NpcsDoDiaZero npcs, LojaDoDiaZero loja, System.Random rnd, int paradas, bool paga)
        {
            if (loja.PontosDeCompra.Count == 0) return;
            var caminho = new List<Vector3>();
            var tempos = new List<float>();
            var acoes = new List<string>();
            var olhares = new List<Vector3>();
            void Ponto(Vector3 p, float parado = 0f, string acao = null, Vector3 olhar = default)
            {
                caminho.Add(p);
                tempos.Add(parado);
                acoes.Add(acao);
                olhares.Add(olhar);
            }
            bool daEsquerda = rnd.NextDouble() < 0.5;
            Ponto(daEsquerda ? loja.CalcadaEsquerda : loja.CalcadaDireita);
            Ponto(loja.PortaFora);
            Ponto(loja.PortaDentro);
            // as prateleiras: sorteadas, sem repetir o mesmo lugar
            var usados = new HashSet<int>();
            for (int k = 0; k < paradas && usados.Count < loja.PontosDeCompra.Count; k++)
            {
                int i = rnd.Next(loja.PontosDeCompra.Count);
                for (int t = 0; t < 8 && usados.Contains(i); t++) i = rnd.Next(loja.PontosDeCompra.Count);
                if (!usados.Add(i)) continue;
                var (pe, giro, altura) = loja.PontosDeCompra[i];
                Ponto(pe, 3.5f + (float)rnd.NextDouble() * 3f, AcaoDaEstante(altura), Quaternion.Euler(0f, giro, 0f) * Vector3.forward);
            }
            int sacola = -1;
            if (paga && loja.PontosDoCaixa.Count > 0)
            {
                var (pe, giro) = loja.PontosDoCaixa[rnd.Next(loja.PontosDoCaixa.Count)];
                Ponto(pe, 5f + (float)rnd.NextDouble() * 3f, "Parado", Quaternion.Euler(0f, giro, 0f) * Vector3.forward);
                sacola = caminho.Count - 1;
            }
            Ponto(loja.PortaDentro);
            Ponto(loja.PortaFora);
            Ponto(daEsquerda ? loja.CalcadaDireita : loja.CalcadaEsquerda, 6f + (float)rnd.NextDouble() * 10f);
            var l = new LugarDeNpc
            {
                rotina = Rotina.Cliente, ponto = caminho[0], tipo = Tipos[rnd.Next(Tipos.Length)], semente = rnd.Next(100000),
                caminho = caminho.ToArray(), paradas = tempos.ToArray(), acoes = acoes.ToArray(), olhares = olhares.ToArray(),
                sacolaDesde = sacola, loja = loja,
            };
            Novo(rua, npcs, loja, l);
        }

        // quem olha os móveis do showroom: para na frente de três, sem pagar
        static void Olhando(RuaDoDiaZero rua, NpcsDoDiaZero npcs, LojaDoDiaZero loja, System.Random rnd, List<(Vector3 pe, float giro)> pontos)
        {
            if (pontos.Count == 0) return;
            var caminho = new List<Vector3> { loja.CalcadaEsquerda, loja.PortaFora, loja.PortaDentro };
            var tempos = new List<float> { 0f, 0f, 0f };
            var acoes = new List<string> { null, null, null };
            var olhares = new List<Vector3> { default, default, default };
            var usados = new HashSet<int>();
            for (int k = 0; k < 3 && usados.Count < pontos.Count; k++)
            {
                int i = rnd.Next(pontos.Count);
                if (!usados.Add(i)) continue;
                caminho.Add(pontos[i].pe);
                tempos.Add(5f + (float)rnd.NextDouble() * 5f);
                acoes.Add("Parado");
                olhares.Add(Quaternion.Euler(0f, pontos[i].giro, 0f) * Vector3.forward);
            }
            caminho.Add(loja.PortaDentro); tempos.Add(0f); acoes.Add(null); olhares.Add(default);
            caminho.Add(loja.PortaFora); tempos.Add(0f); acoes.Add(null); olhares.Add(default);
            caminho.Add(loja.CalcadaDireita); tempos.Add(8f); acoes.Add(null); olhares.Add(default);
            var l = new LugarDeNpc
            {
                rotina = Rotina.Cliente, ponto = caminho[0], tipo = Tipos[rnd.Next(Tipos.Length)], semente = rnd.Next(100000),
                caminho = caminho.ToArray(), paradas = tempos.ToArray(), acoes = acoes.ToArray(), olhares = olhares.ToArray(),
                sacolaDesde = -1, loja = loja,
            };
            Novo(rua, npcs, loja, l);
        }

        // quem come na lanchonete: sentado (de 4 a 6 lugares, sorteados), com o lanche na mesa
        static void Comendo(RuaDoDiaZero rua, NpcsDoDiaZero npcs, LojaDoDiaZero loja, System.Random rnd)
        {
            var lugares = new List<int>();
            for (int i = 0; i < loja.Assentos.Count; i++) lugares.Add(i);
            for (int i = lugares.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (lugares[i], lugares[j]) = (lugares[j], lugares[i]);
            }
            int quantos = Mathf.Min(lugares.Count, 4 + rnd.Next(3));
            var itens = ItensNoMundo.Instancia;
            for (int k = 0; k < quantos; k++)
            {
                var (pe, giro, banco, mesa) = loja.Assentos[lugares[k]];
                var l = new LugarDeNpc
                {
                    rotina = Rotina.Comendo, ponto = pe, giro = giro, tipo = Tipos[rnd.Next(Tipos.Length)], semente = rnd.Next(100000),
                    pose = banco ? "Comer" : "Sentado_Cadeira", loja = loja,
                };
                Novo(rua, npcs, loja, l);
                // o lanche na mesa, na frente de quem come
                if (itens == null || mesa <= 0f) continue;
                var frente = Quaternion.Euler(0f, giro, 0f) * Vector3.forward;
                foreach (var (item, lado) in new[] { (Item.Hamburguer, -0.08f), (Item.RefrigeranteLata, 0.16f) })
                {
                    var malha = itens.MalhaDe(item);
                    if (malha == null) continue;
                    var go = new GameObject($"Na mesa: {Itens.Nome(item)}");
                    go.transform.SetParent(loja.transform, true);
                    var lugar = pe + frente * 0.62f + Quaternion.Euler(0f, giro + 90f, 0f) * Vector3.forward * lado;
                    lugar.y = pe.y + mesa + 0.005f - malha.bounds.min.y;
                    go.transform.SetPositionAndRotation(lugar, Quaternion.Euler(0f, giro + rnd.Next(360), 0f));
                    go.AddComponent<MeshFilter>().sharedMesh = malha;
                    go.AddComponent<MeshRenderer>().sharedMaterial = itens.MaterialDe(item);
                }
            }
        }

        static string AcaoDaEstante(float altura) => altura < 0.35f ? "Estante_Chao" : altura < 0.85f ? "Estante_Baixo" : altura < 1.45f ? "Estante_Meio" : "Estante_Alto";

        static void Novo(RuaDoDiaZero rua, NpcsDoDiaZero npcs, LojaDoDiaZero loja, LugarDeNpc l)
        {
            var go = Object.Instantiate(npcs.npc, l.ponto, Quaternion.Euler(0f, l.giro, 0f), loja.transform);
            go.name = l.rotina == Rotina.Comendo ? "Comendo na lanchonete" : $"Cliente: {loja.Nome}";
            var n = go.GetComponent<NpcDoDiaZero>();
            if (n == null) n = go.AddComponent<NpcDoDiaZero>();
            n.Iniciar(rua, l, -1, npcs.particulas);
            _vivos.Add(go);
        }
    }
}
