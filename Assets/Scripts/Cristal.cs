using UnityEngine;

/// <summary>
/// SCRIPT DE RECOLECCIÓN. Objeto clave del nivel (cristal de energía).
/// Al entrar el jugador en su trigger (OnTriggerEnter2D):
///   1. se marca como recogido para que no vuelva a contar,
///   2. avisa a GestorNivel (que actualiza el HUD y, con el último, abre la salida),
///   3. instancia el prefab de destello (Instantiate) y reproduce un sonido,
///   4. se desactiva.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Cristal : MonoBehaviour
{
    [SerializeField] private GameObject prefabDestello;   // efecto que se crea al recoger
    [SerializeField] private AudioClip sonidoRecoger;
    [SerializeField] private float amplitudFlotar = 0.12f;

    private bool recogido;          // garantiza que cada cristal cuente una sola vez
    private Vector3 posicionInicial;

    private void Start()
    {
        posicionInicial = transform.position;
    }

    private void Update()
    {
        // Pequeña animación de flotación para que se note que es recogible.
        transform.position = posicionInicial + Vector3.up * Mathf.Sin(Time.time * 3f) * amplitudFlotar;
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (recogido || !otro.CompareTag("Player")) return;
        recogido = true;

        if (GestorNivel.Instancia != null) GestorNivel.Instancia.RegistrarCristal();
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoRecoger);

        // Instanciación durante la partida: un destello que sube y se desvanece.
        if (prefabDestello != null) Instantiate(prefabDestello, transform.position, Quaternion.identity);

        gameObject.SetActive(false);
    }
}
