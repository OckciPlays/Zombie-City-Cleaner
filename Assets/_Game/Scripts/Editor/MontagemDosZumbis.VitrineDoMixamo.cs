using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Zombies;
using Caminho = ZombieCityCleaner.Zombies.VitrineDoMixamo.Caminho;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// A cena das animações do Mixamo, o antes e o depois (26/11/2026, a pedido do Pedro: "Monte uma cena separada do jogo com
    /// essas novas animações, também comparadas com as antigas"): Scenes/Exemplos/AnimacoesDoMixamo.unity, com a
    /// <see cref="VitrineDoMixamo"/>. Os quadros, um ao lado do outro (40 m entre eles):
    /// <list type="bullet">
    /// <item>o jogador: o pulo da janela; andar de costas, de lado para os dois lados e correndo na diagonal; agachado de costas
    /// e de lado (o antes: o que a árvore da locomoção tocava, só pela velocidade);</item>
    /// <item>o Oco: o rastejar e a mordida no chão (os clipes gravados no esqueleto do Oco_Original, como no jogo);</item>
    /// <item>o Brutamonte: parado, andando, correndo e girando no lugar (os gravados no NovoBrutamonte);</item>
    /// <item>as que ainda não têm lugar no jogo: as mortes, o rifle, a proteção, o agachar e o escalar do jogador (no lugar:
    /// o andar do quadril foi tirado no Blender), e as dos Ocos e do Brutamonte (os clipes Humanoid do Mixamo, no avatar de
    /// cada um, subidos o quanto afundam no chão).</item>
    /// </list>
    /// Cada figura anda pelo caminho e na velocidade do jogo. Menu Zombie City Cleaner > Exemplos > Animações do Mixamo (antes
    /// e depois); refaz a cena.
    /// </summary>
    public static partial class MontagemDosZumbis
    {
        const string CenaDaVitrine = "Assets/_Game/Scenes/Exemplos/AnimacoesDoMixamo.unity";
        const string PastaDaVitrine = "Assets/_Game/Scenes/Exemplos/AnimacoesDoMixamo";
        const float EntreQuadros = 40f;

        [MenuItem("Zombie City Cleaner/Exemplos/Animações do Mixamo (antes e depois)")]
        public static void MontarAVitrineDoMixamo()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Saia do Play antes de montar a cena das animações do Mixamo.");
                return;
            }
            if (MontagemDoMixamoNoJogador.Clipe(MontagemDoMixamoNoJogador.ClipeDoPulo) == null)
            {
                Debug.LogError("[Mixamo] Faltam as animações do Mixamo no jogador (Jogador > Pôr as animações do Mixamo no jogador).");
                return;
            }
            Directory.CreateDirectory(PastaDaVitrine);
            Directory.CreateDirectory(PastaDaCenaDosEspeciais);
            // a cena nova ao lado da aberta (que fica como está, até com as mudanças não salvas): montada, salva e fechada
            var anterior = EditorSceneManager.GetActiveScene();
            var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SetActiveScene(cena);
            // a própria cena das animações aberta (de uma montagem anterior): sai sem salvar, para ser refeita
            for (int i = EditorSceneManager.sceneCount - 1; i >= 0; i--)
            {
                var aberta = EditorSceneManager.GetSceneAt(i);
                if (aberta == cena || aberta.path != CenaDaVitrine) continue;
                if (aberta == anterior) anterior = default;
                EditorSceneManager.CloseScene(aberta, true);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.58f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.38f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.14f);
            RenderSettings.fog = false;
            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.3f;
            sol.color = new Color(1f, 0.96f, 0.9f);
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
            var contra = new GameObject("Luz de trás").AddComponent<Light>();
            contra.type = LightType.Directional;
            contra.intensity = 0.45f;
            contra.color = new Color(0.75f, 0.82f, 1f);
            contra.shadows = LightShadows.None;
            contra.transform.rotation = Quaternion.Euler(25f, 150f, 0f);
            var camGo = new GameObject("Câmera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.13f, 0.14f, 0.15f);
            camGo.transform.SetPositionAndRotation(new Vector3(0f, 2.5f, -8f), Quaternion.Euler(12f, 0f, 0f));

            var chaoMat = MaterialDoChaoDosEspeciais();
            var paredeMat = MaterialDaParedeDaVitrine();
            var quadros = new List<VitrineDoMixamo.Quadro>();
            Transform raiz = null;
            Vector3 centro = Vector3.zero;

            VitrineDoMixamo.Quadro Quadro(string titulo, string explicacao, float distancia, float alturaDoFoco = 1f, float focoX = 0f)
            {
                centro = new Vector3(quadros.Count * EntreQuadros, 0f, 0f);
                raiz = new GameObject($"{quadros.Count + 1}. {titulo}").transform;
                raiz.position = centro;
                var chao = GameObject.CreatePrimitive(PrimitiveType.Plane);
                chao.name = "Chão";
                chao.transform.SetParent(raiz, false);
                chao.transform.localScale = new Vector3(3f, 1f, 3f);
                chao.GetComponent<MeshRenderer>().sharedMaterial = chaoMat;
                var foco = new GameObject("Foco").transform;
                foco.SetParent(raiz, false);
                foco.localPosition = new Vector3(focoX, alturaDoFoco, 0f);
                var q = new VitrineDoMixamo.Quadro { titulo = titulo, explicacao = explicacao, foco = foco, distancia = distancia, figuras = new VitrineDoMixamo.Figura[0] };
                quadros.Add(q);
                return q;
            }
            void Por(VitrineDoMixamo.Quadro q, VitrineDoMixamo.Figura f) => q.figuras = q.figuras.Append(f).ToArray();

            // uma figura que anda reto: começa a meia distância antes do lugar dela, para passar por ele
            // (as do jogador andando levam a camada dos braços, como no jogo: sem nada na mão, a guarda dos punhos; 26/11/2026, o
            // Pedro estranhou as mãos abertas, que são do clipe inteiro do Mixamo: no jogo, do peito para cima é o item na mão)
            var mascara = AssetDatabase.LoadAssetAtPath<AvatarMask>($"{MontagemDasArmas.ArtePersonagens}/Personagem_{Player.Personagens.Modelos[0]}_Tronco.mask");
            var guarda = DoJogador("Maos_Guarda");
            VitrineDoMixamo.Figura Reta(Animator an, string nome, float x, float yaw, Vector3 vel, float distancia, float ritmo, params AnimationClip[] clipes)
            {
                var giro = Quaternion.Euler(0f, yaw, 0f);
                Vector3 dir = giro * vel.normalized;
                an.transform.SetPositionAndRotation(centro + new Vector3(x, 0f, 0f) - dir * distancia / 2f, giro);
                var f = new VitrineDoMixamo.Figura { animador = an, nome = nome, clipes = clipes, ritmo = ritmo, caminho = Caminho.Reto, velocidade = vel, distancia = distancia };
                if (an.avatar != null && !an.avatar.isHuman && an.GetComponentsInChildren<Transform>().Any(t => t.name == "PrincipalBloco_Rig"))
                {
                    f.bracos = guarda;
                    f.mascaraDosBracos = mascara;
                }
                return f;
            }
            // com o rifle na mão (o modelo dele no corpo aparece, e os braços seguram)
            VitrineDoMixamo.Figura ComORifle(VitrineDoMixamo.Figura f)
            {
                foreach (var r in f.animador.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.name.StartsWith("P_Rifle")) r.enabled = true;
                f.bracos = DoJogador("Rifle_Segurar");
                return f;
            }
            VitrineDoMixamo.Figura Parada(Animator an, string nome, float x, float yaw, float ritmo, params AnimationClip[] clipes)
            {
                an.transform.SetPositionAndRotation(centro + new Vector3(x, an.transform.position.y, 0f), Quaternion.Euler(0f, yaw, 0f));
                return new VitrineDoMixamo.Figura { animador = an, nome = nome, clipes = clipes, ritmo = ritmo, caminho = Caminho.Parado };
            }

            // ------------------------------------------------------------------ o jogador
            const string Antes = "ANTES (o de hoje)", Depois = "DEPOIS (Mixamo)";
            var q1 = Quadro("O pulo da janela",
                "Antes: o pulo feito no Blender, com as pernas tortas no alto do pulo. Depois: o \"Jumping Over An Obstacle With 2 Hands " +
                "Planted\" do Mixamo, as duas mãos no peitoril e as pernas encolhidas por cima dele (o caminho da raiz é o do jogo, " +
                "numa janela com o peitoril a 85 cm).", 7.5f, 1f, -0.4f);
            var a1 = CorpoDaVitrine(raiz);
            a1.transform.SetPositionAndRotation(centro + new Vector3(-3.4f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Por(q1, new VitrineDoMixamo.Figura { animador = a1, nome = Antes, clipes = new[] { DoJogador("Pular_Janela") }, caminho = Caminho.PuloAntigo });
            Janela(raiz, centro + new Vector3(-3.4f + 0.40f, 0f, 0f), 0.90f, paredeMat);
            var d1 = CorpoDaVitrine(raiz);
            d1.transform.SetPositionAndRotation(centro + new Vector3(0.6f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Por(q1, new VitrineDoMixamo.Figura { animador = d1, nome = Depois, clipes = new[] { DoJogadorMixamo(MontagemDoMixamoNoJogador.ClipeDoPulo) }, caminho = Caminho.PuloNovo });
            Janela(raiz, centro + new Vector3(0.6f + 0.45f, 0f, 0f), 0.85f, paredeMat);

            var q2 = Quadro("Andar de costas", "Antes: andando de costas, o corpo tocava o andar para a frente e deslizava para trás. " +
                "Depois: o andar de costas do Mixamo, 1,8× mais rápido (ele é lento; os pés ainda deslizam um pouco a 2 m/s); com o " +
                "rifle, a espingarda ou a sniper na mão, o andar de costas com o rifle.", 11f);
            Por(q2, Reta(CorpoDaVitrine(raiz), Antes, -4.5f, 90f, new Vector3(0f, 0f, -2f), 3f, 1f, DoJogador("Andar")));
            Por(q2, Reta(CorpoDaVitrine(raiz), "DEPOIS, sem arma longa", 0f, 90f, new Vector3(0f, 0f, -2f), 3f, 1.8f, DoJogadorMixamo("Andar_Tras")));
            Por(q2, ComORifle(Reta(CorpoDaVitrine(raiz), "DEPOIS, com o rifle", 4.5f, 90f, new Vector3(0f, 0f, -2f), 3f, 1.8f, DoJogadorMixamo("Rifle_Andar_Tras"))));

            var q3 = Quadro("Andar de lado, para a direita", "Antes: o andar para a frente, de lado. Depois: o passo de lado do Mixamo (o \"strafe\"), no ritmo de 1,2×.", 9f);
            Por(q3, Reta(CorpoDaVitrine(raiz), Antes, -3f, 180f, new Vector3(2f, 0f, 0f), 3f, 1f, DoJogador("Andar")));
            Por(q3, Reta(CorpoDaVitrine(raiz), Depois, 3f, 180f, new Vector3(2f, 0f, 0f), 3f, 1.2f, DoJogadorMixamo("Strafe_Andar_D")));

            var q4 = Quadro("Andar de lado, para a esquerda", "Antes: o andar para a frente, de lado. Depois: o passo de lado do Mixamo, no ritmo de 1,19×.", 9f);
            Por(q4, Reta(CorpoDaVitrine(raiz), Antes, -3f, 180f, new Vector3(-2f, 0f, 0f), 3f, 1f, DoJogador("Andar")));
            Por(q4, Reta(CorpoDaVitrine(raiz), Depois, 3f, 180f, new Vector3(-2f, 0f, 0f), 3f, 1.19f, DoJogadorMixamo("Strafe_Andar_E")));

            var q5 = Quadro("Correndo na diagonal", "Antes: o correr para a frente. Depois: metade do correr e metade do correr de lado " +
                "do Mixamo (como a árvore mistura na diagonal, para a frente e para a direita).", 11f);
            Por(q5, Reta(CorpoDaVitrine(raiz), Antes, -3.5f, 90f, new Vector3(2.97f, 0f, 2.97f), 4.5f, 1f, DoJogador("Correr")));
            var d5 = Reta(CorpoDaVitrine(raiz), Depois, 3.5f, 90f, new Vector3(2.97f, 0f, 2.97f), 4.5f, 1.1f, DoJogador("Correr"), DoJogadorMixamo("Strafe_Correr_D"));
            d5.pesos = new[] { 0.5f, 0.5f };
            Por(q5, d5);

            var q6 = Quadro("Agachado, de costas", "Antes: o andar agachado para a frente, deslizando para trás. Depois: o agachado de costas do Mixamo, no ritmo de 1,11×.", 8f, 0.7f);
            Por(q6, Reta(CorpoDaVitrine(raiz), Antes, -3f, 90f, new Vector3(0f, 0f, -1.2f), 2.5f, 1f, DoJogador("Andar_Agachado")));
            Por(q6, Reta(CorpoDaVitrine(raiz), Depois, 3f, 90f, new Vector3(0f, 0f, -1.2f), 2.5f, 1.11f, DoJogadorMixamo("Agachado_Tras")));

            var q7 = Quadro("Agachado, de lado", "Antes: o andar agachado para a frente, de lado. Depois: o agachado de lado do Mixamo, no ritmo de 1,08×.", 8f, 0.7f);
            Por(q7, Reta(CorpoDaVitrine(raiz), Antes, -3f, 180f, new Vector3(1.2f, 0f, 0f), 2.5f, 1f, DoJogador("Andar_Agachado")));
            Por(q7, Reta(CorpoDaVitrine(raiz), Depois, 3f, 180f, new Vector3(1.2f, 0f, 0f), 2.5f, 1.08f, DoJogadorMixamo("Agachado_D")));

            // ------------------------------------------------------------------ o Oco
            var oco = ClipesGravados("Oco_Original");
            var q8 = Quadro("O Oco rastejando", "O Oco sem as pernas, ou caído, se puxando pelo chão a 0,35 m/s. Antes: o rastejar do Blender. " +
                "Depois: o \"Zombie Crawl\" do Mixamo, assentado no chão e esticado para casar com os 0,35 m/s.", 7f, 0.4f);
            Por(q8, Reta(ZumbiDaVitrine(raiz, "Oco_Original", false), Antes, -2.6f, 90f, new Vector3(0f, 0f, 0.35f), 1.6f, 1f, oco["Rastejar"]));
            Por(q8, Reta(ZumbiDaVitrine(raiz, "Oco_Original", false), Depois, 2.6f, 90f, new Vector3(0f, 0f, 0.35f), 1.6f, 1f, oco["RastejarMixamo"]));

            var q9 = Quadro("O Oco caído atacando (e os que devoram os corpos no Dia 0)", "Antes: o caído não tinha ataque (ficava rastejando " +
                "parado), e as figuras do Dia 0 devoravam com esse rastejar parado. Depois: o \"Zombie Biting\", de quatro, mordendo.", 6.5f, 0.5f);
            Por(q9, Parada(ZumbiDaVitrine(raiz, "Oco_Original", false), Antes, -1.8f, 130f, 1f, oco["RastejarParado"]));
            Por(q9, Parada(ZumbiDaVitrine(raiz, "Oco_Original", false), Depois, 1.8f, 130f, 1f, oco["MorderNoChao"]));

            // ------------------------------------------------------------------ o Brutamonte
            var bruto = ClipesGravados(Bruto);
            var q10 = Quadro("O Brutamonte parado", "Antes: o parado do Oco no corpo dele. Depois: o \"Mutant Idle\" do Mixamo.", 9f, 1.3f);
            Por(q10, Parada(ZumbiDaVitrine(raiz, Bruto, false), Antes, -2f, 160f, 1f, bruto["Idle"]));
            Por(q10, Parada(ZumbiDaVitrine(raiz, Bruto, false), Depois, 2f, 160f, 1f, bruto["BrutoParado"]));

            var q11 = Quadro("O Brutamonte andando", "Antes: o perseguir do Oco. Depois: o \"Mutant Walking\", esticado 1,59× para casar com 1,12 m/s.", 10f, 1.3f);
            Por(q11, Reta(ZumbiDaVitrine(raiz, Bruto, false), Antes, -3f, 90f, new Vector3(0f, 0f, 1.12f), 3f, 1f, bruto["Chase"]));
            Por(q11, Reta(ZumbiDaVitrine(raiz, Bruto, false), Depois, 3f, 90f, new Vector3(0f, 0f, 1.12f), 3f, 1f, bruto["BrutoAndar"]));

            var q12 = Quadro("O Brutamonte correndo", "Antes: a disparada dos especiais. Depois: o \"Mutant Run\" (a 3,8 m/s; no avanço do jogo " +
                "ele vai a 9 m/s, com a animação 1,8× mais rápida).", 13f, 1.3f);
            Por(q12, Reta(ZumbiDaVitrine(raiz, Bruto, false), Antes, -4f, 90f, new Vector3(0f, 0f, 3.8f), 6f, 1f, bruto["Correr"]));
            Por(q12, Reta(ZumbiDaVitrine(raiz, Bruto, false), Depois, 4f, 90f, new Vector3(0f, 0f, 3.8f), 6f, 1f, bruto["BrutoCorrer"]));

            var q13 = Quadro("O Brutamonte girando no lugar", "Procurando alguém, parado, ele gira 22°/s (o olho nas costas varre em volta). " +
                "Antes: parado, o corpo deslizando no giro. Depois: o \"Mutant Right Turn 45\", os pés dando os passos do giro.", 9f, 1.3f);
            var a13 = Parada(ZumbiDaVitrine(raiz, Bruto, false), Antes, -2f, 180f, 1f, bruto["Idle"]);
            a13.caminho = Caminho.Girando; a13.giro = 22f;
            Por(q13, a13);
            var d13 = Parada(ZumbiDaVitrine(raiz, Bruto, false), Depois, 2f, 180f, 22f / (45f / 1.333f), bruto["BrutoVirar"]);
            d13.caminho = Caminho.Girando; d13.giro = 22f;
            Por(q13, d13);

            // ------------------------------------------------------------------ as que ainda não têm lugar no jogo
            // (no jogador, o andar do quadril saiu no Blender; aqui ele volta pela curva que o Blender guardou, se ela está no
            // Trabalho-Claude: sem ela, as do jogador ficam no lugar)
            const string NoLugar = "";
            void Galeria(string titulo, string explicacao, float distancia, float altura, params (string nome, System.Func<Animator> corpo, AnimationClip clipe)[] itens)
            {
                var q = Quadro("Ainda sem lugar no jogo: " + titulo, explicacao, distancia, altura);
                float passo = itens.Length > 4 ? 2.6f : 3f;
                for (int i = 0; i < itens.Length; i++)
                {
                    var an = itens[i].corpo();
                    if (an.avatar != null && an.avatar.isHuman) an.transform.position += Vector3.up * SubidaDoHumanoide(an, itens[i].clipe);
                    var f = Parada(an, itens[i].nome, (i - (itens.Length - 1) / 2f) * passo, 160f, 1f, itens[i].clipe);
                    var curva = CurvaDoQuadril(itens[i].clipe.name);
                    if (curva != null && curva[curva.Length - 1].magnitude > 0.15f)
                    {
                        f.caminho = Caminho.Curva;
                        f.curva = curva;
                        // o escalar: o degrau onde ele sobe (o topo na altura do pé no fim, a frente logo antes de onde ele acaba)
                        if (itens[i].clipe.name.StartsWith("Subir"))
                        {
                            float pe = AlturaDoPeNoFim(an, itens[i].clipe);
                            Vector3 fim = an.transform.rotation * curva[curva.Length - 1];
                            var degrau = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            degrau.name = "Degrau";
                            Object.DestroyImmediate(degrau.GetComponent<Collider>());
                            degrau.transform.SetParent(raiz, true);
                            degrau.transform.rotation = an.transform.rotation;
                            degrau.transform.position = an.transform.position + fim + an.transform.forward * 0.25f + Vector3.up * (pe / 2f);
                            degrau.transform.localScale = new Vector3(1.2f, Mathf.Max(0.05f, pe), 1.2f);
                            degrau.GetComponent<MeshRenderer>().sharedMaterial = paredeMat;
                        }
                    }
                    Por(q, f);
                }
            }
            System.Func<Animator> jogador = () => CorpoDaVitrine(raiz);
            System.Func<Animator> ocoHumano = () => ZumbiDaVitrine(raiz, "Oco_Original", true);
            System.Func<Animator> brutoHumano = () => ZumbiDaVitrine(raiz, Bruto, true);
            Galeria("as mortes do jogador", "\"Death From The Front\" e \"Death From Right\"." + NoLugar, 7f, 0.9f,
                ("Morte de frente", jogador, DoJogadorMixamo("Morte_Frente")), ("Morte pela direita", jogador, DoJogadorMixamo("Morte_Direita")));
            Galeria("o rifle", "Parado, recarregando, girando 45° e levantando do joelho. As mãos do Mixamo não batem com a pegada das armas do jogo." + NoLugar, 10f, 1f,
                ("Rifle parado", jogador, DoJogadorMixamo("Rifle_Parado")), ("Recarregar", jogador, DoJogadorMixamo("Rifle_Recarregar")),
                ("Girar 45°", jogador, DoJogadorMixamo("Rifle_Virar_D45")), ("Levantar do joelho", jogador, DoJogadorMixamo("Rifle_Ajoelhado_Levantar")));
            Galeria("a proteção e o agachar", "O \"Gunplay\" (agachado atrás da proteção, sobe para atirar), o agachar e o levantar." + NoLugar, 8f, 0.9f,
                ("Subir da proteção e atirar", jogador, DoJogadorMixamo("Protecao_Atirar")), ("Agachar", jogador, DoJogadorMixamo("Agachar")),
                ("Levantar", jogador, DoJogadorMixamo("Levantar_Agachado")));
            Galeria("escalar, pular e parar", "Subir na borda, subir na caixa, pular o obstáculo com uma mão, o pulo de lado e o parar de lado." + NoLugar, 12f, 1f,
                ("Subir na borda", jogador, DoJogadorMixamo("Subir_Borda")), ("Subir na caixa", jogador, DoJogadorMixamo("Subir_Caixa")),
                ("Pular com uma mão", jogador, DoJogadorMixamo("Pulo_Obstaculo_1Mao")), ("Pulo de lado", jogador, DoJogadorMixamo("Strafe_Pulo_E")),
                ("Parar de lado", jogador, DoJogadorMixamo("Strafe_Parar_D")));
            Galeria("os Ocos", "O alerta (o \"Zombie Transition\"), o descer para morder e as duas mortes. Hoje o Oco morre caindo com a física.", 10f, 0.8f,
                ("Alerta", ocoHumano, DoMixamoHumano("Oco_Alerta")), ("Descer para morder", ocoHumano, DoMixamoHumano("Oco_Descer_Morder")),
                ("Morte de frente", ocoHumano, DoMixamoHumano("Oco_Morte_Frente")), ("Morte de costas", ocoHumano, DoMixamoHumano("Oco_Morte_Costas")));
            Galeria("o Brutamonte (1)", "O golpe (\"Mutant Swiping\"), o pulo de ataque (ele anda uns 4 m: sai do lugar) e o rugido.", 13f, 1.3f,
                ("Golpe", brutoHumano, DoMixamoHumano("Bruta_Golpe")), ("Pulo de ataque", brutoHumano, DoMixamoHumano("Bruta_Pulo_Ataque")),
                ("Rugido", brutoHumano, DoMixamoHumano("Bruta_Rugir")));
            Galeria("o Brutamonte (2)", "Os músculos (\"Mutant Flexing Muscles\"), a morte e o giro de 90°. Hoje ele morre caindo com a física.", 12f, 1.3f,
                ("Músculos", brutoHumano, DoMixamoHumano("Bruta_Musculos")), ("Morte", brutoHumano, DoMixamoHumano("Bruta_Morte")),
                ("Girar 90°", brutoHumano, DoMixamoHumano("Bruta_Virar_D90")));

            var vitrine = new GameObject("Vitrine do Mixamo").AddComponent<VitrineDoMixamo>();
            vitrine.quadros = quadros.ToArray();
            vitrine.cameraDaCena = cam;
            EditorSceneManager.SaveScene(cena, CenaDaVitrine);
            if (anterior.IsValid() && anterior.isLoaded && anterior != cena)
            {
                EditorSceneManager.SetActiveScene(anterior);
                EditorSceneManager.CloseScene(cena, true);
            }
            Debug.Log($"[Mixamo] A cena {CenaDaVitrine}: {quadros.Count} quadros, {quadros.Sum(q => q.figuras.Length)} figuras (abra ela e dê o Play).");
        }

        // o corpo do jogador (o FBX, sem as armas e os objetos presos à mão)
        static Animator CorpoDaVitrine(Transform pai)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Carregar<GameObject>(MontagemDasArmas.FbxDoPersonagem(0)));
            go.transform.SetParent(pai, true);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            var an = go.GetComponent<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            an.runtimeAnimatorController = null;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return an;
        }

        // um zumbi do jogo: com o avatar Generic (os clipes gravados) ou o Humanoid do FBX (os clipes do Mixamo direto)
        static Animator ZumbiDaVitrine(Transform pai, string modelo, bool humano)
        {
            string fbx = FbxDe(modelo);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Carregar<GameObject>(fbx));
            go.name = modelo;
            go.transform.SetParent(pai, true);
            var an = go.GetComponent<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            an.avatar = humano
                ? AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>().FirstOrDefault(a => a.isHuman && a.isValid)
                : AssetDatabase.LoadAssetAtPath<Avatar>($"{ClipesDosOcos}/{modelo}/{modelo}_Generico.asset");
            an.runtimeAnimatorController = null;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var mat = MaterialDoOco(modelo);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, smr.sharedMaterials.Length)).ToArray();
                smr.updateWhenOffscreen = true;
            }
            return an;
        }

        static AnimationClip DoJogador(string nome) =>
            AssetDatabase.LoadAllAssetsAtPath(MontagemDasArmas.FbxDoPersonagem(0)).OfType<AnimationClip>().First(c => c.name == nome);

        static AnimationClip DoJogadorMixamo(string nome) =>
            MontagemDoMixamoNoJogador.Clipe(nome) ?? throw new FileNotFoundException("Falta a animação do Mixamo no jogador", nome);

        static AnimationClip DoMixamoHumano(string arquivo) =>
            AssetDatabase.LoadAllAssetsAtPath($"{PastaDoMixamo}/{arquivo}.fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));

        /// <summary>O quanto subir um clipe Humanoid para nenhum osso entrar no chão (o Humanoid guarda os ângulos: nos
        /// braços e nas pernas mais compridos que os do Mixamo, as poses no chão afundam).</summary>
        static float SubidaDoHumanoide(Animator an, AnimationClip clipe)
        {
            var ctrl = new AnimatorController();
            ctrl.AddLayer("Base");
            ctrl.layers[0].stateMachine.AddState("c").motion = clipe;
            an.runtimeAnimatorController = ctrl;
            an.Rebind();
            var folgas = new (HumanBodyBones osso, float folga)[]
            {
                (HumanBodyBones.LeftHand, 0.03f), (HumanBodyBones.RightHand, 0.03f), (HumanBodyBones.LeftFoot, 0.06f), (HumanBodyBones.RightFoot, 0.06f),
                (HumanBodyBones.LeftLowerLeg, 0.07f), (HumanBodyBones.RightLowerLeg, 0.07f), (HumanBodyBones.Head, 0.12f), (HumanBodyBones.Hips, 0.1f),
            };
            float pior = 0f;
            for (int i = 0; i <= 24; i++)
            {
                an.Play("c", 0, i / 24f * 0.999f);
                an.Update(0f);
                foreach (var (osso, folga) in folgas)
                {
                    var t = an.GetBoneTransform(osso);
                    if (t != null) pior = Mathf.Max(pior, an.transform.position.y + folga - t.position.y);
                }
            }
            an.runtimeAnimatorController = null;
            Object.DestroyImmediate(ctrl);
            return pior;
        }

        const string JsonDoRetarget = "D:/Zombiegame/Trabalho-Claude/retarget/Personagem_PrincipalBloco_Mixamo.json";
        static string _jsonDoRetarget;

        /// <summary>
        /// O caminho que o quadril andava no clipe do Mixamo (o Blender tirou do clipe e guardou no JSON do retarget), quadro a
        /// quadro, no espaço do personagem (ele olha para -Y no Blender e para +Z na Unity; o +X do Blender é a esquerda dele),
        /// desde o primeiro quadro; null se o JSON ou a ação não existem.
        /// </summary>
        static Vector3[] CurvaDoQuadril(string acao)
        {
            if (_jsonDoRetarget == null) _jsonDoRetarget = File.Exists(JsonDoRetarget) ? File.ReadAllText(JsonDoRetarget) : "";
            int i = _jsonDoRetarget.IndexOf($"\"{acao}\": {{", System.StringComparison.Ordinal);
            if (i < 0) return null;
            int c = _jsonDoRetarget.IndexOf("\"curva_do_quadril\": [", i, System.StringComparison.Ordinal);
            int fim = c < 0 ? -1 : _jsonDoRetarget.IndexOf("]]", c, System.StringComparison.Ordinal);
            if (c < 0 || fim < 0) return null;
            var pontos = new List<Vector3>();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                         _jsonDoRetarget.Substring(c, fim - c + 2), @"\[(-?[\d.eE+-]+), (-?[\d.eE+-]+), (-?[\d.eE+-]+)\]"))
            {
                float x = float.Parse(m.Groups[1].Value, inv), y = float.Parse(m.Groups[2].Value, inv);
                pontos.Add(new Vector3(-x, 0f, -y));
            }
            if (pontos.Count < 2) return null;
            var zero = pontos[0];
            return pontos.Select(p => p - zero).ToArray();
        }

        // a altura do pé mais baixo no último quadro (o clipe do jogador, Generic, tocado no corpo)
        static float AlturaDoPeNoFim(Animator an, AnimationClip clipe)
        {
            var ossos = an.GetComponentsInChildren<Transform>();
            var pes = ossos.Where(t => t.name == "foot.L" || t.name == "foot.R").ToArray();
            clipe.SampleAnimation(an.gameObject, clipe.length);
            float y = pes.Length > 0 ? pes.Min(t => t.position.y) - an.transform.position.y : 0f;
            return Mathf.Max(0f, y - 0.08f);   // (o osso do pé é o tornozelo: a sola fica uns 8 cm abaixo)
        }

        // a janela para o pulo: a parede de 20 cm até o peitoril, os batentes e a verga (a face de cá em "face", olhando para +X)
        static void Janela(Transform pai, Vector3 face, float peitoril, Material mat)
        {
            var janela = new GameObject("Janela").transform;
            janela.SetParent(pai, true);
            void Bloco(string nome, Vector3 meio, Vector3 tamanho)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = nome;
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(janela, true);
                b.transform.position = meio;
                b.transform.localScale = tamanho;
                b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            float x = face.x + 0.10f;
            Bloco("Parede", new Vector3(x, peitoril / 2f, face.z), new Vector3(0.20f, peitoril, 1.4f));
            Bloco("Batente", new Vector3(x, 1.2f, face.z - 0.75f), new Vector3(0.20f, 2.4f, 0.1f));
            Bloco("Batente", new Vector3(x, 1.2f, face.z + 0.75f), new Vector3(0.20f, 2.4f, 0.1f));
            Bloco("Verga", new Vector3(x, 2.35f, face.z), new Vector3(0.20f, 0.1f, 1.6f));
        }

        static Material MaterialDaParedeDaVitrine()
        {
            string caminho = $"{PastaDaVitrine}/Parede.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, caminho);
            }
            m.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.56f));
            m.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
