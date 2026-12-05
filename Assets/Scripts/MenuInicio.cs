using UnityEngine;

/// <summary>
/// Pantalla de inicio: título, instrucciones y botones Jugar, Créditos y Salir.
/// Los botones llaman a estas funciones mediante su evento OnClick (eventos de UI).
/// Enter también inicia la partida.
/// </summary>
public class MenuInicio : MonoBehaviour
{
    [SerializeField] private GameObject panelInstrucciones;
    [SerializeField] private GameObject panelCreditos;
    [SerializeField] private AudioClip sonidoClic;

    private void Start()
    {
        panelInstrucciones.SetActive(true);
        panelCreditos.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Jugar();
    }

    public void Jugar()
    {
        Clic();
        GestorPartida.Instancia.ReiniciarPartida();
    }

    public void AlternarCreditos()
    {
        Clic();
        bool verCreditos = !panelCreditos.activeSelf;
        panelCreditos.SetActive(verCreditos);
        panelInstrucciones.SetActive(!verCreditos);
    }

    public void Salir()
    {
        Clic();
        Application.Quit();
    }

    private void Clic()
    {
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.Reproducir(sonidoClic);
    }
}
