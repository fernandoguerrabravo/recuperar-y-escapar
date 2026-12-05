using UnityEngine;

/// <summary>
/// Enemigo que patrulla entre dos límites horizontales (calculados al armar el nivel).
/// Usa un Rigidbody2D cinemático: se mueve con MovePosition y no le afecta la gravedad.
/// El daño lo aplica el componente Peligro del mismo objeto.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemigoPatrulla : MonoBehaviour
{
    [SerializeField] private float velocidad = 2f;
    [SerializeField] private float limiteIzquierdo;
    [SerializeField] private float limiteDerecho;
    [SerializeField] private Sprite[] cuadros;        // animación simple de dos cuadros

    private Rigidbody2D cuerpo;
    private SpriteRenderer dibujo;
    private int direccion = -1;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        dibujo = GetComponent<SpriteRenderer>();
    }

    private void FixedUpdate()
    {
        Vector2 pos = cuerpo.position;
        pos.x += direccion * velocidad * Time.fixedDeltaTime;

        // Da la vuelta al llegar a un límite.
        if (pos.x <= limiteIzquierdo) { pos.x = limiteIzquierdo; direccion = 1; }
        else if (pos.x >= limiteDerecho) { pos.x = limiteDerecho; direccion = -1; }

        cuerpo.MovePosition(pos);
        dibujo.flipX = direccion > 0;
        if (cuadros != null && cuadros.Length > 1)
            dibujo.sprite = cuadros[(int)(Time.time * 4f) % cuadros.Length];
    }

    /// <summary>Lo usa el constructor de niveles para fijar la zona de patrulla.</summary>
    public void ConfigurarLimites(float izquierdo, float derecho)
    {
        limiteIzquierdo = izquierdo;
        limiteDerecho = derecho;
    }
}
