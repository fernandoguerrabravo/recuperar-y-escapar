using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// PRUEBA AUTOMÁTICA (no participa en el juego normal). Solo se activa al abrir el build con el
/// argumento -prueba, por ejemplo:
///   RecuperarYEscapar.app/Contents/MacOS/Recuperar\ y\ Escapar -prueba [-captura carpeta]
/// Juega con entrada simulada (mueve y salta al personaje; no lo teletransporta salvo atasco) y
/// comprueba las pruebas de la pauta: salida bloqueada, cristales que cuentan una vez, victoria,
/// reinicio, derrota y reinicio. Escribe cada verificación en el log con el prefijo [prueba].
/// Va en silencio (AudioListener.volume = 0).
/// </summary>
public class PilotoPrueba : MonoBehaviour
{
    private bool detalle = Environment.GetCommandLineArgs().Contains("-detalle");
    private string motivo = "";
    private bool retroceder;
    private int verificaciones, fallas, atascos, cargasEscena, erroresConsola;
    private string carpetaCapturas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Activar()
    {
        var args = Environment.GetCommandLineArgs();
        if (!args.Contains("-prueba")) return;
        var go = new GameObject("PilotoPrueba");
        DontDestroyOnLoad(go);
        var piloto = go.AddComponent<PilotoPrueba>();
        int i = Array.IndexOf(args, "-captura");
        if (i >= 0 && i + 1 < args.Length) piloto.carpetaCapturas = args[i + 1];
    }

    private void Awake()
    {
        AudioListener.volume = 0f;
        SceneManager.sceneLoaded += (s, m) => { cargasEscena++; Log($"escena cargada: {s.name}"); };
        Application.logMessageReceived += (msg, pila, tipo) =>
        {
            if (tipo == LogType.Error || tipo == LogType.Exception || tipo == LogType.Assert)
            {
                erroresConsola++;
                Debug.Log("[prueba] ERROR EN CONSOLA: " + msg);
            }
        };
    }

    private void Update()
    {
        // Seguro: si la prueba se cuelga, termina igual a los 15 minutos.
        if (Time.realtimeSinceStartup > 900f)
        {
            Log("RESULTADO: FALLA — la prueba superó los 15 minutos");
            Application.Quit();
        }
    }

    private IEnumerator Start()
    {
        float t0 = Time.realtimeSinceStartup;
        if (carpetaCapturas != null) Directory.CreateDirectory(carpetaCapturas);
        Log("inicio de la prueba");
        yield return EsperarEscena("Inicio");
        yield return new WaitForSeconds(1f);
        yield return Capturar("01_inicio");
        Comprobar(FindObjects<GestorPartida>() == 1, "un solo GestorPartida en el menú");

        // ---------------- Partida 1: ganar los tres niveles
        FindAnyObjectByType<MenuInicio>().Jugar();
        for (int n = 1; n <= GestorPartida.TotalNiveles; n++)
        {
            yield return EsperarEscena("Nivel" + n);
            yield return JugarNivel(n);
            if (SceneManager.GetActiveScene().name == "Derrota")
            {
                Comprobar(false, "la partida ganadora terminó en derrota (el piloto perdió las 3 vidas)");
                Log($"RESULTADO: FALLA — {verificaciones} verificaciones, {fallas} fallas");
                Application.Quit();
                yield break;
            }
        }
        yield return EsperarEscena("Victoria");
        yield return new WaitForSeconds(1f);
        yield return Capturar("07_victoria");
        var g = GestorPartida.Instancia;
        Log($"victoria con tiempo de juego {GestorPartida.FormatearTiempo(g.TiempoPartida)} y {g.Vidas} vidas");
        Comprobar(g.TiempoPartida > 60f, "la partida dura más de un minuto (tiempo real de juego)");

        // ---------------- Ganar y repetir
        FindAnyObjectByType<PantallaFinal>().JugarDeNuevo();
        yield return EsperarEscena("Nivel1");
        yield return new WaitForSeconds(0.5f);
        ComprobarEstadoInicial("tras ganar y repetir");

        // ---------------- Partida 2: recoger dos cristales, perder y repetir
        var cristales = Cristales();
        for (int i = 0; i < 2; i++)
        {
            var c = cristales.OrderBy(x => x.transform.position.x).First(x => x.gameObject.activeSelf);
            yield return IrA(() => c.transform.position, () => !c.gameObject.activeSelf, true, 40f);
        }
        Comprobar(GestorNivel.Instancia.CristalesRecogidos == 2, "llevo 2 cristales antes de perder");
        yield return Capturar("08_dos_cristales");
        for (int vida = 3; vida >= 1; vida--)
        {
            // Camina a propósito hacia las púas (sin esquivarlas).
            var puas = GameObject.Find("Peligros").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            Vector3 destino = PrimeraPua(puas);
            int cargas = cargasEscena;
            yield return IrA(() => destino, () => cargasEscena != cargas || Jugador().EstaMuerto, false, 30f);
            if (vida == 3) yield return Capturar("09_dano");
            yield return new WaitUntil(() => cargasEscena != cargas);
            yield return new WaitForSeconds(0.5f);
            if (vida > 1)
            {
                Comprobar(SceneManager.GetActiveScene().name == "Nivel1", $"tras perder una vida sigo en Nivel1 (vidas {GestorPartida.Instancia.Vidas})");
                Comprobar(GestorPartida.Instancia.Vidas == vida - 1, $"quedan {vida - 1} vidas");
                Comprobar(GestorNivel.Instancia.CristalesRecogidos == 0 && Cristales().All(c => c.gameObject.activeSelf),
                    "al perder una vida el nivel vuelve a 0/3 con los 3 cristales disponibles");
            }
        }
        yield return EsperarEscena("Derrota");
        yield return new WaitForSeconds(1f);
        Comprobar(GestorPartida.Instancia.Vidas == 0, "derrota con 0 vidas");
        yield return Capturar("10_derrota");

        // ---------------- Reiniciar tras perder
        FindAnyObjectByType<PantallaFinal>().JugarDeNuevo();
        yield return EsperarEscena("Nivel1");
        yield return new WaitForSeconds(0.5f);
        ComprobarEstadoInicial("tras perder y repetir");
        yield return Capturar("11_reinicio");

        Log($"RESULTADO: {(fallas == 0 && erroresConsola == 0 ? "OK" : "FALLA")} — {verificaciones} verificaciones, " +
            $"{fallas} fallas, {atascos} atascos, {erroresConsola} errores de consola, {Time.realtimeSinceStartup - t0:0}s");
        Application.Quit();
    }

    // Juega un nivel completo: prueba la salida cerrada, recoge los cristales y sale.
    private IEnumerator JugarNivel(int n)
    {
        int intentos = 0;
        while (true)
        {
            intentos++;
            yield return new WaitForSeconds(0.5f);
            int cargas = cargasEscena;
            var nivel = GestorNivel.Instancia;
            var puerta = FindAnyObjectByType<Puerta>();
            Comprobar(nivel.CristalesTotales == 3 && nivel.CristalesRecogidos == 0, $"Nivel{n}: empieza con 0/3 cristales");
            if (n == 1 && intentos == 1) yield return Capturar("02_nivel1");

            // Prueba 1: intentar salir con cristales pendientes.
            if (n == 1 && intentos == 1)
            {
                yield return IrA(() => puerta.transform.position, () => false, true, 30f, 0.3f);
                yield return new WaitForSeconds(0.3f);
                Comprobar(SceneManager.GetActiveScene().name == "Nivel1" && !nivel.SalidaAbierta,
                    "con cristales pendientes la salida sigue bloqueada");
                yield return Capturar("03_salida_bloqueada");
            }

            // Prueba 2: recoger los cristales (siempre el más cercano). Cada recogida debe sumar exactamente 1.
            bool murio = false;
            while (!murio && Cristales().Any(c => c.gameObject.activeSelf))
            {
                var pendientes = Cristales().Where(c => c.gameObject.activeSelf).ToList();
                var jugador = Jugador().transform.position;
                var c = pendientes.OrderBy(x => Mathf.Abs(x.transform.position.x - jugador.x)).First();
                int antes = nivel.CristalesRecogidos;
                yield return IrA(() => c.transform.position, () => !c.gameObject.activeSelf, true, 45f);
                if (cargasEscena != cargas) { murio = true; break; }
                int despues = nivel.CristalesRecogidos;
                Comprobar(despues == 3 - Cristales().Count(x => x.gameObject.activeSelf),
                    $"Nivel{n}: el contador coincide con los cristales recogidos ({despues}/3, sin dobles conteos)");
                if (n == 1 && antes == 0) yield return Capturar("04_primer_cristal");
            }
            if (murio)
            {
                yield return null;
                if (SceneManager.GetActiveScene().name == "Derrota") yield break;
                Log($"Nivel{n}: perdí una vida, repito el nivel");
                continue;
            }
            Comprobar(nivel.SalidaAbierta, $"Nivel{n}: con 3/3 la salida está abierta");
            if (n == 1) yield return Capturar("05_salida_abierta");

            // Volver a la puerta y salir.
            yield return IrA(() => puerta.transform.position, () => cargasEscena != cargas, true, 60f, 0.3f);
            // Espera a que cambie la escena (salida o vida perdida).
            float espera = Time.time + 5f;
            while (cargasEscena == cargas && Time.time < espera) yield return null;
            if (cargasEscena != cargas) yield return null;
            if (SceneManager.GetActiveScene().name == "Derrota") yield break;
            if (SceneManager.GetActiveScene().name == "Nivel" + n)
            {
                Log($"Nivel{n}: perdí una vida volviendo a la puerta, repito el nivel");
                continue;
            }
            if (n == 3) yield return Capturar("06_nivel3");
            Log($"Nivel{n}: completado (intentos {intentos}, vidas {GestorPartida.Instancia.Vidas})");
            yield break;
        }
    }

    // ---------------------------------------------------------------- navegación con entrada simulada

    private IEnumerator IrA(Func<Vector3> destino, Func<bool> listo, bool esquivar, float limite, float tolerancia = 0.25f)
    {
        var j = Jugador();
        if (j == null) yield break;
        j.usarEntradaSimulada = true;
        int cargas = cargasEscena;
        float inicio = Time.time;
        float ultimoAvance = Time.time;
        float mejorDistancia = float.MaxValue;
        while (!listo() && cargasEscena == cargas && j != null && !j.EstaMuerto)
        {
            Vector3 p = j.transform.position;
            Vector3 d = destino();
            float dx = d.x - p.x, dy = d.y - p.y;
            if (Mathf.Abs(dx) < tolerancia && Mathf.Abs(dy) < 1.5f && j.EnSuelo)
            {
                j.horizontalSimulado = 0;
                yield return new WaitForSeconds(0.2f);
                if (listo() || Mathf.Abs(dy) < 1.5f) break;
            }
            float dir = Mathf.Abs(dx) < tolerancia ? 0 : Mathf.Sign(dx);
            j.horizontalSimulado = dir;
            retroceder = false;
            if (j.EnSuelo && dir != 0 && DebeSaltar(p, dir, dx, dy, esquivar))
            {
                j.saltoSimulado = true;
                if (detalle) Log($"salto en {p} motivo {motivo} vel {j.GetComponent<Rigidbody2D>().linearVelocity}");
            }
            if (retroceder) j.horizontalSimulado = -dir;   // espera a que el salto sea seguro
            if (j.EnSuelo && dir == 0 && dy > 1.2f) j.saltoSimulado = true;
            if (j.EnSuelo && esquivar && BolaCerca(p)) j.saltoSimulado = true;

            float dist = Vector2.Distance(p, d);
            if (dist < mejorDistancia - 0.3f) { mejorDistancia = dist; ultimoAvance = Time.time; }
            if (Time.time - ultimoAvance > 8f || Time.time - inicio > limite)
            {
                // Atasco: se registra y se acerca al jugador al destino para que la prueba continúe.
                atascos++;
                Log($"ATASCO yendo a {d} desde {p}; se reubica al jugador");
                j.GetComponent<Rigidbody2D>().position = d + Vector3.up * 0.3f;
                ultimoAvance = Time.time;
                mejorDistancia = 0;
            }
            yield return null;
        }
        if (j != null) j.horizontalSimulado = 0;
    }

    private bool DebeSaltar(Vector3 p, float dir, float dx, float dy, bool esquivar)
    {
        var filtro = ContactFilter2D.noFilter;
        filtro.useTriggers = false;
        var resultados = new List<RaycastHit2D>();

        // Pared delante.
        if (Physics2D.Raycast(new Vector2(p.x, p.y - 0.4f), Vector2.right * dir, filtro, resultados, 0.9f) > 0 &&
            resultados.Any(r => r.collider.GetComponentInParent<Jugador>() == null && r.collider.GetComponent<Peligro>() == null)) { motivo = "pared"; return true; }

        // Hueco delante (se ignoran triggers como las púas).
        resultados.Clear();
        Physics2D.Raycast(new Vector2(p.x + dir * 0.9f, p.y), Vector2.down, filtro, resultados, 3.2f);
        bool haySuelo = resultados.Any(r => r.collider.GetComponentInParent<Jugador>() == null && r.collider.GetComponent<Peligro>() == null);
        if (!haySuelo && dy > -2f) { motivo = "hueco"; return true; }

        // Destino arriba y cerca.
        if (dy > 1.2f && dy < 6f && Mathf.Abs(dx) < 3.5f) { motivo = "destino arriba"; return true; }

        if (!esquivar) return false;
        // ¿Dónde caería un salto ahora? Si cae en un hueco, no conviene saltar sobre un peligro.
        resultados.Clear();
        Physics2D.Raycast(new Vector2(p.x + dir * 6.8f, p.y + 1f), Vector2.down, filtro, resultados, 6f);
        bool aterrizajeSeguro = resultados.Any(r => r.collider.GetComponentInParent<Jugador>() == null && r.collider.GetComponent<Peligro>() == null);
        // Peligros delante: púas, enemigos o bolas.
        foreach (var peligro in FindObjectsByType<Peligro>(FindObjectsInactive.Exclude))
        {
            if (peligro.GetComponent<UnityEngine.Tilemaps.Tilemap>() != null) continue;
            float ex = peligro.transform.position.x - p.x;
            float ey = peligro.transform.position.y - p.y;
            var rb = peligro.GetComponent<Rigidbody2D>();
            float acercamiento = rb != null && rb.bodyType == RigidbodyType2D.Dynamic ? -rb.linearVelocity.x * dir : 0f;
            float alcance = 1.6f + Mathf.Max(0, acercamiento) * 0.25f;
            if (ex * dir > 0 && ex * dir < alcance && Mathf.Abs(ey) < 1.2f)
            {
                if (!aterrizajeSeguro) { retroceder = true; return false; }
                motivo = "peligro " + peligro.name;
                return true;
            }
        }
        var puas = GameObject.Find("Peligros");
        if (puas != null)
        {
            var tm = puas.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            // Busca púas delante, también más abajo (al bajar de un escalón).
            for (float a = 0.6f; a <= 1.6f; a += 0.5f)
            for (float b = 0.3f; b <= 3.3f; b += 1f)
                if (tm.HasTile(tm.WorldToCell(new Vector3(p.x + dir * a, p.y - b, 0)))) { motivo = "púas"; return true; }
        }
        return false;
    }

    // Una bola de púas se acerca rodando: saltar aunque el jugador esté quieto.
    private static bool BolaCerca(Vector3 p)
    {
        foreach (var bola in FindObjectsByType<Proyectil>(FindObjectsInactive.Exclude))
        {
            float ex = bola.transform.position.x - p.x;
            var rb = bola.GetComponent<Rigidbody2D>();
            bool seAcerca = rb.linearVelocity.x * ex < 0;
            if (seAcerca && Mathf.Abs(ex) < 2.2f && Mathf.Abs(bola.transform.position.y - p.y) < 1.2f) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- utilidades

    private static Jugador Jugador() => FindAnyObjectByType<Jugador>();

    private static List<Cristal> Cristales() =>
        FindObjectsByType<Cristal>(FindObjectsInactive.Include).ToList();

    private static int FindObjects<T>() where T : UnityEngine.Object => FindObjectsByType<T>(FindObjectsInactive.Include).Length;

    private static Vector3 PrimeraPua(UnityEngine.Tilemaps.Tilemap tm)
    {
        var limites = tm.cellBounds;
        for (int x = limites.xMin; x < limites.xMax; x++)
        for (int y = limites.yMin; y < limites.yMax; y++)
            if (tm.HasTile(new Vector3Int(x, y, 0))) return tm.GetCellCenterWorld(new Vector3Int(x, y, 0));
        return Vector3.zero;
    }

    private void ComprobarEstadoInicial(string cuando)
    {
        var g = GestorPartida.Instancia;
        Comprobar(SceneManager.GetActiveScene().name == "Nivel1", $"{cuando}: vuelve al Nivel1");
        Comprobar(g.Vidas == g.VidasIniciales, $"{cuando}: vidas restablecidas a {g.VidasIniciales}");
        Comprobar(g.TiempoPartida < 2f, $"{cuando}: el tiempo vuelve a 0");
        Comprobar(GestorNivel.Instancia.CristalesRecogidos == 0, $"{cuando}: progreso 0/3");
        Comprobar(Cristales().Count == 3 && Cristales().All(c => c.gameObject.activeSelf), $"{cuando}: los 3 cristales están disponibles");
        Comprobar(FindObjects<GestorPartida>() == 1, $"{cuando}: no se duplican gestores");
        Comprobar(FindObjects<Puerta>() == 1 && FindObjects<Jugador>() == 1, $"{cuando}: no se duplican puerta ni jugador");
    }

    private IEnumerator EsperarEscena(string nombre)
    {
        float limite = Time.time + 60f;
        while (SceneManager.GetActiveScene().name != nombre && Time.time < limite) yield return null;
        Comprobar(SceneManager.GetActiveScene().name == nombre, $"se carga la escena {nombre}");
    }

    private IEnumerator Capturar(string nombre)
    {
        if (carpetaCapturas == null || Application.isBatchMode) yield break;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(carpetaCapturas, nombre + ".png"));
        yield return null;
    }

    private void Comprobar(bool condicion, string descripcion)
    {
        verificaciones++;
        if (!condicion) fallas++;
        Log((condicion ? "OK    " : "FALLA ") + descripcion);
    }

    private static void Log(string texto) => Debug.Log("[prueba] " + texto);
}
