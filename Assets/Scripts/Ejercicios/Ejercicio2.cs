using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Stopwatch = System.Diagnostics.Stopwatch;

/// <summary>
/// Ejercicio 2: el MISMO cálculo del ejercicio 1 (CalculoCarga), pero repartido en lotes
/// con IEnumerator + StartCoroutine + yield return null entre bloques.
/// Sigue ocurriendo en el hilo principal: no acelera el trabajo, solo lo reparte entre frames.
/// </summary>
public class Ejercicio2 : MonoBehaviour
{
    [Header("Carga (la misma que el ejercicio 1)")]
    [SerializeField] private int elementos = 1_000_000;
    [SerializeField] private int repeticiones = 1;

    [Header("Reparto por lotes (prueba 1000, 10000 y 50000)")]
    [SerializeField] private int tamanoLote = 10000;

    [Header("Salida (opcional)")]
    [SerializeField] private TMP_Text textoEstado;

    private Coroutine rutina;

    // Referencia secuencial (ejercicio 1), calculada una vez por configuración
    private bool referenciaValida;
    private int refElementos;
    private int refRepeticiones;
    private double referencia;
    private double tiempoReferenciaMs;

    // Acción "_02" del Input System (PlayerInput en modo Send Messages)
    private void On_02(InputValue value)
    {
        if (value.isPressed)
        {
            Debug.Log("Boton 2 presionado");
            Iniciar();
        }
    }

    // Se puede enlazar también al onClick de un botón de la UI
    public void Iniciar()
    {
        if (rutina != null)
        {
            Debug.Log("[Ej2] Ya hay un cálculo en curso.");
            return;
        }
        rutina = StartCoroutine(ProcesarPorLotes());
    }

    // Para cambiar el lote desde la UI (1000, 10000, 50000...)
    public void SetTamanoLote(int nuevoTamano)
    {
        tamanoLote = Mathf.Max(1, nuevoTamano);
    }

    private void OnDisable()
    {
        // Al desactivar el objeto Unity detiene sus corrutinas; liberamos la referencia
        rutina = null;
    }

    private IEnumerator ProcesarPorLotes()
    {
        int n = Mathf.Max(1, elementos);
        int rep = Mathf.Max(1, repeticiones);
        int lote = Mathf.Max(1, tamanoLote);

        // 1) Referencia secuencial en segundo plano (no bloquea el cubo ni cuenta en el tiempo medido)
        if (!referenciaValida || refElementos != n || refRepeticiones != rep)
        {
            Mostrar("Calculando referencia secuencial en segundo plano...");

            Task<(double suma, double ms)> tarea = Task.Run(() =>
            {
                var swRef = Stopwatch.StartNew();
                double r = CalculoCarga.ProcesarRango(0, n, rep, 0.0);
                swRef.Stop();
                return (r, swRef.Elapsed.TotalMilliseconds);
            });

            while (!tarea.IsCompleted)
            {
                yield return null;
            }

            if (tarea.IsFaulted)
            {
                Debug.LogException(tarea.Exception);
                rutina = null;
                yield break;
            }

            referencia = tarea.Result.suma;
            tiempoReferenciaMs = tarea.Result.ms;
            refElementos = n;
            refRepeticiones = rep;
            referenciaValida = true;
        }

        // 2) Versión por lotes
        Mostrar($"Procesando por lotes de {lote:N0}...");

        int frameInicio = Time.frameCount;
        int lotes = 0;
        double suma = 0.0;
        var sw = Stopwatch.StartNew();

        for (int inicio = 0; inicio < n; inicio += lote)
        {
            int fin = Mathf.Min(inicio + lote, n);
            suma = CalculoCarga.ProcesarRango(inicio, fin, rep, suma);
            lotes++;

            yield return null; // cede el frame: el cubo se sigue moviendo entre lote y lote
        }

        sw.Stop();
        int frames = Time.frameCount - frameInicio;

        // 3) Resultados
        bool coincide = suma == referencia;
        string informe =
            $"[Ej2] n={n:N0} | repeticiones={rep} | lote={lote:N0}\n" +
            $"Tiempo total: {sw.Elapsed.TotalMilliseconds:F0} ms | Frames usados: ~{frames} ({lotes} lotes)\n" +
            $"Resultado por lotes: {suma:F3}\n" +
            $"Referencia secuencial: {referencia:F3} ({tiempoReferenciaMs:F0} ms) -> " +
            (coincide ? "COINCIDE" : $"NO COINCIDE (dif = {System.Math.Abs(suma - referencia):E3})");

        Debug.Log(informe);
        Mostrar(informe);

        rutina = null;
    }

    private void Mostrar(string texto)
    {
        if (textoEstado != null)
        {
            textoEstado.text = texto;
        }
    }
}