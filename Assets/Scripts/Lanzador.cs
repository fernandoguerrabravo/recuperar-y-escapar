using UnityEngine;

/// <summary>
/// SCRIPT DE INSTANCIACIÓN. Robot que dispara bolas de púas cada cierto tiempo.
/// Usa Instantiate(prefabProyectil, ...) en plena partida y le da velocidad inicial al Rigidbody2D
/// del clon. Solo dispara si el jugador está cerca y delante, para no llenar el nivel de proyectiles.
/// Cada bola se destruye sola (ver Proyectil.cs).
/// </summary>
public class Lanzador : MonoBehaviour
{
    [SerializeField] private GameObject prefabProyectil;   // prefab "BolaPinchos"
    [SerializeField] private Transform puntoDisparo;
    [SerializeField] private float intervalo = 3f;
    [SerializeField] private float velocidadDisparo = 4.5f;
    [SerializeField] private float distanciaActivacion = 16f;
    [SerializeField] private int direccion = -1;          // -1 dispara a la izquierda, 1 a la derecha
    [SerializeField] private AudioClip sonidoDisparo;

    private float temporizador;
    private Transform jugador;

    private void Start()
    {
        var objetoJugador = GameObject.FindGameObjectWithTag("Player");
        if (objetoJugador != null) jugador = objetoJugador.transform;
        temporizador = intervalo * 0.5f;
        GetComponent<SpriteRenderer>().flipX = direccion > 0;
    }

    private void Update()
    {
        if (jugador == null) return;
        if (Vector2.Distance(jugador.position, transform.position) > distanciaActivacion) return;
        // Solo dispara hacia donde mira: si el jugador ya pasó por detrás, no lo ataca.
        bool jugadorDelante = (jugador.position.x - transform.position.x) * direccion > 0f;
        if (!jugadorDelante) return;

        temporizador -= Time.deltaTime;
        if (temporizador <= 0f)
        {
            temporizador = intervalo;
            Disparar();
        }
    }

    private void Disparar()
    {
        // Crea un clon del prefab en el punto de disparo.
        GameObject bola = Instantiate(prefabProyectil, puntoDisparo.position, Quaternion.identity);
        bola.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(direccion * velocidadDisparo, 2f);
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoDisparo, 0.35f);
    }
}
