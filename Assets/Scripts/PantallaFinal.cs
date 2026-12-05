using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pantallas de Victoria y Derrota. Muestran el resultado y ofrecen:
///   - "Jugar de nuevo" (o tecla R / Enter): GestorPartida.ReiniciarPartida(), que restablece todo.
///   - "Menú" (o Esc): vuelve a la pantalla de inicio.
/// </summary>
public class PantallaFinal : MonoBehaviour
{
    [SerializeField] private bool esVictoria;
    [SerializeField] private Text textoDetalle;
    [SerializeField] private AudioClip sonidoResultado;
    [SerializeField] private AudioClip sonidoClic;

    private void Start()
    {
        var gestor = GestorPartida.Instancia;
        if (gestor == null) return;
        gestor.Reproducir(sonidoResultado);
        textoDetalle.text = esVictoria
            ? $"Recuperaste los cristales de los {GestorPartida.TotalNiveles} niveles\nTiempo: {GestorPartida.FormatearTiempo(gestor.TiempoPartida)}   Vidas restantes: {gestor.Vidas}"
            : $"Te quedaste sin vidas en el nivel {gestor.NivelActual}\nTiempo: {GestorPartida.FormatearTiempo(gestor.TiempoPartida)}";
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) JugarDeNuevo();
        else if (Input.GetKeyDown(KeyCode.Escape)) IrAlMenu();
    }

    public void JugarDeNuevo()
    {
        GestorPartida.Instancia.Reproducir(sonidoClic);
        GestorPartida.Instancia.ReiniciarPartida();
    }

    public void IrAlMenu()
    {
        GestorPartida.Instancia.Reproducir(sonidoClic);
        GestorPartida.Instancia.IrAlMenu();
    }
}
