using System;
using UnityEngine;

/// <summary>
/// Lleva el progreso de UN nivel: cuántos cristales hay y cuántos se recogieron.
/// Publica dos eventos C#:
///   ProgresoCambiado(recogidos, total) -> lo escucha el HUD para actualizar el contador.
///   SalidaHabilitada()                 -> lo escucha la Puerta para abrirse.
/// </summary>
public class GestorNivel : MonoBehaviour
{
    public static GestorNivel Instancia { get; private set; }

    [SerializeField] private int numeroNivel = 1;
    [SerializeField] private string nombreZona = "Pradera";

    public event Action<int, int> ProgresoCambiado;
    public event Action SalidaHabilitada;

    public int NumeroNivel => numeroNivel;
    public string NombreZona => nombreZona;
    public int CristalesTotales { get; private set; }
    public int CristalesRecogidos { get; private set; }
    public bool SalidaAbierta => CristalesRecogidos >= CristalesTotales;

    private void Awake()
    {
        Instancia = this;
        // Cuenta los cristales que hay en la escena (el nivel puede tener más o menos de tres).
        CristalesTotales = FindObjectsByType<Cristal>(FindObjectsInactive.Exclude).Length;
        CristalesRecogidos = 0;
    }

    private void Start()
    {
        if (GestorPartida.Instancia != null) GestorPartida.Instancia.RegistrarInicioNivel(numeroNivel);
        ProgresoCambiado?.Invoke(CristalesRecogidos, CristalesTotales);
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    /// <summary>
    /// Lo llama cada Cristal UNA sola vez al ser recogido (el propio cristal evita la repetición).
    /// </summary>
    public void RegistrarCristal()
    {
        if (CristalesRecogidos >= CristalesTotales) return; // nunca supera el total
        CristalesRecogidos++;
        ProgresoCambiado?.Invoke(CristalesRecogidos, CristalesTotales);

        // Condición de la salida: se habilita al reunir todos los cristales.
        if (CristalesRecogidos == CristalesTotales) SalidaHabilitada?.Invoke();
    }
}
