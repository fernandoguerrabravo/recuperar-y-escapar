using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz durante la partida: nivel, cristales (íconos + "1/3"), vidas (corazones), tiempo
/// y un mensaje temporal en la parte inferior.
/// Se suscribe al evento ProgresoCambiado de GestorNivel para actualizarse solo cuando hay cambios.
/// </summary>
public class HUD : MonoBehaviour
{
    private static HUD instancia;

    [SerializeField] private Text textoNivel;
    [SerializeField] private Text textoCristales;
    [SerializeField] private Text textoTiempo;
    [SerializeField] private Text textoMensaje;
    [SerializeField] private Image[] iconosCristal;
    [SerializeField] private Image[] iconosVida;
    [SerializeField] private Sprite spriteVidaLlena;
    [SerializeField] private Sprite spriteVidaVacia;

    private float mensajeHasta;

    private void Awake()
    {
        instancia = this;
        textoMensaje.text = "";
    }

    private void Start()
    {
        var nivel = GestorNivel.Instancia;
        if (nivel != null)
        {
            nivel.ProgresoCambiado += ActualizarCristales;
            textoNivel.text = $"Nivel {nivel.NumeroNivel}/{GestorPartida.TotalNiveles} · {nivel.NombreZona}";
            ActualizarCristales(nivel.CristalesRecogidos, nivel.CristalesTotales);
            Mostrar($"Recupera los {nivel.CristalesTotales} cristales y escapa por la puerta", 3.5f);
        }
        ActualizarVidas();
    }

    private void OnDestroy()
    {
        if (GestorNivel.Instancia != null) GestorNivel.Instancia.ProgresoCambiado -= ActualizarCristales;
        if (instancia == this) instancia = null;
    }

    private void Update()
    {
        if (GestorPartida.Instancia != null)
            textoTiempo.text = "Tiempo " + GestorPartida.FormatearTiempo(GestorPartida.Instancia.TiempoPartida);
        if (Time.time > mensajeHasta) textoMensaje.text = "";

        // Esc abandona la partida y vuelve al menú de inicio.
        if (Input.GetKeyDown(KeyCode.Escape) && GestorPartida.Instancia != null) GestorPartida.Instancia.IrAlMenu();
    }

    private void ActualizarCristales(int recogidos, int total)
    {
        textoCristales.text = $"{recogidos}/{total}";
        // Ícono a color = recogido; gris translúcido = pendiente.
        for (int i = 0; i < iconosCristal.Length; i++)
        {
            iconosCristal[i].gameObject.SetActive(i < total);
            iconosCristal[i].color = i < recogidos ? Color.white : new Color(0.2f, 0.2f, 0.3f, 0.6f);
        }
    }

    private void ActualizarVidas()
    {
        int vidas = GestorPartida.Instancia != null ? GestorPartida.Instancia.Vidas : iconosVida.Length;
        for (int i = 0; i < iconosVida.Length; i++)
            iconosVida[i].sprite = i < vidas ? spriteVidaLlena : spriteVidaVacia;
    }

    /// <summary>Muestra un mensaje temporal. Lo usan Puerta, Jugador y el propio HUD.</summary>
    public static void Mostrar(string mensaje, float segundos)
    {
        if (instancia == null) return;
        instancia.textoMensaje.text = mensaje;
        instancia.mensajeHasta = Time.time + segundos;
    }
}
