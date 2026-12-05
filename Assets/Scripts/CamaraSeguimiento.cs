using UnityEngine;

/// <summary>
/// Cámara que sigue al jugador con suavizado, sin salirse de los bordes del nivel.
/// También mueve el fondo con efecto parallax (se desplaza más lento que la cámara).
/// </summary>
public class CamaraSeguimiento : MonoBehaviour
{
    [SerializeField] private Transform objetivo;
    [SerializeField] private float suavizado = 6f;
    [SerializeField] private Vector2 limiteMinimo;   // esquina inferior izquierda del nivel
    [SerializeField] private Vector2 limiteMaximo;   // esquina superior derecha del nivel
    [SerializeField] private Transform fondo;
    [SerializeField] private float factorParallax = 0.6f;

    private Camera camara;
    private float fondoXInicial;

    private void Awake()
    {
        camara = GetComponent<Camera>();
        if (fondo != null) fondoXInicial = fondo.position.x;
    }

    private void Start()
    {
        if (objetivo != null) transform.position = Limitar(objetivo.position);
    }

    private void LateUpdate()
    {
        if (objetivo == null) return;
        Vector3 destino = Limitar(objetivo.position + Vector3.up * 1.5f);
        transform.position = Vector3.Lerp(transform.position, destino, suavizado * Time.deltaTime);

        if (fondo != null)
        {
            var p = fondo.position;
            p.x = fondoXInicial + transform.position.x * factorParallax;
            fondo.position = p;
        }
    }

    private Vector3 Limitar(Vector3 punto)
    {
        float medioAlto = camara.orthographicSize;
        float medioAncho = medioAlto * camara.aspect;
        float x = Mathf.Clamp(punto.x, limiteMinimo.x + medioAncho, Mathf.Max(limiteMinimo.x + medioAncho, limiteMaximo.x - medioAncho));
        float y = Mathf.Clamp(punto.y, limiteMinimo.y + medioAlto, Mathf.Max(limiteMinimo.y + medioAlto, limiteMaximo.y - medioAlto));
        return new Vector3(x, y, -10f);
    }
}
