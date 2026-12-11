using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using ZombieCityCleaner.Mundo;

namespace ZombieCityCleaner.EditorTools
{
    /// <summary>
    /// A vegetação nova da mata (06/12/2026, Docs/31-A-Vegetacao-Nova.md): depois de copiar os modelos e as texturas do
    /// Blender (Blender/Vegetacao) para Art/Floresta/Rasteiras, este menu (Zombie City Cleaner > Floresta > Montar a
    /// vegetação nova, ou <see cref="Montar"/> pelo RunCommand, fora do Play):
    ///  - acerta a importação das texturas (512, mipmaps, sRGB; nas com alfa, o mato e as flores, o alfa é transparência e
    ///    os mips guardam a cobertura no corte do material, para a folha não emagrecer de longe) e dos FBX (sem os
    ///    materiais, a animação, as câmeras, as luzes e o colisor; não legíveis; as normais do arquivo);
    ///  - cria os materiais do zero (nada do pacote): as folhas do chão, o mato, as flores e o mirtilo no PlantaRasteira
    ///    (as folhas opacas, com o desvio da profundidade -1, -1 e sem vento: o fim do piscar; o mato e as flores
    ///    recortados, com alpha-to-coverage e vento), e os cogumelos e os troncos caídos no Lit da URP, foscos;
    ///  - preenche o catálogo <see cref="VegetacaoDaMata"/> (Art/Floresta/VegetacaoDaMata.asset): as camadas Folhas, Mato
    ///    e Flores, os mirtilos, os cogumelos, os cachos e os troncos;
    ///  - grava um relatório (<see cref="Relatorio"/>): cada malha com os vértices, os triângulos, a caixa (para conferir o
    ///    alto em Y e os tamanhos) e as cores do vento; cada textura com o tamanho; o que faltou.
    /// Tudo defensivo: o que ainda não foi copiado é avisado e o resto segue. Rodar de novo só reimporta o que mudou.
    /// A ordem das submalhas (o alho: as folhas e o caule; o tronco: a casca e o cerne) vem dos nomes dos materiais do
    /// FBX ("Rasteira_Alho_Folhas", "Rasteira_Alho_Caule", "Rasteira_TroncoCaido", "Rasteira_TroncoCaido_Cerne"): com os
    /// materiais desligados na importação esses nomes somem, então eles são lidos numa importação com os materiais
    /// embutidos, uma vez por versão do arquivo (o MD5 fica no userData do importador), e depois o FBX volta para "sem
    /// materiais".
    /// </summary>
    public static class MontagemDaVegetacaoNova
    {
        public const string Pasta = GeradorDeFloresta.Pasta + "/Rasteiras";
        public const string PastaDosMateriais = Pasta + "/Materiais";
        public const string Catalogo = GeradorDeFloresta.Pasta + "/VegetacaoDaMata.asset";
        public const string Relatorio = "D:/Zombiegame/Trabalho-Claude/vegetacao/relatorio_unity.txt";
        const string NomeDoShader = "ZombieCityCleaner/PlantaRasteira";
        const string NomeDoLit = "Universal Render Pipeline/Lit";

        /// <summary>O corte do alfa do mato e das flores (o do teste aprovado no TesteVegetacao); os mips guardam a cobertura nele.</summary>
        public const float Corte = 0.5f;

        const string FbxFolhas = Pasta + "/Chao/FolhasDoChao.fbx";
        const string FbxMato = Pasta + "/Mato/Mato.fbx";
        const string FbxFlores = Pasta + "/Flores/Flores.fbx";
        const string FbxMirtilo = Pasta + "/Mirtilo/Mirtilo.fbx";
        const string FbxCogumelos = Pasta + "/Cogumelos/CogumelosDoChao.fbx";
        const string FbxCachos = Pasta + "/Cogumelos/CachosDeCogumelo.fbx";
        const string FbxTroncos = Pasta + "/TroncoCaido/TroncosCaidos.fbx";
        // (06/12/2026, à noite) o resto do pacote (Blender/Vegetacao/flores_extra.py) e a toca do guaxinim (toca.py): uma
        // submalha por peça, o material pelo começo do nome (veja o Preencher)
        const string FbxFloresExtra = Pasta + "/FloresExtra/FloresExtra.fbx";
        const string FbxMoitasExtra = Pasta + "/FloresExtra/MoitasExtra.fbx";
        const string FbxMatoExtra = Pasta + "/FloresExtra/MatoExtra.fbx";
        const string FbxToca = Pasta + "/Toca/TocaDoGuaxinim.fbx";
        static readonly string[] Fbxs = { FbxFolhas, FbxMato, FbxFlores, FbxMirtilo, FbxCogumelos, FbxCachos, FbxTroncos, FbxFloresExtra, FbxMoitasExtra, FbxMatoExtra, FbxToca };
        /// <summary>Os FBX com mais de uma submalha por malha (precisam dos nomes dos materiais para casar a ordem).</summary>
        static readonly string[] FbxsComSubmalhas = { FbxMato, FbxTroncos };

        const string TexCasca = GeradorDePinheirosReais.PastaDasTexturas + "/T_Casca_Pinheiro.png";
        const string TexCascaNormal = GeradorDePinheirosReais.PastaDasTexturas + "/T_Casca_Pinheiro_Normal.png";
        /// <summary>As texturas com alfa (as cartas em pé, recortadas); as outras são opacas.</summary>
        static readonly string[] TexturasComAlfa =
        {
            "Capim", "AlhoFolhas", "AlhoCaule", "Lupulo", "FlorDenteOrquidea", "FlorFada",
            "FloresExtra_Folhas", "FloresExtra_Arbustos", "FloresExtra_Espigas", "LupuloCores",
        };
        /// <summary>A cor da toca: a única de 1024 (o toco tem 3,55 m e é visto de perto); as outras ficam em 512.</summary>
        const string TexDaToca = "TocaDoGuaxinim_Cor";
        // a tinta da toca: um pouco mais quente que a dos troncos (a casca dela saiu mais cinza que a dos troncos caídos)
        static readonly Color TintaDaToca = new Color(0.70f, 0.64f, 0.56f);

        // a tinta aprovada no teste (TesteVegetacao, o fosco de 06/12/2026)
        static readonly Color TintaDasPlantas = new Color(0.72f, 0.76f, 0.64f);
        static readonly Color TintaDosCogumelos = new Color(0.85f, 0.83f, 0.80f);
        static readonly Color TintaDaCasca = new Color(0.62f, 0.60f, 0.55f);
        static readonly Color TintaDoCerne = new Color(0.80f, 0.77f, 0.72f);
        // a cor média do chão de grama (a do Grama_Densa.mat) e a da serapilheira (as folhas de longe vão para ela)
        static readonly Color CorDaGrama = new Color(0.353f, 0.433f, 0.208f);
        static readonly Color CorDaSerapilheira = new Color(0.29f, 0.23f, 0.15f);

        static StringBuilder _rel;
        static readonly List<string> _faltou = new List<string>();
        static readonly List<string> _atencao = new List<string>();

        [MenuItem("Zombie City Cleaner/Floresta/Montar a vegetação nova", false, 15)]
        static void Menu() => Montar();

        /// <summary>
        /// Monta tudo (as importações, os materiais e o catálogo) e devolve o relatório (também gravado em
        /// <see cref="Relatorio"/> e no Console). Recusa no Play e compilando (devolve o motivo).
        /// </summary>
        public static string Montar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                const string recusa = "[Vegetação] Montar a vegetação nova: saia do Play e espere a compilação/importação terminar.";
                Debug.LogWarning(recusa);
                return recusa;
            }
            _rel = new StringBuilder();
            _faltou.Clear();
            _atencao.Clear();
            _rel.AppendLine($"A vegetação nova: a montagem na Unity ({DateTime.Now:dd/MM/yyyy HH:mm:ss})");
            _rel.AppendLine();
            try
            {
                AssetDatabase.Refresh();
                CriarPasta(Pasta);
                CriarPasta(PastaDosMateriais);

                _rel.AppendLine("== As texturas");
                Texturas();
                _rel.AppendLine();

                _rel.AppendLine("== Os modelos (FBX)");
                var submalhas = new Dictionary<string, string[]>();
                foreach (var fbx in Fbxs) Modelo(fbx, submalhas);
                _rel.AppendLine();

                _rel.AppendLine("== Os materiais");
                var mats = Materiais();
                _rel.AppendLine();

                _rel.AppendLine("== As malhas");
                var malhas = new Dictionary<string, Mesh>();
                foreach (var fbx in Fbxs) Malhas(fbx, malhas, submalhas);
                _rel.AppendLine();

                _rel.AppendLine("== O catálogo " + Catalogo);
                Preencher(malhas, submalhas, mats);
                AssetDatabase.SaveAssets();
            }
            catch (Exception e)
            {
                _atencao.Add("ERRO no meio da montagem: " + e);
                Debug.LogException(e);
            }

            _rel.AppendLine();
            _rel.AppendLine(_faltou.Count == 0 ? "== Faltou: nada" : $"== Faltou ({_faltou.Count})");
            foreach (var f in _faltou) _rel.AppendLine("  - " + f);
            _rel.AppendLine(_atencao.Count == 0 ? "== Atenção: nada" : $"== Atenção ({_atencao.Count})");
            foreach (var a in _atencao) _rel.AppendLine("  - " + a);

            string texto = _rel.ToString();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Relatorio));
                File.WriteAllText(Relatorio, texto, new UTF8Encoding(false));
            }
            catch (Exception e) { Debug.LogWarning($"[Vegetação] Não deu para gravar o relatório em {Relatorio}: {e.Message}"); }
            if (_faltou.Count > 0 || _atencao.Count > 0) Debug.LogWarning("[Vegetação] A vegetação nova montada, com avisos:\n" + texto);
            else Debug.Log("[Vegetação] A vegetação nova montada:\n" + texto);
            _rel = null;
            return texto;
        }

        // ------------------------------------------------------------------ as importações

        static void Texturas()
        {
            var caminhos = AssetDatabase.IsValidFolder(Pasta)
                ? AssetDatabase.FindAssets("t:Texture2D", new[] { Pasta }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList()
                : new List<string>();
            if (caminhos.Count == 0) _faltou.Add("nenhuma textura em " + Pasta);
            foreach (var c in caminhos)
            {
                if (!(AssetImporter.GetAtPath(c) is TextureImporter imp)) continue;
                string nome = Path.GetFileNameWithoutExtension(c);
                bool alfa = TexturasComAlfa.Contains(nome);
                bool chao = nome == "FolhasDoChao";
                bool atlas = alfa || chao || nome == "Mirtilo";
                // (06/12/2026, à noite) o mapa de normais da toca: tipo NormalMap, linear
                bool normal = nome.EndsWith("_Normal", StringComparison.Ordinal);
                int maximo = nome == TexDaToca ? 1024 : 512;
                bool mudou = false;
                Ajustar(ref mudou, imp.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => imp.textureType = v);
                Ajustar(ref mudou, imp.sRGBTexture, !normal, v => imp.sRGBTexture = v);
                Ajustar(ref mudou, imp.maxTextureSize, maximo, v => imp.maxTextureSize = v);
                Ajustar(ref mudou, imp.mipmapEnabled, true, v => imp.mipmapEnabled = v);
                Ajustar(ref mudou, imp.isReadable, false, v => imp.isReadable = v);
                Ajustar(ref mudou, imp.alphaSource, alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None, v => imp.alphaSource = v);
                Ajustar(ref mudou, imp.alphaIsTransparency, alfa, v => imp.alphaIsTransparency = v);
                Ajustar(ref mudou, imp.mipMapsPreserveCoverage, alfa, v => imp.mipMapsPreserveCoverage = v);
                if (alfa) Ajustar(ref mudou, imp.alphaTestReferenceValue, Corte, v => imp.alphaTestReferenceValue = v);
                Ajustar(ref mudou, imp.wrapMode, atlas ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, v => imp.wrapMode = v);
                // as folhas do chão são vistas de lado (rasantes): mais anisotropia
                Ajustar(ref mudou, imp.anisoLevel, chao ? 8 : 4, v => imp.anisoLevel = v);
                Ajustar(ref mudou, imp.textureCompression, alfa ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed, v => imp.textureCompression = v);
                if (mudou) imp.SaveAndReimport();

                imp.GetSourceTextureWidthAndHeight(out int lo, out int ao);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(c);
                bool temAlfa = imp.DoesSourceTextureHaveAlpha();
                _rel.AppendLine($"  {Relativo(c)}: origem {lo}x{ao}, no jogo {(tex != null ? tex.width + "x" + tex.height : "?")}, " +
                                $"{(alfa ? "com alfa (corte " + Corte.ToString("0.##") + ", cobertura guardada)" : "opaca")}" +
                                $"{(alfa && !temAlfa ? " -- ATENÇÃO: o arquivo não tem alfa" : "")}{(mudou ? " [reimportada]" : "")}");
                if (alfa && !temAlfa) _atencao.Add($"{nome}: devia ter alfa e o arquivo não tem");
                if (lo > maximo || ao > maximo) _atencao.Add($"{nome}: a origem tem {lo}x{ao} (o combinado era {maximo}; a importação reduz)");
            }
            foreach (var esperada in new[] { "Chao/FolhasDoChao.png", "Mato/Capim.png", "Mato/AlhoFolhas.png", "Mato/AlhoCaule.png", "Mato/Lupulo.png",
                         "Flores/FlorDenteOrquidea.png", "Flores/FlorFada.png", "Mirtilo/Mirtilo.png", "Cogumelos/CogumeloMadeira.png",
                         "Cogumelos/CogumeloBoletus.png", "Cogumelos/CogumeloMacroAmanita.png", "TroncoCaido/Cerne.png",
                         "FloresExtra/FloresExtra_Folhas.png", "FloresExtra/FloresExtra_Arbustos.png", "FloresExtra/FloresExtra_Espigas.png",
                         "FloresExtra/LupuloCores.png", "Toca/TocaDoGuaxinim_Cor.png", "Toca/TocaDoGuaxinim_Normal.png" })
                if (!File.Exists(Pasta + "/" + esperada)) _faltou.Add("a textura " + esperada);
        }

        /// <summary>
        /// A importação de um FBX: sem materiais, animação, câmeras, luzes, visibilidade, blend shapes e colisor; não
        /// legível; as normais do arquivo; os eixos assados na malha (a malha vem com o Y para cima e o objeto sem giro).
        /// Nos FBX com submalhas, lê antes os nomes dos materiais de cada submalha (veja o resumo da classe).
        /// </summary>
        static void Modelo(string fbx, Dictionary<string, string[]> submalhas)
        {
            if (!File.Exists(fbx))
            {
                _faltou.Add("o modelo " + Relativo(fbx));
                _rel.AppendLine($"  {Relativo(fbx)}: FALTA");
                return;
            }
            if (!(AssetImporter.GetAtPath(fbx) is ModelImporter imp))
            {
                _faltou.Add("o importador do " + Relativo(fbx) + " (a Unity ainda não importou?)");
                return;
            }
            bool mudou = false;
            if (FbxsComSubmalhas.Contains(fbx))
            {
                string md5 = Md5(fbx);
                var lidos = LerCache(imp.userData, md5);
                if (lidos == null)
                {
                    // uma importação com os materiais embutidos, só para ler os nomes; logo abaixo volta para "sem materiais"
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    imp.SaveAndReimport();
                    lidos = NomesDasSubmalhas(fbx);
                    imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
                    imp.userData = GravarCache(md5, lidos);
                    mudou = true;
                    _rel.AppendLine($"  {Relativo(fbx)}: os nomes das submalhas lidos do arquivo");
                }
                foreach (var par in lidos) submalhas[par.Key] = par.Value;
            }
            bool tronco = fbx == FbxTroncos;
            // a toca: o mapa de normais (as tangentes) e legível (o colisor não convexo é montado no Play, e no build a Unity
            // só cozinha sozinha o colisor das malhas que já estão na cena)
            bool toca = fbx == FbxToca;
            Ajustar(ref mudou, imp.materialImportMode, ModelImporterMaterialImportMode.None, v => imp.materialImportMode = v);
            Ajustar(ref mudou, imp.importAnimation, false, v => imp.importAnimation = v);
            Ajustar(ref mudou, imp.animationType, ModelImporterAnimationType.None, v => imp.animationType = v);
            Ajustar(ref mudou, imp.importCameras, false, v => imp.importCameras = v);
            Ajustar(ref mudou, imp.importLights, false, v => imp.importLights = v);
            Ajustar(ref mudou, imp.importVisibility, false, v => imp.importVisibility = v);
            Ajustar(ref mudou, imp.importBlendShapes, false, v => imp.importBlendShapes = v);
            Ajustar(ref mudou, imp.importConstraints, false, v => imp.importConstraints = v);
            Ajustar(ref mudou, imp.isReadable, toca, v => imp.isReadable = v);
            Ajustar(ref mudou, imp.addCollider, false, v => imp.addCollider = v);
            Ajustar(ref mudou, imp.importNormals, ModelImporterNormals.Import, v => imp.importNormals = v);
            // só o tronco usa o mapa de normais (a casca); as plantas e os cogumelos não precisam das tangentes
            Ajustar(ref mudou, imp.importTangents, tronco || toca ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.None, v => imp.importTangents = v);
            Ajustar(ref mudou, imp.generateSecondaryUV, false, v => imp.generateSecondaryUV = v);
            Ajustar(ref mudou, imp.meshCompression, ModelImporterMeshCompression.Off, v => imp.meshCompression = v);
            Ajustar(ref mudou, imp.bakeAxisConversion, true, v => imp.bakeAxisConversion = v);
            if (mudou) imp.SaveAndReimport();
            _rel.AppendLine($"  {Relativo(fbx)}: ok{(mudou ? " [reimportado]" : "")}");
        }

        /// <summary>Os nomes dos materiais de cada submalha, por malha (e pelo nome do objeto), na importação com os materiais.</summary>
        static Dictionary<string, string[]> NomesDasSubmalhas(string fbx)
        {
            var r = new Dictionary<string, string[]>();
            var raiz = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (raiz == null) return r;
            foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                var rend = mf.GetComponent<MeshRenderer>();
                if (mf.sharedMesh == null || rend == null) continue;
                var nomes = rend.sharedMaterials.Select(m => m != null ? m.name : "").ToArray();
                r[mf.sharedMesh.name] = nomes;
                r[mf.gameObject.name] = nomes;
            }
            return r;
        }

        const string Marca = "zcc-submalhas:";

        static Dictionary<string, string[]> LerCache(string userData, string md5)
        {
            if (string.IsNullOrEmpty(userData) || !userData.StartsWith(Marca + md5, StringComparison.Ordinal)) return null;
            var r = new Dictionary<string, string[]>();
            foreach (var linha in userData.Split('\n').Skip(1))
            {
                int i = linha.IndexOf('=');
                if (i <= 0) continue;
                r[linha.Substring(0, i)] = linha.Substring(i + 1).Split('|');
            }
            return r;
        }

        static string GravarCache(string md5, Dictionary<string, string[]> nomes)
        {
            var sb = new StringBuilder(Marca + md5);
            foreach (var par in nomes) sb.Append('\n').Append(par.Key).Append('=').Append(string.Join("|", par.Value));
            return sb.ToString();
        }

        static string Md5(string caminho)
        {
            using (var md5 = MD5.Create())
                return BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(caminho))).Replace("-", "");
        }

        // ------------------------------------------------------------------ os materiais

        /// <summary>Os materiais da vegetação, pelo nome (o do arquivo .mat).</summary>
        sealed class Mats : Dictionary<string, Material>
        {
            public Material De(string nome) => TryGetValue(nome, out var m) ? m : null;
        }

        static Mats Materiais()
        {
            var r = new Mats();
            var planta = Shader.Find(NomeDoShader);
            var lit = Shader.Find(NomeDoLit);
            if (planta == null) _faltou.Add($"o shader {NomeDoShader} (Shaders/PlantaRasteira.shader com erro?)");
            if (lit == null) _faltou.Add($"o shader {NomeDoLit}");

            if (planta != null)
            {
                // as folhas do chão: opacas (sem recorte), só a frente, o desvio da profundidade -1, -1, sem vento e sem dobra,
                // a normal toda para o cima da folha (ilumina como o chão), sem a luz atravessando
                r["FolhasDoChao"] = Planta("FolhasDoChao", "Chao/FolhasDoChao.png", planta, recorte: false, cull: CullMode.Back, desvio: -1f,
                    cima: 1f, balanco: 0f, tremor: 0f, dobra: 0f, translucencia: 0f, corDoChao: CorDaSerapilheira);
                // o mato e as flores: recortados, com alpha-to-coverage, os dois lados, com vento
                foreach (var (nome, tex, tremor) in new[]
                         {
                             ("Capim", "Mato/Capim.png", 0.03f), ("AlhoFolhas", "Mato/AlhoFolhas.png", 0.03f), ("AlhoCaule", "Mato/AlhoCaule.png", 0.01f),
                             ("Lupulo", "Mato/Lupulo.png", 0.03f), ("FlorDenteOrquidea", "Flores/FlorDenteOrquidea.png", 0.02f),
                             ("FlorFada", "Flores/FlorFada.png", 0.02f),
                         })
                    r[nome] = Planta(nome, tex, planta, recorte: true, cull: CullMode.Off, desvio: 0f, cima: 0.6f, balanco: 1f, tremor: tremor,
                        dobra: 1f, translucencia: 0.25f, corDoChao: CorDaGrama);
                // o mirtilo: opaco; os dois lados (as folhinhas são polígonos de um lado só, de 6 triângulos, e de lado ou de
                // baixo sumiriam com o Back); balança menos e dobra pouco (é um arbusto)
                r["Mirtilo"] = Planta("Mirtilo", "Mirtilo/Mirtilo.png", planta, recorte: false, cull: CullMode.Off, desvio: 0f, cima: 0.5f,
                    balanco: 0.6f, tremor: 0.012f, dobra: 0.25f, translucencia: 0.15f, corDoChao: CorDaGrama);
                // (06/12/2026, à noite) o resto do pacote: recortados como o mato. As folhas das moitas e as espigas balançam
                // como o mato; os arbustos (o girassol, o salgueiro e o espinheiro, até 2,4 m) balançam e dobram menos
                foreach (var (nome, tex, balanco, tremor, dobra) in new[]
                         {
                             ("FloresExtra_Folhas", "FloresExtra/FloresExtra_Folhas.png", 1f, 0.025f, 0.8f),
                             ("FloresExtra_Espigas", "FloresExtra/FloresExtra_Espigas.png", 1f, 0.02f, 1f),
                             ("LupuloCores", "FloresExtra/LupuloCores.png", 1f, 0.03f, 1f),
                             ("FloresExtra_Arbustos", "FloresExtra/FloresExtra_Arbustos.png", 0.7f, 0.015f, 0.45f),
                         })
                    r[nome] = Planta(nome, tex, planta, recorte: true, cull: CullMode.Off, desvio: 0f, cima: 0.6f, balanco: balanco, tremor: tremor,
                        dobra: dobra, translucencia: 0.25f, corDoChao: CorDaGrama);
            }
            if (lit != null)
            {
                r["CogumeloBoletus"] = Fosco("CogumeloBoletus", Pasta + "/Cogumelos/CogumeloBoletus.png", null, lit, TintaDosCogumelos, 0.12f);
                r["CogumeloMacroAmanita"] = Fosco("CogumeloMacroAmanita", Pasta + "/Cogumelos/CogumeloMacroAmanita.png", null, lit, TintaDosCogumelos, 0.12f);
                r["CogumeloMadeira"] = Fosco("CogumeloMadeira", Pasta + "/Cogumelos/CogumeloMadeira.png", null, lit, TintaDosCogumelos, 0.12f);
                r["TroncoCasca"] = Fosco("TroncoCasca", TexCasca, TexCascaNormal, lit, TintaDaCasca, 0.05f);
                r["TroncoCerne"] = Fosco("TroncoCerne", Pasta + "/TroncoCaido/Cerne.png", null, lit, TintaDoCerne, 0.05f);
                r["TocaDoGuaxinim"] = Fosco("TocaDoGuaxinim", Pasta + "/Toca/TocaDoGuaxinim_Cor.png", Pasta + "/Toca/TocaDoGuaxinim_Normal.png", lit, TintaDaToca, 0.08f);
            }
            foreach (var par in r) _rel.AppendLine($"  {Relativo(AssetDatabase.GetAssetPath(par.Value))} ({par.Value.shader.name})");
            return r;
        }

        static Material Novo(string nome, Shader shader)
        {
            string caminho = $"{PastaDosMateriais}/{nome}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
            if (m == null)
            {
                m = new Material(shader) { name = nome };
                AssetDatabase.CreateAsset(m, caminho);
            }
            // do zero: o shader, sem palavras-chave de antes e sem as propriedades que sobraram de outro shader
            m.shader = shader;
            m.shaderKeywords = Array.Empty<string>();
            var limpo = new Material(shader);
            m.CopyPropertiesFromMaterial(limpo);
            UnityEngine.Object.DestroyImmediate(limpo);
            m.enableInstancing = true;
            return m;
        }

        static Material Planta(string nome, string textura, Shader shader, bool recorte, CullMode cull, float desvio, float cima, float balanco,
            float tremor, float dobra, float translucencia, Color corDoChao)
        {
            var m = Novo(nome, shader);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Pasta + "/" + textura);
            if (tex == null) _faltou.Add($"a textura {textura} do material {nome}");
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetColor("_Cor", TintaDasPlantas);
            m.SetColor("_CorDaBase", Color.white);
            m.SetFloat("_Recortar", recorte ? 1f : 0f);
            // o [Toggle(_RECORTE)] só liga a palavra-chave pelo Inspector: por código, as duas coisas
            if (recorte) m.EnableKeyword("_RECORTE");
            else m.DisableKeyword("_RECORTE");
            m.SetFloat("_Cutoff", recorte ? Corte : 0f);
            m.SetFloat("_A2C", recorte ? 1f : 0f);
            m.SetFloat("_Cull", (float)cull);
            m.SetFloat("_DesvioFator", desvio);
            m.SetFloat("_DesvioUnidades", desvio);
            m.SetFloat("_Suavidade", 0.04f);
            m.SetFloat("_Translucencia", translucencia);
            m.SetFloat("_Balanco", balanco);
            m.SetFloat("_Tremor", tremor);
            m.SetFloat("_Variacao", 0.4f);
            m.SetFloat("_Dobra", dobra);
            m.SetFloat("_Cima", cima);
            m.SetFloat("_Colunas", 1f);
            m.SetVector("_Some", Vector4.zero);
            m.SetVector("_Aparece", Vector4.zero);
            m.SetVector("_Desbota", Vector4.zero);
            m.SetColor("_CorDoChao", corDoChao);
            m.SetOverrideTag("RenderType", recorte ? "TransparentCutout" : "Opaque");
            m.renderQueue = recorte ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>O Lit da URP fosco: sem metal, quase sem brilho, sem os reflexos do ambiente e sem o brilho especular.</summary>
        static Material Fosco(string nome, string textura, string normal, Shader shader, Color tinta, float suavidade)
        {
            var m = Novo(nome, shader);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(textura);
            if (tex == null) _faltou.Add($"a textura {Relativo(textura)} do material {nome}");
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_MainTex", tex);
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetColor("_BaseColor", tinta);
            m.SetColor("_Color", tinta);
            m.SetFloat("_WorkflowMode", 1f);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", suavidade);
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetFloat("_SpecularHighlights", 0f);
            m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.SetFloat("_ReceiveShadows", 1f);
            if (normal != null)
            {
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
                if (n == null) _faltou.Add($"o mapa de normais {Relativo(normal)} do material {nome}");
                else
                {
                    m.SetTexture("_BumpMap", n);
                    m.SetFloat("_BumpScale", 0.6f);
                    m.EnableKeyword("_NORMALMAP");
                }
            }
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = (int)RenderQueue.Geometry;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ as malhas

        /// <summary>As malhas de um FBX pelo nome (o da malha e o do objeto), com a linha de cada uma no relatório.</summary>
        static void Malhas(string fbx, Dictionary<string, Mesh> malhas, Dictionary<string, string[]> submalhas)
        {
            if (!File.Exists(fbx)) return;
            _rel.AppendLine("  " + Relativo(fbx));
            var raiz = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (raiz != null)
            {
                foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    malhas[mf.gameObject.name] = mf.sharedMesh;
                    var t = mf.transform;
                    if (t != raiz.transform && (Quaternion.Angle(t.localRotation, Quaternion.identity) > 0.5f || (t.localScale - Vector3.one).sqrMagnitude > 1e-4f))
                        _atencao.Add($"{mf.gameObject.name}: o objeto tem giro {t.localEulerAngles} ou escala {t.localScale} no FBX (a malha desenhada pela camada não leva isso)");
                }
                if (Quaternion.Angle(raiz.transform.localRotation, Quaternion.identity) > 0.5f)
                    _atencao.Add($"{Relativo(fbx)}: a raiz tem giro {raiz.transform.localEulerAngles}");
            }
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>().OrderBy(m => m.name, StringComparer.Ordinal))
            {
                if (!malhas.ContainsKey(m.name)) malhas[m.name] = m;
                long tris = 0;
                for (int s = 0; s < m.subMeshCount; s++)
                    if (m.GetTopology(s) == MeshTopology.Triangles) tris += m.GetIndexCount(s) / 3;
                var b = m.bounds;
                string nomes = submalhas.TryGetValue(m.name, out var ns) ? " [" + string.Join(", ", ns) + "]" : "";
                _rel.AppendLine($"    {m.name}: {m.vertexCount} vértices, {tris} triângulos, {m.subMeshCount} submalha(s){nomes}; " +
                                $"caixa: tamanho ({F(b.size.x)}; {F(b.size.y)}; {F(b.size.z)}), y de {F(b.min.y)} a {F(b.max.y)}, centro ({F(b.center.x)}; {F(b.center.y)}; {F(b.center.z)}); " +
                                $"cores {(m.HasVertexAttribute(VertexAttribute.Color) ? "sim" : "NÃO")}, normais {(m.HasVertexAttribute(VertexAttribute.Normal) ? "sim" : "NÃO")}, " +
                                $"tangentes {(m.HasVertexAttribute(VertexAttribute.Tangent) ? "sim" : "não")}, UV {(m.HasVertexAttribute(VertexAttribute.TexCoord0) ? "sim" : "NÃO")}");
                Conferir(m);
            }
        }

        /// <summary>As conferências do plano: o alto em Y, as folhas acima de 6 mm, os tamanhos dos cogumelos e dos troncos.</summary>
        static void Conferir(Mesh m)
        {
            var b = m.bounds;
            string n = m.name;
            if (!m.HasVertexAttribute(VertexAttribute.Color) && (n.StartsWith("Mato_") || n.StartsWith("Flor_") || n.StartsWith("Mirtilo")))
                _atencao.Add($"{n}: sem a cor do vértice (o vento não mexe)");
            if (n.StartsWith("FolhaChao_"))
            {
                if (b.min.y < 0.0055f) _atencao.Add($"{n}: o y mínimo é {F(b.min.y)} (o combinado era a partir de +6 mm)");
                if (b.size.y > 0.06f) _atencao.Add($"{n}: {F(b.size.y)} m de altura (era para ficar deitada: o alto em Y?)");
            }
            else if (n.StartsWith("Cogumelo_"))
            {
                if (b.size.y < 0.06f || b.size.y > 0.13f) _atencao.Add($"{n}: {F(b.size.y)} m de altura (o combinado: 8 a 12 cm; o alto em Y?)");
            }
            else if (n.StartsWith("TroncoCaido_"))
            {
                float esperado = n.EndsWith("_A") ? 6f : 4.5f;
                if (Mathf.Abs(b.size.x - esperado) > 0.6f) _atencao.Add($"{n}: {F(b.size.x)} m ao longo de X (o combinado: {esperado}; deitado ao longo de X?)");
                if (m.subMeshCount != 2) _atencao.Add($"{n}: {m.subMeshCount} submalha(s) (o combinado: a casca e o cerne)");
            }
            else if (n.StartsWith("Mato_") || n.StartsWith("Flor_") || (n.StartsWith("Mirtilo_") && !n.EndsWith("_Frutos")))
            {
                if (b.size.y < 0.05f || b.min.y < -0.08f) _atencao.Add($"{n}: a caixa ({F(b.size.x)}; {F(b.size.y)}; {F(b.size.z)}) com y de {F(b.min.y)} (o pé no chão e o alto em Y?)");
            }
        }

        // ------------------------------------------------------------------ o catálogo

        static void Preencher(Dictionary<string, Mesh> malhas, Dictionary<string, string[]> submalhas, Mats mats)
        {
            var cat = AssetDatabase.LoadAssetAtPath<VegetacaoDaMata>(Catalogo);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<VegetacaoDaMata>();
                AssetDatabase.CreateAsset(cat, Catalogo);
                _rel.AppendLine("  (criado)");
            }

            // as folhas caídas: as peças chatas, deitadas na normal do chão, erguidas de 1,2 a 2,4 cm, sem sombra
            var folhas = new CamadaRasteira
            {
                nome = "Folhas", fonte = FonteDaCamada.Folhas, densidade = 6f, alcance = 22f, ergue = new Vector2(0.012f, 0.024f), degrau = 0.004f,
                deitaNaNormal = 1f, sombra = false, sal = 11, minimo = 0f, manchas = false,
            };
            var pecasDasFolhas = new List<PecaRasteira>();
            foreach (var m in Lista(malhas, "FolhaChao_"))
                pecasDasFolhas.Add(Peca(m, 1f, new Vector2(0.8f, 1.25f), mats.De("FolhasDoChao")));
            folhas.pecas = pecasDasFolhas.ToArray();
            if (folhas.pecas.Length == 0) _faltou.Add("as malhas FolhaChao_* (a camada Folhas ficou vazia)");

            // o mato: na mata fechada, em manchas; o capim do pacote tem uns 80 cm, aqui de 35 a 60 cm
            var mato = new CamadaRasteira
            {
                nome = "Mato", fonte = FonteDaCamada.Mata, minimo = 0.25f, manchas = true, tamanhoDaMancha = 4f, densidade = 0.35f, alcance = 30f,
                deitaNaNormal = 0.2f, sombra = false, sal = 23,
            };
            var pecasDoMato = new List<PecaRasteira>();
            foreach (var m in Lista(malhas, "Mato_Capim_"))
                pecasDoMato.Add(Peca(m, 1f, Escala(m, 0.36f, 0.6f, new Vector2(0.45f, 0.8f)), mats.De("Capim")));
            foreach (var m in Lista(malhas, "Mato_Alho_"))
                pecasDoMato.Add(Peca(m, 0.45f, Escala(m, 0.3f, 0.55f, new Vector2(0.5f, 0.9f)), MateriaisDoAlho(m, submalhas, mats)));
            foreach (var m in Lista(malhas, "Mato_Lupulo_"))
                pecasDoMato.Add(Peca(m, 0.5f, Escala(m, 0.25f, 0.5f, new Vector2(0.4f, 0.8f)), mats.De("Lupulo")));
            // (06/12/2026, à noite) o resto do pacote no mato: os tufos de capim, que dividem o lugar com o capim, e os lúpulos
            // coloridos (o "Glower Hop"), raros: os escuros e os cor de vinho, que passam por mato de verdade, um pouco menos
            foreach (var m in Lista(malhas, "Mato_CapimTufo_"))
                pecasDoMato.Add(Peca(m, 0.6f, Escala(m, 0.36f, 0.6f, new Vector2(0.45f, 0.8f)), mats.De("Capim")));
            foreach (var m in Lista(malhas, "Mato_Lupulo"))
            {
                if (m.name.StartsWith("Mato_Lupulo_", StringComparison.Ordinal)) continue;   // o verde de antes (já entrou acima)
                bool discreto = m.name.Contains("Escuro") || m.name.Contains("Vinho") || m.name.Contains("Claro") || m.name.Contains("Palido");
                pecasDoMato.Add(Peca(m, discreto ? 0.1f : 0.05f, Escala(m, 0.25f, 0.45f, new Vector2(0.6f, 1f)), mats.De("LupuloCores")));
            }
            mato.pecas = pecasDoMato.ToArray();
            if (mato.pecas.Length == 0) _faltou.Add("as malhas Mato_* (a camada Mato ficou vazia)");

            // as flores: no aberto (a clareira), em manchas de uns 5 m, de 20 a 65 cm. (06/12/2026, à noite, a rodada 7: a orquídea
            // e a fada subiram de 30-45 e 25-40 cm para 45-65 e 40-60 cm: na clareira o capim, de uns 50 cm, cobria todas; o
            // dente-de-leão continua baixo, como é, e aparece na orla e na trilha)
            var flores = new CamadaRasteira
            {
                nome = "Flores", fonte = FonteDaCamada.Clareira, minimo = 0.15f, manchas = true, tamanhoDaMancha = 5f, densidade = 0.6f, alcance = 35f,
                deitaNaNormal = 0.15f, sombra = false, sal = 37,
            };
            var pecasDasFlores = new List<PecaRasteira>();
            foreach (var m in Lista(malhas, "Flor_DenteDeLeao_"))
                pecasDasFlores.Add(Peca(m, 1f, Escala(m, 0.2f, 0.35f, new Vector2(0.8f, 1.2f)), mats.De("FlorDenteOrquidea")));
            foreach (var m in Lista(malhas, "Flor_Orquidea_"))
                pecasDasFlores.Add(Peca(m, 0.6f, Escala(m, 0.45f, 0.65f, new Vector2(0.8f, 1.2f)), mats.De("FlorDenteOrquidea")));
            foreach (var m in Lista(malhas, "Flor_Fada_"))
                pecasDasFlores.Add(Peca(m, 0.7f, Escala(m, 0.4f, 0.6f, new Vector2(0.8f, 1.2f)), mats.De("FlorFada")));
            flores.pecas = pecasDasFlores.ToArray();
            if (flores.pecas.Length == 0) _faltou.Add("as malhas Flor_* (a camada Flores ficou vazia)");

            // (06/12/2026, à noite) as moitas: o resto do pacote na mata fechada, em manchas ralas de uns 7 m. As de cara real
            // (a hortelã, o cardo, a hosta verde, o salgueiro e o espinheiro) saem mais; as de jardim (a hosta clara), as
            // que parecem mortas (o coleus 2 e 4) e as de fantasia (a fada, a flecha) saem pouco; a flecha (1,3 a 1,6 m)
            // fica com 0,65 a 1 m; as arvoretas de salgueiro (2 a 2,4 m) são raras
            var moitas = new CamadaRasteira
            {
                nome = "Moitas", fonte = FonteDaCamada.Mata, minimo = 0.3f, manchas = true, tamanhoDaMancha = 7f, densidade = 0.22f, alcance = 40f,
                deitaNaNormal = 0.1f, sombra = false, sal = 53,
            };
            var pecasDasMoitas = new List<PecaRasteira>();
            void Moitas(string prefixo, float peso, float de, float ate, string material)
            {
                foreach (var m in Lista(malhas, prefixo))
                {
                    float p = peso;
                    if (prefixo == "Moita_Coleus_" && (m.name.EndsWith("_2") || m.name.EndsWith("_4"))) p = 0.1f;
                    pecasDasMoitas.Add(Peca(m, p, Escala(m, de, ate, new Vector2(0.8f, 1.1f)), mats.De(material)));
                }
            }
            Moitas("Moita_Hortela_", 0.9f, 0.09f, 0.14f, "FloresExtra_Folhas");
            Moitas("Moita_Cardo_", 0.7f, 0.13f, 0.19f, "FloresExtra_Folhas");
            Moitas("Moita_Hosta_", 0.6f, 0.28f, 0.4f, "FloresExtra_Folhas");
            Moitas("Moita_HostaAmarela_", 0.25f, 0.28f, 0.4f, "FloresExtra_Folhas");
            Moitas("Moita_HostaClara_", 0.1f, 0.28f, 0.4f, "FloresExtra_Folhas");
            Moitas("Moita_Coleus_", 0.35f, 0.4f, 0.6f, "FloresExtra_Folhas");
            Moitas("Moita_Flecha_", 0.12f, 0.65f, 1f, "FloresExtra_Folhas");
            Moitas("Moita_Espinheiro_", 0.5f, 0.55f, 0.8f, "FloresExtra_Arbustos");
            Moitas("Moita_Salgueiro_", 0.45f, 0.6f, 0.95f, "FloresExtra_Arbustos");
            Moitas("Arvoreta_Salgueiro_", 0.06f, 1.7f, 2.3f, "FloresExtra_Arbustos");
            Moitas("Moita_Fada_", 0.06f, 0.45f, 0.65f, "FlorFada");
            moitas.pecas = pecasDasMoitas.ToArray();
            if (moitas.pecas.Length == 0) _faltou.Add("as malhas Moita_* (a camada Moitas ficou vazia)");

            // (06/12/2026, à noite) as flores do campo: as espigas de 9 cores e o girassol, no aberto, em manchas menores que as
            // das outras flores (4 m: um canteiro de uma cor só). As cores mais comuns no mato (branca, amarela, lilás,
            // violeta) saem mais; o girassol é raro. (A rodada 7: com o mínimo 0,2 elas nasciam no meio da trilha, onde o
            // aberto vale 0,8, e só 5 de 42 caíam na clareira; e com 28 a 45 cm sumiam no capim da clareira, de uns 50 cm.
            // Agora só onde o aberto passa de 0,85, a clareira e a orla, e com 55 a 80 cm, acima do capim. A rodada 8: com as
            // manchas de 4 m a clareira, de 9 m, caiu quase toda fora delas (7 flores lá e 13 na orla); sem as manchas e com o
            // mínimo 0,95 a clareira se enche por igual e a orla fica só com uma franja fina)
            var floresDoCampo = new CamadaRasteira
            {
                nome = "FloresDoCampo", fonte = FonteDaCamada.Clareira, minimo = 0.95f, manchas = false, tamanhoDaMancha = 4f, densidade = 1f, alcance = 35f,
                deitaNaNormal = 0.15f, sombra = false, sal = 61,
            };
            var pecasDoCampo = new List<PecaRasteira>();
            foreach (var m in Lista(malhas, "Flor_Espiga_"))
            {
                string cor = m.name.Substring("Flor_Espiga_".Length);
                float peso = cor == "Branca" || cor == "Amarela" ? 1f : cor == "Lilas" || cor == "Violeta" ? 0.8f : cor == "Rosa" ? 0.6f
                    : cor == "Vermelha" ? 0.3f : 0.45f;
                pecasDoCampo.Add(Peca(m, peso, Escala(m, 0.55f, 0.8f, new Vector2(1.15f, 1.65f)), mats.De("FloresExtra_Espigas")));
            }
            foreach (var m in Lista(malhas, "Flor_Girassol_"))
                pecasDoCampo.Add(Peca(m, 0.05f, Escala(m, 1.1f, 1.5f, new Vector2(0.75f, 1f)), mats.De("FloresExtra_Arbustos")));
            floresDoCampo.pecas = pecasDoCampo.ToArray();
            if (floresDoCampo.pecas.Length == 0) _faltou.Add("as malhas Flor_Espiga_* e Flor_Girassol_* (a camada FloresDoCampo ficou vazia)");

            // as outras camadas que alguém pôs à mão ficam (depois destas)
            var nossas = new[] { "Folhas", "Mato", "Flores", "Moitas", "FloresDoCampo" };
            var outras = (cat.camadas ?? Array.Empty<CamadaRasteira>()).Where(c => c != null && !nossas.Contains(c.nome));
            cat.camadas = new[] { folhas, mato, flores, moitas, floresDoCampo }.Where(c => c.pecas.Length > 0).Concat(outras).ToArray();

            // os mirtilos
            var mirtilos = new List<ArbustoDeMirtilo>();
            foreach (var letra in new[] { "A", "B" })
            {
                var arbusto = Achar(malhas, "Mirtilo_" + letra);
                var frutos = Achar(malhas, "Mirtilo_" + letra + "_Frutos");
                if (arbusto == null) { _faltou.Add("a malha Mirtilo_" + letra); continue; }
                if (frutos == null) _faltou.Add("a malha Mirtilo_" + letra + "_Frutos");
                mirtilos.Add(new ArbustoDeMirtilo { arbusto = arbusto, frutos = frutos });
            }
            cat.mirtilos = mirtilos.ToArray();
            cat.materialDoMirtilo = mats.De("Mirtilo");

            // os cogumelos
            cat.amanitas = Lista(malhas, "Cogumelo_Amanita_").ToArray();
            cat.cogumelosDoChao = Lista(malhas, "Cogumelo_Boletus_").Concat(Lista(malhas, "Cogumelo_Macrolepiota_")).ToArray();
            cat.cachosDoTopo = Lista(malhas, "Cacho_Topo_").ToArray();
            cat.cachosDoLado = Lista(malhas, "Cacho_Lado_").ToArray();
            if (cat.amanitas.Length == 0) _faltou.Add("as malhas Cogumelo_Amanita_*");
            if (cat.cogumelosDoChao.Length == 0) _faltou.Add("as malhas Cogumelo_Boletus_* e Cogumelo_Macrolepiota_*");
            if (cat.cachosDoTopo.Length == 0) _faltou.Add("as malhas Cacho_Topo_*");
            if (cat.cachosDoLado.Length == 0) _faltou.Add("as malhas Cacho_Lado_*");
            cat.materialDoBoletus = mats.De("CogumeloBoletus");
            cat.materialDaMacroAmanita = mats.De("CogumeloMacroAmanita");
            cat.materialDaMadeira = mats.De("CogumeloMadeira");

            // os troncos caídos (o comprimento e o raio de cada um)
            var troncos = new List<Mesh>();
            var medidas = new List<Vector2>();
            foreach (var (nome, medida) in new[] { ("TroncoCaido_A", new Vector2(6f, 0.32f)), ("TroncoCaido_B", new Vector2(4.5f, 0.28f)) })
            {
                var m = Achar(malhas, nome);
                if (m == null) { _faltou.Add("a malha " + nome); continue; }
                troncos.Add(m);
                medidas.Add(medida);
                ConferirOrdemDoTronco(m, submalhas);
            }
            cat.troncos = troncos.ToArray();
            cat.medidasDosTroncos = medidas.ToArray();
            cat.materialDaCasca = mats.De("TroncoCasca");
            cat.materialDoCerne = mats.De("TroncoCerne");

            // (06/12/2026, à noite) a toca do guaxinim: as duas malhas (de perto e de longe), o colisor e a boca (o objeto
            // vazio BocaDaToca do FBX)
            cat.toca = Achar(malhas, "TocaDoGuaxinim");
            cat.tocaDeLonge = Achar(malhas, "TocaDoGuaxinim_LOD1");
            cat.colisorDaToca = Achar(malhas, "TocaDoGuaxinim_Colisor");
            cat.materialDaToca = mats.De("TocaDoGuaxinim");
            if (cat.toca == null) _faltou.Add("a malha TocaDoGuaxinim");
            if (cat.tocaDeLonge == null) _faltou.Add("a malha TocaDoGuaxinim_LOD1");
            if (cat.colisorDaToca == null) _faltou.Add("a malha TocaDoGuaxinim_Colisor");
            var raizDaToca = File.Exists(FbxToca) ? AssetDatabase.LoadAssetAtPath<GameObject>(FbxToca) : null;
            var boca = raizDaToca != null ? raizDaToca.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "BocaDaToca") : null;
            if (boca != null) cat.bocaDaToca = raizDaToca.transform.InverseTransformPoint(boca.position);
            else if (raizDaToca != null) _atencao.Add("a toca sem o objeto BocaDaToca no FBX (ficou a boca padrão)");

            EditorUtility.SetDirty(cat);

            foreach (var c in cat.camadas)
            {
                _rel.AppendLine($"  camada {c.nome}: {c.pecas.Length} peça(s), {c.densidade}/m², fonte {c.fonte}, alcance {c.alcance} m, sal {c.sal}");
                foreach (var p in c.pecas)
                {
                    float alto = p.malha != null ? p.malha.bounds.size.y : 0f;
                    _rel.AppendLine($"    {(p.malha != null ? p.malha.name : "?")}: peso {F(p.peso)}, escala {F(p.escala.x)} a {F(p.escala.y)} " +
                                    $"(de {F(alto * p.escala.x)} a {F(alto * p.escala.y)} m de altura), materiais [{string.Join(", ", p.materiais.Select(x => x != null ? x.name : "nenhum"))}]");
                }
            }
            _rel.AppendLine($"  mirtilos: {string.Join(", ", cat.mirtilos.Select(a => a.arbusto.name + (a.frutos != null ? " + " + a.frutos.name : "")))}");
            _rel.AppendLine($"  amanitas: {Nomes(cat.amanitas)}; do chão: {Nomes(cat.cogumelosDoChao)}");
            _rel.AppendLine($"  cachos do topo: {Nomes(cat.cachosDoTopo)}; do lado: {Nomes(cat.cachosDoLado)}");
            _rel.AppendLine($"  troncos: {string.Join(", ", cat.troncos.Select((t, i) => $"{t.name} ({F(cat.medidasDosTroncos[i].x)} m, raio {F(cat.medidasDosTroncos[i].y)})"))}");
            _rel.AppendLine($"  toca: {(cat.toca != null ? cat.toca.name : "nenhuma")}, de longe {(cat.tocaDeLonge != null ? cat.tocaDeLonge.name : "nenhuma")}, " +
                            $"colisor {(cat.colisorDaToca != null ? cat.colisorDaToca.name : "nenhum")}, boca ({F(cat.bocaDaToca.x)}; {F(cat.bocaDaToca.y)}; {F(cat.bocaDaToca.z)})");
        }

        /// <summary>
        /// Os materiais do alho na ordem das submalhas, pelo nome do material de origem ("..._Folhas" e "..._Caule").
        /// Sem os nomes, supõe [as folhas, o caule] e avisa.
        /// </summary>
        static Material[] MateriaisDoAlho(Mesh m, Dictionary<string, string[]> submalhas, Mats mats)
        {
            var r = new Material[Mathf.Max(1, m.subMeshCount)];
            submalhas.TryGetValue(m.name, out var nomes);
            for (int i = 0; i < r.Length; i++)
            {
                string n = nomes != null && i < nomes.Length ? nomes[i] : null;
                if (n != null && n.IndexOf("Caule", StringComparison.OrdinalIgnoreCase) >= 0) r[i] = mats.De("AlhoCaule");
                else if (n != null && n.IndexOf("Folha", StringComparison.OrdinalIgnoreCase) >= 0) r[i] = mats.De("AlhoFolhas");
                else
                {
                    r[i] = i == 0 ? mats.De("AlhoFolhas") : mats.De("AlhoCaule");
                    _atencao.Add($"{m.name}: a submalha {i} sem o nome do material ({n ?? "nenhum"}); ficou {(i == 0 ? "AlhoFolhas" : "AlhoCaule")} pela ordem");
                }
            }
            return r;
        }

        /// <summary>O catálogo desenha o tronco com a casca na submalha 0 e o cerne na 1 (o slot 0 e o 1 do Blender): confere.</summary>
        static void ConferirOrdemDoTronco(Mesh m, Dictionary<string, string[]> submalhas)
        {
            if (!submalhas.TryGetValue(m.name, out var nomes) || nomes.Length < 2)
            {
                _atencao.Add($"{m.name}: os nomes das submalhas não foram lidos (supondo a casca na 0 e o cerne na 1)");
                return;
            }
            bool cerneNaUm = nomes[1].IndexOf("Cerne", StringComparison.OrdinalIgnoreCase) >= 0 && nomes[0].IndexOf("Cerne", StringComparison.OrdinalIgnoreCase) < 0;
            if (!cerneNaUm) _atencao.Add($"{m.name}: as submalhas são [{string.Join(", ", nomes)}]; o esperado era a casca na 0 e o cerne na 1");
        }

        static PecaRasteira Peca(Mesh m, float peso, Vector2 escala, params Material[] materiais)
        {
            var mats = materiais ?? Array.Empty<Material>();
            int n = Mathf.Max(1, m.subMeshCount);
            if (mats.Length < n)
            {
                var r = new Material[n];
                for (int i = 0; i < n; i++) r[i] = i < mats.Length ? mats[i] : (mats.Length > 0 ? mats[0] : null);
                if (mats.Length > 0) _atencao.Add($"{m.name}: {n} submalhas e {mats.Length} material(is); as que sobraram ficaram com o primeiro");
                mats = r;
            }
            if (mats.Any(x => x == null)) _atencao.Add($"{m.name}: sem material (o shader ou a textura faltou)");
            return new PecaRasteira { malha = m, materiais = mats, peso = peso, escala = escala };
        }

        /// <summary>A escala para a peça ficar de <paramref name="de"/> a <paramref name="ate"/> metros de altura (pela caixa da malha).</summary>
        static Vector2 Escala(Mesh m, float de, float ate, Vector2 seNaoDer)
        {
            float alto = m.bounds.size.y;
            if (alto < 0.02f)
            {
                _atencao.Add($"{m.name}: {F(alto)} m de altura na caixa; a escala ficou a padrão {F(seNaoDer.x)} a {F(seNaoDer.y)}");
                return seNaoDer;
            }
            return new Vector2(de / alto, ate / alto);
        }

        static IEnumerable<Mesh> Lista(Dictionary<string, Mesh> malhas, string prefixo) =>
            malhas.Where(p => p.Key.StartsWith(prefixo, StringComparison.Ordinal) && p.Value != null)
                  .GroupBy(p => p.Value).Select(g => g.OrderBy(p => p.Key, StringComparer.Ordinal).First())
                  .OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Value);

        static Mesh Achar(Dictionary<string, Mesh> malhas, string nome) => malhas.TryGetValue(nome, out var m) ? m : null;

        // ------------------------------------------------------------------ ajudantes

        static void Ajustar<T>(ref bool mudou, T atual, T novo, Action<T> por)
        {
            if (EqualityComparer<T>.Default.Equals(atual, novo)) return;
            por(novo);
            mudou = true;
        }

        static void CriarPasta(string caminho)
        {
            if (AssetDatabase.IsValidFolder(caminho)) return;
            string pai = Path.GetDirectoryName(caminho)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(pai)) CriarPasta(pai);
            AssetDatabase.CreateFolder(pai, Path.GetFileName(caminho));
        }

        static string Relativo(string caminho) => caminho != null && caminho.StartsWith(Pasta + "/", StringComparison.Ordinal) ? caminho.Substring(Pasta.Length + 1) : caminho;

        static string Nomes(Mesh[] ms) => ms.Length == 0 ? "nenhum" : string.Join(", ", ms.Select(m => m.name));

        static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    }
}
