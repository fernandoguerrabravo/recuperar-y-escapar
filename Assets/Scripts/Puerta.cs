using System.Collections;
using UnityEngine;

/// <summary>
/// Salida del nivel. Empieza cerrada con un candado. Escucha el evento SalidaHabilitada de GestorNivel:
/// al reunir los cristales quita el candado, levanta la bandera y suena.
/// Al tocarla el jugador (OnTriggerEnter2D):
///   - cerrada: muestra cuántos cristales faltan y suena un error;
///   - abierta: congela al jugador y, tras una pausa breve, pasa al siguiente nivel.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Puerta : MonoBehaviour
{
    [SerializeField] private GameObject candado;      // se oculta al abrir
    [SerializeField] private GameObject bandera;      // aparece al abrir
    [SerializeField] private SpriteRenderer[] partesPuerta;
    [SerializeField] private AudioClip sonidoAbrir;
    [SerializeField] private AudioClip sonidoCerrada;
    [SerializeField] private AudioClip sonidoSalir;

    private bool abierta;
    private bool saliendo;
    private float proximoAvisoCerrada;

    private void Start()
    {
        // La suscripción se hace en Start porque GestorNivel se configura en Awake.
        if (GestorNivel.Instancia != null)
        {
            GestorNivel.Instancia.SalidaHabilitada += Abrir;
            if (GestorNivel.Instancia.CristalesTotales == 0) Abrir();
        }
        candado.SetActive(true);
        bandera.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GestorNivel.Instancia != null) GestorNivel.Instancia.SalidaHabilitada -= Abrir;
    }

    private void Abrir()
    {
        if (abierta) return;
        abierta = true;
        candado.SetActive(false);
        bandera.SetActive(true);
        foreach (var parte in partesPuerta) parte.color = new Color(0.75f, 1f, 0.75f);
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoAbrir);
        HUD.Mostrar("¡Salida abierta! Vuelve a la puerta", 3f);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (!otro.CompareTag("Player") || saliendo) return;
        var jugador = otro.GetComponent<Jugador>();
        if (jugador == null || jugador.EstaMuerto) return;

        if (!abierta)
        {
            // Evita repetir el aviso en cada roce.
            if (Time.time < proximoAvisoCerrada) return;
            proximoAvisoCerrada = Time.time + 1.5f;
            int faltan = GestorNivel.Instancia.CristalesTotales - GestorNivel.Instancia.CristalesRecogidos;
            HUD.Mostrar($"Salida bloqueada: faltan {faltan} cristal{(faltan == 1 ? "" : "es")}", 2.5f);
            if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoCerrada);
            return;
        }

        StartCoroutine(Salir(jugador));
    }

    private IEnumerator Salir(Jugador jugador)
    {
        saliendo = true;
        jugador.Congelar();
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoSalir);
        HUD.Mostrar("¡Nivel completado!", 2f);
        yield return new WaitForSeconds(1.2f);
        GestorPartida.Instancia.CompletarNivel();
    }
}
