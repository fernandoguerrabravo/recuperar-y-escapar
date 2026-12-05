using System.Collections;
using UnityEngine;

/// <summary>
/// Personaje controlable (astronauta). Usa física 2D:
///   - Rigidbody2D dinámico: la gravedad y las colisiones las resuelve el motor.
///   - CapsuleCollider2D con material sin fricción: no se queda pegado a las paredes.
/// Controles: A/D o flechas para moverse, Espacio/W/Flecha arriba para saltar.
/// El contacto con el suelo se detecta con OnCollisionStay2D mirando la normal del contacto.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Jugador : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float velocidad = 7f;
    [SerializeField] private float fuerzaSalto = 14f;
    [SerializeField] private float tiempoCoyote = 0.1f;      // margen para saltar justo al salir de un borde
    [SerializeField] private float limiteCaida = -4f;        // bajo esta altura se pierde una vida

    [Header("Animación (cuadros)")]
    [SerializeField] private Sprite spriteQuieto;
    [SerializeField] private Sprite spritePaso;

    [Header("Sonidos")]
    [SerializeField] private AudioClip sonidoSalto;
    [SerializeField] private AudioClip sonidoDano;

    // Entrada simulada: la usa solo la prueba automática (PilotoPrueba) en vez del teclado.
    [HideInInspector] public bool usarEntradaSimulada;
    [HideInInspector] public float horizontalSimulado;
    [HideInInspector] public bool saltoSimulado;

    public bool EstaMuerto { get; private set; }
    public bool EnSuelo => Time.time - ultimoTiempoEnSuelo <= tiempoCoyote;

    private Rigidbody2D cuerpo;
    private SpriteRenderer dibujo;
    private float entradaHorizontal;
    private bool pedirSalto;
    private bool congelado;
    private float ultimoTiempoEnSuelo = -10f;
    private float tiempoAnimacion;

    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody2D>();
        dibujo = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (EstaMuerto || congelado) return;

        // 1) Leer la entrada (teclado o prueba automática).
        if (usarEntradaSimulada)
        {
            entradaHorizontal = horizontalSimulado;
            if (saltoSimulado) { pedirSalto = true; saltoSimulado = false; }
        }
        else
        {
            entradaHorizontal = Input.GetAxisRaw("Horizontal");
            if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                pedirSalto = true;
        }

        // 2) Caer al vacío también es derrota (pierde una vida).
        if (transform.position.y < limiteCaida) Morir("caída al vacío");

        Animar();
    }

    private void FixedUpdate()
    {
        if (EstaMuerto || congelado) return;

        // Movimiento horizontal directo sobre la velocidad; la vertical la maneja la gravedad.
        cuerpo.linearVelocity = new Vector2(entradaHorizontal * velocidad, cuerpo.linearVelocity.y);

        if (pedirSalto)
        {
            if (EnSuelo)
            {
                cuerpo.linearVelocity = new Vector2(cuerpo.linearVelocity.x, fuerzaSalto);
                ultimoTiempoEnSuelo = -10f; // evita doble salto con el margen coyote
                if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoSalto, 0.6f);
            }
            pedirSalto = false;
        }
    }

    // Evento de colisión: si algún contacto empuja hacia arriba, estamos pisando algo.
    private void OnCollisionStay2D(Collision2D colision)
    {
        for (int i = 0; i < colision.contactCount; i++)
        {
            if (colision.GetContact(i).normal.y > 0.6f)
            {
                ultimoTiempoEnSuelo = Time.time;
                return;
            }
        }
    }

    /// <summary>Rebote al pisar un enemigo.</summary>
    public void Rebotar()
    {
        cuerpo.linearVelocity = new Vector2(cuerpo.linearVelocity.x, fuerzaSalto * 0.7f);
    }

    /// <summary>Detiene al jugador (al cruzar la salida).</summary>
    public void Congelar()
    {
        congelado = true;
        cuerpo.linearVelocity = Vector2.zero;
        cuerpo.bodyType = RigidbodyType2D.Kinematic;
    }

    /// <summary>Lo llaman los peligros y la caída. Ejecuta la animación de derrota y descuenta una vida.</summary>
    public void Morir(string causa = "caída")
    {
        if (EstaMuerto || congelado) return;
        Debug.Log($"[juego] el jugador recibe daño: {causa} en {transform.position}");
        EstaMuerto = true;
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoDano);
        StartCoroutine(SecuenciaMuerte());
    }

    private IEnumerator SecuenciaMuerte()
    {
        // Consecuencia visible: se pone rojo, salta hacia arriba y cae atravesando el escenario.
        dibujo.color = new Color(1f, 0.4f, 0.4f);
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        cuerpo.linearVelocity = new Vector2(0f, 10f);
        HUD.Mostrar("¡Auch! Pierdes una vida", 1.5f);
        yield return new WaitForSeconds(1.2f);
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.PerderVida();
    }

    private void Animar()
    {
        // Mira hacia donde camina.
        if (entradaHorizontal > 0.01f) dibujo.flipX = false;
        else if (entradaHorizontal < -0.01f) dibujo.flipX = true;

        // Alterna dos cuadros mientras camina en el suelo.
        bool caminando = Mathf.Abs(entradaHorizontal) > 0.01f && EnSuelo;
        if (caminando)
        {
            tiempoAnimacion += Time.deltaTime;
            dibujo.sprite = (tiempoAnimacion % 0.3f) < 0.15f ? spriteQuieto : spritePaso;
        }
        else
        {
            tiempoAnimacion = 0f;
            dibujo.sprite = EnSuelo ? spriteQuieto : spritePaso;
        }
    }
}
