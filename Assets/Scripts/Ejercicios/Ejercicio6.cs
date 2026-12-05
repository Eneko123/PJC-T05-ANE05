using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Stopwatch = System.Diagnostics.Stopwatch;

/// <summary>
/// Ejercicio 6: contar cuántas posiciones superan un umbral de riesgo.
/// 1) for secuencial (valor correcto)
/// 2) Parallel.For con contador++ (condición de carrera: resultado incorrecto e intermitente)
/// 3) Corrección con Interlocked.Increment
/// 4) Corrección con resultados parciales por hilo + suma final
/// Todo se ejecuta en segundo plano para que el cubo siga girando.
/// </summary>
public class Ejercicio6 : MonoBehaviour
{
    [Header("Datos (los mismos del ejercicio 5)")]
    [SerializeField] private int posiciones = 2_000_000;
    [SerializeField] private int puntosPeligrosos = 32;
    [SerializeField] private int semilla = 12345;

    [Header("Umbral")]
    [Tooltip("Si está activo, el umbral es la media del riesgo (así aproximadamente la mitad de las posiciones lo supera).")]
    [SerializeField] private bool umbralAutomatico = true;
    [SerializeField] private float umbralManual = 0.5f;

    [Header("Condición de carrera")]
    [SerializeField] private int ejecucionesConCarrera = 10;

    [Header("Salida (opcional)")]
    [SerializeField] private TMP_Text textoEstado;

    private bool ejecutando;

    // Acción "_06" del Input System (PlayerInput en modo Send Messages)
    private void On_06(InputValue value)
    {
        if (value.isPressed)
        {
            Debug.Log("Boton 6 presionado");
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
            Mostrar("Calculando...");

            int n = Mathf.Max(1, posiciones);
            int pel = puntosPeligrosos;
            int sem = semilla;
            bool auto = umbralAutomatico;
            float manual = umbralManual;
            int veces = Mathf.Max(1, ejecucionesConCarrera);

            string informe = await Task.Run(() => Probar(n, pel, sem, auto, manual, veces));

            Debug.Log(informe);
            Mostrar(informe);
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

    // Se ejecuta en un hilo secundario: solo trabaja con arrays y números
    private static string Probar(int n, int pel, int sem, bool auto, float manual, int veces)
    {
        // Valores de riesgo del ejercicio 5
        DatosAmenazas datos = Amenazas.Generar(n, pel, sem);
        var riesgo = new float[n];
        Amenazas.CalcularSecuencial(datos, riesgo);

        float umbral = auto ? Amenazas.Media(riesgo) : manual;

        // 1) Recuento correcto (secuencial)
        double msSec = Medir(() => CuentaSecuencial(riesgo, umbral), 5, out int correcto);

        // 2) Parallel.For con contador++ SIN sincronizar
        var conCarrera = new int[veces];
        int erroneas = 0;
        int minimo = int.MaxValue;
        int maximo = int.MinValue;
        for (int k = 0; k < veces; k++)
        {
            int valor = CuentaConCarrera(riesgo, umbral);
            conCarrera[k] = valor;
            if (valor != correcto) erroneas++;
            if (valor < minimo) minimo = valor;
            if (valor > maximo) maximo = valor;
        }

        // 3) Corrección con Interlocked.Increment
        double msInter = Medir(() => CuentaInterlocked(riesgo, umbral), 5, out int resInter);

        // 4) Corrección con resultados parciales por hilo
        double msParc = Medir(() => CuentaParciales(riesgo, umbral), 5, out int resParc);

        var sb = new StringBuilder();
        sb.AppendLine($"[Ej6] {n:N0} posiciones | umbral = {umbral:F4} ({(auto ? "media del riesgo" : "manual")})");
        sb.AppendLine($"Correcto (for secuencial): {correcto:N0}  ({msSec:F2} ms)");
        sb.AppendLine($"contador++ en Parallel.For ({veces} ejecuciones): {string.Join(", ", conCarrera)}");
        sb.AppendLine($"   -> incorrectas: {erroneas}/{veces} | rango {minimo:N0} .. {maximo:N0} | se pierden hasta {correcto - minimo:N0} incrementos");
        sb.AppendLine($"Interlocked.Increment : {resInter:N0}  ({msInter:F2} ms)  {(resInter == correcto ? "OK" : "ERROR")}");
        sb.AppendLine($"Parciales por hilo    : {resParc:N0}  ({msParc:F2} ms)  {(resParc == correcto ? "OK" : "ERROR")}");
        return sb.ToString();
    }

    private static int CuentaSecuencial(float[] riesgo, float umbral)
    {
        int contador = 0;
        for (int i = 0; i < riesgo.Length; i++)
        {
            if (riesgo[i] > umbral) contador++;
        }
        return contador;
    }

    // ERROR A PROPÓSITO: contador++ es leer-modificar-escribir y NO es atómico.
    // Dos hilos pueden leer el mismo valor y uno de los incrementos se pierde.
    private static int CuentaConCarrera(float[] riesgo, float umbral)
    {
        int contador = 0;
        Parallel.For(0, riesgo.Length, Amenazas.Opciones, i =>
        {
            if (riesgo[i] > umbral)
            {
                contador++;
            }
        });
        return contador;
    }

    // Corrección 1: incremento atómico. Correcto, pero todos los hilos se pelean por la misma variable.
    private static int CuentaInterlocked(float[] riesgo, float umbral)
    {
        int contador = 0;
        Parallel.For(0, riesgo.Length, Amenazas.Opciones, i =>
        {
            if (riesgo[i] > umbral)
            {
                Interlocked.Increment(ref contador);
            }
        });
        return contador;
    }

    // Corrección 2: cada hilo cuenta en SU variable local y solo hace una suma atómica al terminar.
    private static int CuentaParciales(float[] riesgo, float umbral)
    {
        int total = 0;
        Parallel.For<int>(0, riesgo.Length, Amenazas.Opciones,
            () => 0,                                                            // parcial inicial de cada hilo
            (i, estado, parcial) => riesgo[i] > umbral ? parcial + 1 : parcial, // sin compartir nada
            parcial => Interlocked.Add(ref total, parcial));                    // una sola suma atómica por hilo
        return total;
    }

    // Ejecuta varias veces y devuelve el mejor tiempo (reduce el ruido de la primera ejecución)
    private static double Medir(System.Func<int> cuenta, int repeticiones, out int resultado)
    {
        double mejor = double.MaxValue;
        resultado = 0;
        for (int r = 0; r < repeticiones; r++)
        {
            var sw = Stopwatch.StartNew();
            resultado = cuenta();
            sw.Stop();
            mejor = System.Math.Min(mejor, sw.Elapsed.TotalMilliseconds);
        }
        return mejor;
    }

    private void Mostrar(string texto)
    {
        if (textoEstado != null)
        {
            textoEstado.text = texto;
        }
    }
}