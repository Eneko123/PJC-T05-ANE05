using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Stopwatch = System.Diagnostics.Stopwatch;

/// <summary>
/// Ejercicio 5: detector de amenazas. Mismo cálculo con un for secuencial y con Parallel.For.
/// Cada cálculo completo se ejecuta desde un Task.Run y se mide su duración interna,
/// de modo que la medición no bloquea el hilo principal (el cubo sigue girando).
/// </summary>
public class Ejercicio5 : MonoBehaviour
{
    [Header("Tamaños a comparar")]
    [SerializeField] private int posicionesPocas = 10_000;
    [SerializeField] private int posicionesMuchas = 2_000_000;

    [Header("Parámetros del cálculo")]
    [SerializeField] private int puntosPeligrosos = 32;
    [SerializeField] private int repeticiones = 5;
    [SerializeField] private int semilla = 12345;

    [Header("Salida (opcional)")]
    [SerializeField] private TMP_Text textoEstado;

    private bool ejecutando;

    // Acción "_05" del Input System (PlayerInput en modo Send Messages)
    private void On_05(InputValue value)
    {
        if (value.isPressed)
        {
            Debug.Log("Boton 5 presionado");
            Iniciar();
        }
    }

    // Se puede enlazar también al onClick de un botón de la UI
    public void Iniciar()
    {
        if (ejecutando) return;
        _ = EjecutarAsync();
    }

    private async Task EjecutarAsync()
    {
        ejecutando = true;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[Ej5] Puntos peligrosos: {puntosPeligrosos} | Núcleos lógicos: {System.Environment.ProcessorCount} | " +
                          $"Hilos máx. Parallel.For: {Amenazas.Opciones.MaxDegreeOfParallelism} | Repeticiones: {repeticiones}");
            Mostrar("Calculando...");

            await ProbarTamano("PEQUEÑO", posicionesPocas, sb);
            await ProbarTamano("GRANDE", posicionesMuchas, sb);

            // Tras cada await volvemos al hilo principal (contexto de sincronización de Unity)
            Debug.Log(sb.ToString());
            Mostrar(sb.ToString());
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            ejecutando = false;
        }
    }

    private async Task ProbarTamano(string etiqueta, int posiciones, StringBuilder sb)
    {
        // Copiamos a locales: las lambdas de Task.Run no deben leer campos del MonoBehaviour
        int n = Mathf.Max(1, posiciones);
        int pel = puntosPeligrosos;
        int sem = semilla;
        int rep = Mathf.Max(1, repeticiones);

        Mostrar($"{etiqueta}: generando {n:N0} posiciones...");
        DatosAmenazas datos = await Task.Run(() => Amenazas.Generar(n, pel, sem));

        // Arrays de salida reservados antes de empezar (uno por versión, para poder compararlos)
        var salidaSec = new float[n];
        var salidaPar = new float[n];

        // Calentamiento (JIT y arranque de hilos del pool); no se mide
        Mostrar($"{etiqueta}: calentamiento...");
        await Task.Run(() =>
        {
            Amenazas.CalcularSecuencial(datos, salidaSec);
            Amenazas.CalcularParalelo(datos, salidaPar);
        });

        double sumSec = 0, sumPar = 0;
        double minSec = double.MaxValue, minPar = double.MaxValue;

        for (int r = 0; r < rep; r++)
        {
            Mostrar($"{etiqueta}: medición {r + 1}/{rep}...");

            // Cada cálculo completo, desde su propio Task.Run; se mide la duración INTERNA
            double ts = await Task.Run(() => Medir(() => Amenazas.CalcularSecuencial(datos, salidaSec)));
            double tp = await Task.Run(() => Medir(() => Amenazas.CalcularParalelo(datos, salidaPar)));

            sumSec += ts;
            sumPar += tp;
            if (ts < minSec) minSec = ts;
            if (tp < minPar) minPar = tp;
        }

        float difMax = await Task.Run(() => Amenazas.DiferenciaMaxima(salidaSec, salidaPar));

        double mediaSec = sumSec / rep;
        double mediaPar = sumPar / rep;
        double aceleracion = mediaSec / mediaPar;

        sb.AppendLine();
        sb.AppendLine($"--- {etiqueta}: {n:N0} posiciones ---");
        sb.AppendLine($"Secuencial : media {mediaSec:F2} ms | mejor {minSec:F2} ms");
        sb.AppendLine($"Parallel.For: media {mediaPar:F2} ms | mejor {minPar:F2} ms");
        sb.AppendLine($"Aceleración: x{aceleracion:F2} -> {(aceleracion >= 1.2 ? "COMPENSA" : "NO compensa el coste de organizar el trabajo")}");
        sb.AppendLine($"Equivalencia: diferencia máxima entre resultados = {difMax:E2} -> {(difMax == 0f ? "IDÉNTICOS" : "diferencias de redondeo")}");
    }

    // Mide la duración de una acción (se ejecuta DENTRO del Task.Run)
    private static double Medir(System.Action accion)
    {
        var sw = Stopwatch.StartNew();
        accion();
        sw.Stop();
        return sw.Elapsed.TotalMilliseconds;
    }

    private void Mostrar(string texto)
    {
        if (textoEstado != null)
        {
            textoEstado.text = texto;
        }
    }
}