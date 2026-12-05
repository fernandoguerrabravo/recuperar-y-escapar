using UnityEngine;

/// <summary>
/// Bola de púas creada por el Lanzador. Rueda con su Rigidbody2D y se destruye sola
/// después de unos segundos o si cae fuera del nivel, para no acumular objetos.
/// </summary>
public class Proyectil : MonoBehaviour
{
    [SerializeField] private float vida = 6f;
    [SerializeField] private float velocidadGiro = 360f;

    private Rigidbody2D cuerpo;

    private void Start()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        Destroy(gameObject, vida);
    }

    private void Update()
    {
        // Gira según su sentido de avance (solo visual).
        transform.Rotate(0f, 0f, -Mathf.Sign(cuerpo.linearVelocity.x) * velocidadGiro * Time.deltaTime);
        if (transform.position.y < -6f) Destroy(gameObject);
    }
}
