using UnityEngine;

/// <summary>
/// Cualquier cosa que daña al jugador: púas (Tilemap con trigger), enemigos y bolas de púas.
/// Funciona con triggers (OnTriggerEnter2D) y con colisiones físicas (OnCollisionEnter2D).
/// Si "sePuedePisar" está activo y el jugador cae encima, el peligro se destruye y el jugador rebota.
/// </summary>
public class Peligro : MonoBehaviour
{
    [SerializeField] private bool sePuedePisar;
    [SerializeField] private AudioClip sonidoPisado;

    private void OnTriggerEnter2D(Collider2D otro)
    {
        Tocar(otro.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D colision)
    {
        Tocar(colision.gameObject);
    }

    private void Tocar(GameObject otro)
    {
        if (!otro.CompareTag("Player")) return;
        var jugador = otro.GetComponent<Jugador>();
        if (jugador == null || jugador.EstaMuerto) return;

        // ¿El jugador viene cayendo desde arriba? Entonces aplasta al enemigo.
        var cuerpoJugador = otro.GetComponent<Rigidbody2D>();
        bool desdeArriba = otro.transform.position.y > transform.position.y + 0.5f && cuerpoJugador.linearVelocity.y <= 0.5f;
        if (sePuedePisar && desdeArriba)
        {
            jugador.Rebotar();
            if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoPisado);
            Destroy(gameObject);
            return;
        }

        jugador.Morir(name);
    }
}
