using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gestor de la partida completa (vidas, nivel actual, tiempo y sonidos).
/// Es un "singleton": existe uno solo y sobrevive a los cambios de escena con DontDestroyOnLoad.
/// Cada escena trae una copia del prefab GestorPartida; si ya hay uno vivo, la copia nueva se destruye
/// en Awake. Así, al ganar o perder y volver a jugar, nunca quedan gestores duplicados.
///
/// REINICIO: ReiniciarPartida() deja vidas, nivel y tiempo en sus valores iniciales y carga el Nivel 1.
/// Como el nivel se carga desde cero, sus cristales, enemigos y la puerta vuelven a su estado original.
/// </summary>
public class GestorPartida : MonoBehaviour
{
    // Acceso global al único gestor (lo usan Jugador, Puerta, HUD, menús...).
    public static GestorPartida Instancia { get; private set; }

    // Nombres de las escenas (deben coincidir con Build Settings).
    public const string EscenaInicio = "Inicio";
    public const string EscenaVictoria = "Victoria";
    public const string EscenaDerrota = "Derrota";
    public const int TotalNiveles = 3;

    [Header("Reglas")]
    [SerializeField] private int vidasIniciales = 3;

    [Header("Audio")]
    [SerializeField] private AudioSource fuenteSonidos;

    // Estado de la partida (se restablece en ReiniciarPartida).
    public int Vidas { get; private set; }
    public int NivelActual { get; private set; } = 1;
    public float TiempoPartida { get; private set; }
    public int VidasIniciales => vidasIniciales;

    // El cronómetro solo corre mientras se juega un nivel.
    private bool cronometroActivo;

    // Evita dos cambios de escena seguidos (por ejemplo, perder y ganar en el mismo instante):
    // mientras se carga una escena se ignora cualquier otra transición.
    private bool cambiandoEscena;

    private void Awake()
    {
        // Evita duplicados: si ya existe un gestor, esta copia sobra.
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        DontDestroyOnLoad(gameObject);
        Vidas = vidasIniciales;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    private void OnDestroy()
    {
        if (Instancia == this) SceneManager.sceneLoaded -= AlCargarEscena;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        cambiandoEscena = false;
    }

    /// <summary>Carga una escena solo si no hay otra transición en curso.</summary>
    private bool CambiarEscena(string nombre)
    {
        if (cambiandoEscena) return false;
        cambiandoEscena = true;
        SceneManager.LoadScene(nombre);
        return true;
    }

    private void Update()
    {
        if (cronometroActivo) TiempoPartida += Time.deltaTime;
    }

    /// <summary>Comienza una partida nueva desde el Nivel 1 con todo restablecido.</summary>
    public void ReiniciarPartida()
    {
        cambiandoEscena = false;
        Vidas = vidasIniciales;
        NivelActual = 1;
        TiempoPartida = 0f;
        cronometroActivo = false;
        Time.timeScale = 1f;
        CargarNivel(NivelActual);
    }

    /// <summary>Lo llama GestorNivel al empezar un nivel (también sirve si se prueba una escena suelta).</summary>
    public void RegistrarInicioNivel(int numeroNivel)
    {
        NivelActual = numeroNivel;
        cronometroActivo = true;
    }

    /// <summary>El jugador perdió una vida: se repite el nivel o, sin vidas, se pierde la partida.</summary>
    public void PerderVida()
    {
        if (cambiandoEscena) return; // ya se está saliendo del nivel
        Vidas--;
        Debug.Log($"[juego] se pierde una vida en el nivel {NivelActual}; quedan {Vidas}");
        if (Vidas <= 0)
        {
            cronometroActivo = false;
            CambiarEscena(EscenaDerrota);
        }
        else
        {
            // Recargar la escena restablece los cristales y peligros del nivel.
            CargarNivel(NivelActual);
        }
    }

    /// <summary>El jugador cruzó la salida habilitada: pasa al siguiente nivel o gana.</summary>
    public void CompletarNivel()
    {
        if (cambiandoEscena) return; // ya se está cambiando de escena
        Debug.Log($"[juego] nivel {NivelActual} completado con {Vidas} vidas");
        if (NivelActual >= TotalNiveles)
        {
            cronometroActivo = false;
            CambiarEscena(EscenaVictoria);
        }
        else
        {
            NivelActual++;
            CargarNivel(NivelActual);
        }
    }

    public void IrAlMenu()
    {
        cronometroActivo = false;
        cambiandoEscena = false;
        Time.timeScale = 1f;
        CambiarEscena(EscenaInicio);
    }

    private void CargarNivel(int numero)
    {
        CambiarEscena("Nivel" + numero);
    }

    /// <summary>Reproduce un efecto de sonido. La fuente vive en el gestor, así no se corta al cambiar de escena.</summary>
    public void Reproducir(AudioClip clip, float volumen = 1f)
    {
        if (clip != null && fuenteSonidos != null) fuenteSonidos.PlayOneShot(clip, volumen);
    }

    /// <summary>Formatea segundos como m:ss para el HUD y la pantalla de victoria.</summary>
    public static string FormatearTiempo(float segundos)
    {
        int total = Mathf.FloorToInt(segundos);
        return $"{total / 60}:{total % 60:00}";
    }
}
