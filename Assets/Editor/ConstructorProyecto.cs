using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Herramienta de Editor que arma el proyecto a partir del arte de Kenney y de los mapas de texto
/// de Assets/Niveles: ajustes de importación, Tiles, prefabs, las seis escenas y el build de macOS.
/// Las escenas y prefabs que genera son assets normales: se pueden abrir y editar a mano en el Editor
/// (pero volver a ejecutar "Construir todo" los reemplaza).
/// Menú: Recuperar y Escapar > Construir todo / Compilar build macOS.
/// Terminal: Unity -batchmode -quit -projectPath . -executeMethod ConstructorProyecto.CompilarMac
/// </summary>
public static class ConstructorProyecto
{
    const string Arte = "Assets/Arte";
    const string CarpetaTiles = "Assets/Tiles";
    const string CarpetaPrefabs = "Assets/Prefabs";
    const string CarpetaEscenas = "Assets/Escenas";
    const string RutaBuild = "Build/RecuperarYEscapar.app";

    static readonly string[] Escenas = { "Inicio", "Nivel1", "Nivel2", "Nivel3", "Victoria", "Derrota" };

    // Datos visuales de cada nivel: nombre de la zona, tiles del borde superior del suelo, decoración y fondo.
    class Tema
    {
        public string zona;
        public int[] superficie;   // solo, izquierda, centro, derecha
        public int relleno;
        public int planta, arbol;
        public int fondoCielo, fondoColinas, fondoSuelo;
        public Color colorCamara;
    }

    static readonly Tema[] Temas =
    {
        new Tema { zona = "Pradera", superficie = new[] { 0, 1, 2, 3 }, relleno = 4, planta = 124, arbol = 126,
                   fondoCielo = 6, fondoColinas = 15, fondoSuelo = 22, colorCamara = new Color32(131, 236, 164, 255) },
        new Tema { zona = "Desierto", superficie = new[] { 40, 41, 42, 43 }, relleno = 4, planta = 128, arbol = 127,
                   fondoCielo = 4, fondoColinas = 13, fondoSuelo = 20, colorCamara = new Color32(250, 200, 128, 255) },
        new Tema { zona = "Nieve", superficie = new[] { 80, 81, 82, 83 }, relleno = 4, planta = 145, arbol = 126,
                   fondoCielo = 0, fondoColinas = 9, fondoSuelo = 16, colorCamara = new Color32(222, 245, 245, 255) },
    };

    static Font fuente;

    // ------------------------------------------------------------------ menú

    [MenuItem("Recuperar y Escapar/Construir todo")]
    public static void ConstruirTodo()
    {
        ConfigurarImportacion();
        fuente = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fuentes/Kenney Future.ttf");
        CrearPrefabs();
        CrearEscenaInicio();
        for (int i = 1; i <= 3; i++) CrearNivel(i);
        CrearPantallaFinal(true);
        CrearPantallaFinal(false);

        var lista = new List<EditorBuildSettingsScene>();
        foreach (var e in Escenas) lista.Add(new EditorBuildSettingsScene($"{CarpetaEscenas}/{e}.unity", true));
        EditorBuildSettings.scenes = lista.ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene($"{CarpetaEscenas}/Inicio.unity");
        Debug.Log("Constructor: proyecto armado");
    }

    [MenuItem("Recuperar y Escapar/Compilar build macOS")]
    public static void CompilarMac()
    {
        ConstruirTodo();
        PlayerSettings.companyName = "Fernando Guerra";
        PlayerSettings.productName = "Recuperar y Escapar";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "cl.fernandoguerra.recuperaryescapar");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;
        // Binario universal: funciona en Mac con Apple Silicon y con Intel.
        UnityEditor.OSXStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64ARM64;

        var escenas = new List<string>();
        foreach (var e in Escenas) escenas.Add($"{CarpetaEscenas}/{e}.unity");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = escenas.ToArray(),
            locationPathName = Path.GetFullPath(RutaBuild),
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        });
        Debug.Log($"Constructor: build {r.summary.result} ({r.summary.totalErrors} errores, {r.summary.totalWarnings} advertencias)");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // ------------------------------------------------------------------ importación y tiles

    static void ConfigurarImportacion()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Arte }))
        {
            var ruta = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
            bool esFondo = ruta.Contains("/Fondos/");
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = esFondo ? 6 : 18;   // tiles de 18 px = 1 unidad; fondos de 24 px = 4 unidades
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = esFondo ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var ajustes = new TextureImporterSettings();
            imp.ReadTextureSettings(ajustes);
            ajustes.spriteMeshType = SpriteMeshType.FullRect;
            ajustes.spriteGenerateFallbackPhysicsShape = true;
            imp.SetTextureSettings(ajustes);
            imp.SaveAndReimport();
        }
        Directory.CreateDirectory(CarpetaTiles);
        Directory.CreateDirectory(CarpetaPrefabs);
        Directory.CreateDirectory(CarpetaEscenas);
    }

    static Sprite Tile(int n) => Cargar<Sprite>($"{Arte}/Tiles/tile_{n:0000}.png");
    static Sprite Personaje(int n) => Cargar<Sprite>($"{Arte}/Personajes/tile_{n:0000}.png");
    static Sprite Fondo(int n) => Cargar<Sprite>($"{Arte}/Fondos/tile_{n:0000}.png");
    static AudioClip Sonido(string nombre) => Cargar<AudioClip>($"Assets/Audio/{nombre}.ogg");

    static T Cargar<T>(string ruta) where T : Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(ruta);
        if (a == null) Debug.LogError($"Constructor: no encuentro {ruta}");
        return a;
    }

    /// <summary>Crea (o reutiliza) un asset Tile para un sprite de Kenney.</summary>
    static TileBase TileAsset(int n, Tile.ColliderType colision)
    {
        string ruta = $"{CarpetaTiles}/tile_{n:0000}_{colision}.asset";
        var t = AssetDatabase.LoadAssetAtPath<Tile>(ruta);
        if (t != null) return t;
        t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = Tile(n);
        t.colliderType = colision;
        AssetDatabase.CreateAsset(t, ruta);
        return t;
    }

    // ------------------------------------------------------------------ prefabs

    static GameObject pGestor, pDestello, pCristal, pBola, pLanzador, pEnemigo, pJugador, pPuerta;

    static void CrearPrefabs()
    {
        // Material físico sin fricción para que el jugador no se pegue a las paredes.
        const string rutaMat = "Assets/Arte/SinFriccion.physicsMaterial2D";
        var sinFriccion = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(rutaMat);
        if (sinFriccion == null)
        {
            sinFriccion = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(sinFriccion, rutaMat);
        }

        // GestorPartida (uno por escena; el script elimina los duplicados).
        var go = new GameObject("GestorPartida");
        var gestor = go.AddComponent<GestorPartida>();
        var fuenteAudio = go.AddComponent<AudioSource>();
        fuenteAudio.playOnAwake = false;
        Asignar(gestor, "fuenteSonidos", fuenteAudio);
        pGestor = GuardarPrefab(go, "GestorPartida");

        // Destello: efecto instanciado al recoger un cristal.
        go = ObjetoSprite("Destello", Tile(67), 20);
        go.AddComponent<Destello>();
        pDestello = GuardarPrefab(go, "Destello");

        // Cristal: objeto clave con trigger.
        go = ObjetoSprite("Cristal", Tile(67), 5);
        var circulo = go.AddComponent<CircleCollider2D>();
        circulo.isTrigger = true;
        circulo.radius = 0.45f;
        var cristal = go.AddComponent<Cristal>();
        Asignar(cristal, "prefabDestello", pDestello);
        Asignar(cristal, "sonidoRecoger", Sonido("recoger"));
        pCristal = GuardarPrefab(go, "Cristal");

        // Bola de púas: proyectil que crea el Lanzador con Instantiate.
        go = ObjetoSprite("BolaPinchos", Personaje(8), 6);
        go.transform.localScale = Vector3.one * 0.8f;
        var rbBola = go.AddComponent<Rigidbody2D>();
        rbBola.gravityScale = 2f;
        var colBola = go.AddComponent<CircleCollider2D>();
        colBola.radius = 0.5f;
        go.AddComponent<Proyectil>();
        go.AddComponent<Peligro>();
        pBola = GuardarPrefab(go, "BolaPinchos");

        // Lanzador: robot taladro que dispara bolas.
        go = ObjetoSprite("Lanzador", Personaje(15), 5);
        var colLanzador = go.AddComponent<BoxCollider2D>();
        colLanzador.size = new Vector2(1f, 1.1f);
        colLanzador.offset = new Vector2(0f, -0.1f);
        go.AddComponent<Peligro>();
        var punto = new GameObject("PuntoDisparo");
        punto.transform.SetParent(go.transform, false);
        punto.transform.localPosition = new Vector3(-1.1f, 0.1f, 0f);
        var lanzador = go.AddComponent<Lanzador>();
        Asignar(lanzador, "prefabProyectil", pBola);
        Asignar(lanzador, "puntoDisparo", punto.transform);
        Asignar(lanzador, "sonidoDisparo", Sonido("disparo"));
        pLanzador = GuardarPrefab(go, "Lanzador");

        // Enemigo que patrulla (se puede pisar).
        go = ObjetoSprite("Enemigo", Personaje(18), 6);
        var rbEnemigo = go.AddComponent<Rigidbody2D>();
        rbEnemigo.bodyType = RigidbodyType2D.Kinematic;
        rbEnemigo.interpolation = RigidbodyInterpolation2D.Interpolate;
        var colEnemigo = go.AddComponent<BoxCollider2D>();
        colEnemigo.size = new Vector2(0.95f, 0.8f);
        colEnemigo.offset = new Vector2(0f, -0.25f);
        var peligroEnemigo = go.AddComponent<Peligro>();
        Asignar(peligroEnemigo, "sePuedePisar", true);
        Asignar(peligroEnemigo, "sonidoPisado", Sonido("pisar"));
        var enemigo = go.AddComponent<EnemigoPatrulla>();
        AsignarLista(enemigo, "cuadros", new Object[] { Personaje(18), Personaje(19) });
        pEnemigo = GuardarPrefab(go, "Enemigo");

        // Jugador: Rigidbody2D dinámico + cápsula.
        go = ObjetoSprite("Jugador", Personaje(0), 10);
        go.tag = "Player";
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var capsula = go.AddComponent<CapsuleCollider2D>();
        capsula.size = new Vector2(0.8f, 1.15f);
        capsula.offset = new Vector2(0f, -0.09f);
        capsula.sharedMaterial = sinFriccion;
        var jugador = go.AddComponent<Jugador>();
        Asignar(jugador, "spriteQuieto", Personaje(0));
        Asignar(jugador, "spritePaso", Personaje(1));
        Asignar(jugador, "sonidoSalto", Sonido("salto"));
        Asignar(jugador, "sonidoDano", Sonido("dano"));
        pJugador = GuardarPrefab(go, "Jugador");

        // Puerta de salida: dos tiles de puerta, candado y bandera.
        go = new GameObject("Puerta");
        var trigger = go.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(0.8f, 1.8f);
        trigger.offset = new Vector2(0f, 0.5f);
        var abajo = ObjetoSprite("PuertaAbajo", Tile(150), 2, go.transform, new Vector3(0, 0, 0));
        var arriba = ObjetoSprite("PuertaArriba", Tile(130), 2, go.transform, new Vector3(0, 1, 0));
        var candado = ObjetoSprite("Candado", Tile(28), 3, go.transform, new Vector3(0, 0.35f, 0));
        candado.transform.localScale = Vector3.one * 0.75f;
        var bandera = ObjetoSprite("Bandera", Tile(111), 3, go.transform, new Vector3(0.1f, 2f, 0));
        var puerta = go.AddComponent<Puerta>();
        Asignar(puerta, "candado", candado);
        Asignar(puerta, "bandera", bandera);
        AsignarLista(puerta, "partesPuerta", new Object[] { abajo.GetComponent<SpriteRenderer>(), arriba.GetComponent<SpriteRenderer>() });
        Asignar(puerta, "sonidoAbrir", Sonido("puerta_abierta"));
        Asignar(puerta, "sonidoCerrada", Sonido("puerta_cerrada"));
        Asignar(puerta, "sonidoSalir", Sonido("nivel_completado"));
        pPuerta = GuardarPrefab(go, "Puerta");
    }

    static GameObject ObjetoSprite(string nombre, Sprite sprite, int orden, Transform padre = null, Vector3 pos = default)
    {
        var go = new GameObject(nombre);
        if (padre != null) go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = orden;
        return go;
    }

    static GameObject GuardarPrefab(GameObject go, string nombre)
    {
        var p = PrefabUtility.SaveAsPrefabAsset(go, $"{CarpetaPrefabs}/{nombre}.prefab");
        Object.DestroyImmediate(go);
        return p;
    }

    static GameObject Poner(GameObject prefab, Vector3 pos, Transform padre = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.position = pos;
        if (padre != null) go.transform.SetParent(padre, true);
        return go;
    }

    // ------------------------------------------------------------------ niveles

    static void CrearNivel(int numero)
    {
        var tema = Temas[numero - 1];
        var lineas = File.ReadAllText($"Assets/Niveles/nivel{numero}.txt").TrimEnd('\n').Split('\n');
        int alto = lineas.Length, ancho = lineas[0].Length;
        char Celda(int x, int y) => (x < 0 || x >= ancho || y < 0 || y >= alto) ? '.' : lineas[alto - 1 - y][x];
        bool EsSuelo(int x, int y) => Celda(x, y) == '#';

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Poner(pGestor, Vector3.zero);

        var gestorNivel = new GameObject("GestorNivel").AddComponent<GestorNivel>();
        Asignar(gestorNivel, "numeroNivel", numero);
        Asignar(gestorNivel, "nombreZona", tema.zona);

        // Grid con cuatro Tilemaps: suelo sólido, plataformas de un sentido, púas (trigger) y decoración.
        var grid = new GameObject("Grid").AddComponent<Grid>();
        var suelo = CrearTilemap(grid, "Suelo", 0);
        var plataformas = CrearTilemap(grid, "Plataformas", 0);
        var peligros = CrearTilemap(grid, "Peligros", 1);
        var decoracion = CrearTilemap(grid, "Decoracion", -1);

        var objetos = new GameObject("Objetos").transform;
        var enemigos = new GameObject("Enemigos").transform;
        Vector3 inicioJugador = new Vector3(2.5f, 4.5f, 0);

        for (int y = 0; y < alto; y++)
        for (int x = 0; x < ancho; x++)
        {
            var celda = new Vector3Int(x, y, 0);
            var centro = new Vector3(x + 0.5f, y + 0.5f, 0);
            switch (Celda(x, y))
            {
                case '#':
                    int id;
                    if (EsSuelo(x, y + 1)) id = tema.relleno;
                    else
                    {
                        bool izq = EsSuelo(x - 1, y), der = EsSuelo(x + 1, y);
                        id = izq && der ? tema.superficie[2] : izq ? tema.superficie[3] : der ? tema.superficie[1] : tema.superficie[0];
                    }
                    suelo.SetTile(celda, TileAsset(id, UnityEngine.Tilemaps.Tile.ColliderType.Grid));
                    break;
                case '=':
                    bool pi = Celda(x - 1, y) == '=', pd = Celda(x + 1, y) == '=';
                    int idP = pi && pd ? 49 : pi ? 50 : pd ? 48 : 47;
                    plataformas.SetTile(celda, TileAsset(idP, UnityEngine.Tilemaps.Tile.ColliderType.Grid));
                    break;
                case '^':
                    peligros.SetTile(celda, TileAsset(68, UnityEngine.Tilemaps.Tile.ColliderType.Sprite));
                    break;
                case 'p': decoracion.SetTile(celda, TileAsset(tema.planta, UnityEngine.Tilemaps.Tile.ColliderType.None)); break;
                case 't': decoracion.SetTile(celda, TileAsset(tema.arbol, UnityEngine.Tilemaps.Tile.ColliderType.None)); break;
                case 's': decoracion.SetTile(celda, TileAsset(85, UnityEngine.Tilemaps.Tile.ColliderType.None)); break;
                case 'C': Poner(pCristal, centro, objetos).name = $"Cristal ({x},{y})"; break;
                case 'D': Poner(pPuerta, centro, objetos); break;
                case 'P': inicioJugador = centro + Vector3.up * 0.2f; break;
                case 'L': Poner(pLanzador, centro + Vector3.up * 0.15f, enemigos); break;
                case 'E':
                    var e = Poner(pEnemigo, centro, enemigos);
                    // La patrulla llega hasta donde termina el suelo o empieza una pared.
                    int a = x, b = x;
                    while (EsSuelo(a - 1, y - 1) && !EsSuelo(a - 1, y)) a--;
                    while (EsSuelo(b + 1, y - 1) && !EsSuelo(b + 1, y)) b++;
                    e.GetComponent<EnemigoPatrulla>().ConfigurarLimites(a + 0.5f, b + 0.5f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(e.GetComponent<EnemigoPatrulla>());
                    break;
            }
        }

        // Colisiones: el suelo usa un CompositeCollider2D para fundir los tiles en una sola forma.
        AgregarColision(suelo, false, false);
        AgregarColision(plataformas, false, true);
        var colPuas = peligros.gameObject.AddComponent<TilemapCollider2D>();
        colPuas.isTrigger = true;
        peligros.gameObject.AddComponent<Peligro>();

        var jugador = Poner(pJugador, inicioJugador);

        // Fondo con parallax: tres franjas de sprites en modo Tiled.
        var fondo = new GameObject("Fondo").transform;
        FranjaFondo(fondo, Fondo(tema.fondoCielo), ancho + 60, 24, 7f + 12f);
        FranjaFondo(fondo, Fondo(tema.fondoColinas), ancho + 60, 4, 5f);
        FranjaFondo(fondo, Fondo(tema.fondoSuelo), ancho + 60, 12, 3f - 6f);
        fondo.position = new Vector3(ancho * 0.5f - 10f, 0, 0);

        var camara = CrearCamara(tema.colorCamara, 6.5f);
        var seguir = camara.gameObject.AddComponent<CamaraSeguimiento>();
        Asignar(seguir, "objetivo", jugador.transform);
        Asignar(seguir, "limiteMinimo", new Vector2(0, 0));
        Asignar(seguir, "limiteMaximo", new Vector2(ancho, alto));
        Asignar(seguir, "fondo", fondo);

        CrearHUD();
        EditorSceneManager.SaveScene(escena, $"{CarpetaEscenas}/Nivel{numero}.unity");
    }

    static Tilemap CrearTilemap(Grid grid, string nombre, int orden)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(grid.transform, false);
        var tm = go.AddComponent<Tilemap>();
        go.AddComponent<TilemapRenderer>().sortingOrder = orden;
        return tm;
    }

    static void AgregarColision(Tilemap tm, bool trigger, bool unSentido)
    {
        var go = tm.gameObject;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var col = go.AddComponent<TilemapCollider2D>();
        col.compositeOperation = Collider2D.CompositeOperation.Merge;
        var comp = go.AddComponent<CompositeCollider2D>();
        comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
        comp.isTrigger = trigger;
        if (unSentido)
        {
            // Plataformas que se atraviesan desde abajo.
            comp.usedByEffector = true;
            var ef = go.AddComponent<PlatformEffector2D>();
            ef.useOneWay = true;
            ef.surfaceArc = 160f;
        }
    }

    static void FranjaFondo(Transform padre, Sprite sprite, float ancho, float alto, float centroY)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(0, centroY, 0);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(ancho, alto);
        sr.sortingOrder = -10;
    }

    static Camera CrearCamara(Color color, float tamano)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        var c = go.AddComponent<Camera>();
        c.orthographic = true;
        c.orthographicSize = tamano;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = color;
        go.transform.position = new Vector3(0, 0, -10);
        go.AddComponent<AudioListener>();
        return c;
    }

    // ------------------------------------------------------------------ interfaz

    static Canvas CrearCanvas()
    {
        var go = new GameObject("Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var esc = go.AddComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1280, 720);
        esc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static void CrearEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    static RectTransform Rect(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    static Text Texto(string nombre, Transform padre, string contenido, int tam, Vector2 ancla, Vector2 pos, Vector2 caja,
        TextAnchor alineacion, Color color, bool contorno = true)
    {
        var rt = Rect(nombre, padre, ancla, pos, caja);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.fontSize = tam;
        t.text = contenido;
        t.alignment = alineacion;
        t.color = color;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.1f;
        if (contorno)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.1f, 0.1f, 0.2f, 0.9f);
            o.effectDistance = new Vector2(2, -2);
        }
        return t;
    }

    static Image Imagen(string nombre, Transform padre, Sprite sprite, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
    {
        var rt = Rect(nombre, padre, ancla, pos, tam);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = sprite != null;
        return img;
    }

    static Button Boton(string nombre, Transform padre, string etiqueta, Vector2 ancla, Vector2 pos, UnityAction accion, Color color)
    {
        var img = Imagen(nombre, padre, null, ancla, pos, new Vector2(340, 64), color);
        var b = img.gameObject.AddComponent<Button>();
        var colores = b.colors;
        colores.highlightedColor = new Color(1f, 1f, 0.8f);
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colores;
        Texto("Texto", img.transform, etiqueta, 28, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 64),
            TextAnchor.MiddleCenter, Color.white).rectTransform.sizeDelta = new Vector2(340, 64);
        // Evento de UI: OnClick queda conectado como "listener persistente" (visible en el Inspector).
        UnityEventTools.AddPersistentListener(b.onClick, accion);
        return b;
    }

    static void CrearHUD()
    {
        var canvas = CrearCanvas().transform;
        canvas.name = "HUD";
        var barra = Imagen("Barra", canvas, null, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1280, 70), new Color(0.08f, 0.1f, 0.2f, 0.65f));
        barra.rectTransform.anchorMin = new Vector2(0, 1);
        barra.rectTransform.anchorMax = new Vector2(1, 1);
        barra.rectTransform.sizeDelta = new Vector2(0, 70);

        var nivel = Texto("Nivel", canvas, "Nivel 1/3", 26, new Vector2(0, 1), new Vector2(20, -18), new Vector2(420, 40), TextAnchor.UpperLeft, Color.white);
        var iconos = new Object[3];
        for (int i = 0; i < 3; i++)
            iconos[i] = Imagen($"Cristal{i + 1}", canvas, Tile(67), new Vector2(0.5f, 1), new Vector2(-70 + i * 50, -12), new Vector2(46, 46), Color.white);
        var cristales = Texto("Cristales", canvas, "0/3", 30, new Vector2(0.5f, 1), new Vector2(150, -16), new Vector2(110, 40), TextAnchor.UpperLeft, new Color(0.7f, 0.9f, 1f));
        var tiempo = Texto("Tiempo", canvas, "Tiempo 0:00", 22, new Vector2(1, 1), new Vector2(-190, -22), new Vector2(200, 40), TextAnchor.UpperRight, Color.white);
        var vidas = new Object[3];
        for (int i = 0; i < 3; i++)
            vidas[i] = Imagen($"Vida{i + 1}", canvas, Tile(44), new Vector2(1, 1), new Vector2(-122 + i * 46, -14), new Vector2(42, 42), Color.white);
        var mensaje = Texto("Mensaje", canvas, "", 30, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1100, 50), TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.6f));

        var hud = canvas.gameObject.AddComponent<HUD>();
        Asignar(hud, "textoNivel", nivel);
        Asignar(hud, "textoCristales", cristales);
        Asignar(hud, "textoTiempo", tiempo);
        Asignar(hud, "textoMensaje", mensaje);
        AsignarLista(hud, "iconosCristal", iconos);
        AsignarLista(hud, "iconosVida", vidas);
        Asignar(hud, "spriteVidaLlena", Tile(44));
        Asignar(hud, "spriteVidaVacia", Tile(46));
    }

    // ------------------------------------------------------------------ pantallas

    const string TextoInstrucciones =
        "Eres Nova, una astronauta varada en un planeta extraño. En cada uno de los 3 niveles " +
        "recupera los 3 cristales de energía: al reunirlos se abre la puerta de salida. ¡Llega a ella para escapar!\n\n" +
        "Moverse: A / D o flechas   ·   Saltar: Espacio, W o flecha arriba   ·   Menú: Esc\n\n" +
        "Evita las púas, los robots taladro y sus bolas de púas. A los robots azules puedes aplastarlos " +
        "cayéndoles encima. Tienes 3 vidas: si pierdes una, el nivel vuelve a empezar.";

    const string TextoCreditos =
        "CRÉDITOS\n\n" +
        "Programación y diseño de niveles: Fernando Guerra\n\n" +
        "Arte: \"Pixel Platformer\" de Kenney (kenney.nl) - CC0\n" +
        "Sonidos: \"Interface Sounds\" e \"Impact Sounds\" de Kenney - CC0\n" +
        "Tipografía: \"Kenney Fonts\" de Kenney - CC0\n\n" +
        "Hecho con Unity 6 (6000.6.0f1)";

    static void CrearEscenaInicio()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Poner(pGestor, Vector3.zero);
        var cam = CrearCamara(Temas[0].colorCamara, 6.5f);
        cam.transform.position = new Vector3(0, 6.5f, -10);
        var fondo = new GameObject("Fondo").transform;
        FranjaFondo(fondo, Fondo(Temas[0].fondoCielo), 40, 24, 19f);
        FranjaFondo(fondo, Fondo(Temas[0].fondoColinas), 40, 4, 5f);
        FranjaFondo(fondo, Fondo(Temas[0].fondoSuelo), 40, 12, -3f);
        CrearEventSystem();

        var canvas = CrearCanvas().transform;
        var menu = canvas.gameObject.AddComponent<MenuInicio>();
        Texto("Titulo", canvas, "RECUPERAR Y ESCAPAR", 64, new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(1200, 90), TextAnchor.MiddleCenter, Color.white);
        Texto("Subtitulo", canvas, "Los cristales de Nova", 30, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1200, 50), TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.6f));
        Imagen("Nova", canvas, Personaje(0), new Vector2(0.5f, 1), new Vector2(-520, -40), new Vector2(110, 110), Color.white);
        Imagen("CristalTitulo", canvas, Tile(67), new Vector2(0.5f, 1), new Vector2(520, -50), new Vector2(90, 90), Color.white);

        var panelInstr = Imagen("PanelInstrucciones", canvas, null, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1120, 360), new Color(0.08f, 0.1f, 0.2f, 0.8f));
        Texto("Instrucciones", panelInstr.transform, TextoInstrucciones, 20, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060, 330), TextAnchor.MiddleCenter, Color.white, false);
        var panelCred = Imagen("PanelCreditos", canvas, null, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1120, 360), new Color(0.08f, 0.1f, 0.2f, 0.85f));
        Texto("Creditos", panelCred.transform, TextoCreditos, 20, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060, 330), TextAnchor.MiddleCenter, Color.white, false);

        var verde = new Color(0.2f, 0.65f, 0.35f);
        var azul = new Color(0.25f, 0.4f, 0.75f);
        Boton("BotonJugar", canvas, "Jugar (Enter)", new Vector2(0.5f, 0), new Vector2(-370, 30), menu.Jugar, verde);
        Boton("BotonCreditos", canvas, "Créditos", new Vector2(0.5f, 0), new Vector2(0, 30), menu.AlternarCreditos, azul);
        Boton("BotonSalir", canvas, "Salir", new Vector2(0.5f, 0), new Vector2(370, 30), menu.Salir, new Color(0.6f, 0.3f, 0.3f));

        Asignar(menu, "panelInstrucciones", panelInstr.gameObject);
        Asignar(menu, "panelCreditos", panelCred.gameObject);
        Asignar(menu, "sonidoClic", Sonido("clic"));
        EditorSceneManager.SaveScene(escena, $"{CarpetaEscenas}/Inicio.unity");
    }

    static void CrearPantallaFinal(bool victoria)
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Poner(pGestor, Vector3.zero);
        var tema = victoria ? Temas[0] : Temas[2];
        var cam = CrearCamara(victoria ? tema.colorCamara : new Color32(40, 30, 50, 255), 6.5f);
        cam.transform.position = new Vector3(0, 6.5f, -10);
        if (victoria)
        {
            var fondo = new GameObject("Fondo").transform;
            FranjaFondo(fondo, Fondo(tema.fondoCielo), 40, 24, 19f);
            FranjaFondo(fondo, Fondo(tema.fondoColinas), 40, 4, 5f);
            FranjaFondo(fondo, Fondo(tema.fondoSuelo), 40, 12, -3f);
        }
        CrearEventSystem();

        var canvas = CrearCanvas().transform;
        var pantalla = canvas.gameObject.AddComponent<PantallaFinal>();
        Texto("Titulo", canvas, victoria ? "¡ESCAPASTE!" : "SIN VIDAS", 80, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1200, 110),
            TextAnchor.MiddleCenter, victoria ? Color.white : new Color(1f, 0.45f, 0.45f));
        Imagen("Icono", canvas, victoria ? Personaje(0) : Tile(46), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(120, 120), Color.white);
        var detalle = Texto("Detalle", canvas, "", 28, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1100, 110), TextAnchor.MiddleCenter, Color.white);
        Boton("BotonReiniciar", canvas, "Jugar de nuevo (R)", new Vector2(0.5f, 0), new Vector2(-190, 70), pantalla.JugarDeNuevo, new Color(0.2f, 0.65f, 0.35f));
        Boton("BotonMenu", canvas, "Menú (Esc)", new Vector2(0.5f, 0), new Vector2(190, 70), pantalla.IrAlMenu, new Color(0.25f, 0.4f, 0.75f));

        Asignar(pantalla, "esVictoria", victoria);
        Asignar(pantalla, "textoDetalle", detalle);
        Asignar(pantalla, "sonidoResultado", Sonido(victoria ? "victoria" : "derrota"));
        Asignar(pantalla, "sonidoClic", Sonido("clic"));
        EditorSceneManager.SaveScene(escena, $"{CarpetaEscenas}/{(victoria ? "Victoria" : "Derrota")}.unity");
    }

    // ------------------------------------------------------------------ utilidades

    /// <summary>Asigna un campo [SerializeField] privado, como se haría arrastrando en el Inspector.</summary>
    static void Asignar(Object objeto, string campo, object valor)
    {
        var so = new SerializedObject(objeto);
        var p = so.FindProperty(campo);
        if (p == null) { Debug.LogError($"Constructor: {objeto.GetType().Name} no tiene el campo {campo}"); return; }
        switch (valor)
        {
            case Object o: p.objectReferenceValue = o; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Vector2 v: p.vector2Value = v; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AsignarLista(Object objeto, string campo, Object[] valores)
    {
        var so = new SerializedObject(objeto);
        var p = so.FindProperty(campo);
        p.arraySize = valores.Length;
        for (int i = 0; i < valores.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
