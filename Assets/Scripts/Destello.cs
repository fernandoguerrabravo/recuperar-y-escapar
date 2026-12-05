using UnityEngine;

/// <summary>
/// Efecto instanciado al recoger un cristal: sube, crece y se desvanece; luego se destruye.
/// </summary>
public class Destello : MonoBehaviour
{
    [SerializeField] private float duracion = 0.7f;
    [SerializeField] private float velocidadSubida = 2.5f;

    private SpriteRenderer dibujo;
    private float tiempo;

    private void Awake()
    {
        dibujo = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        tiempo += Time.deltaTime;
        float t = tiempo / duracion;
        transform.position += Vector3.up * velocidadSubida * Time.deltaTime;
        transform.localScale = Vector3.one * (1f + t);
        var color = dibujo.color;
        color.a = 1f - t;
        dibujo.color = color;
        if (t >= 1f) Destroy(gameObject);
    }
}
