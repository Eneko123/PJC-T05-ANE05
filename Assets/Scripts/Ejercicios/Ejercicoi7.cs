using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Stopwatch = System.Diagnostics.Stopwatch;

/// <summary>
/// Ejercicio 7: cancelación cooperativa.
/// El jugador cambia los parámetros de generación de un mapa antes de que acabe el cálculo anterior.
/// Cada petición nueva cancela la anterior (CancellationTokenSource) y solo se muestra el
/// resultado de la ÚLTIMA petición (identificador de petición).
/// </summary>
public class Ejercicoi7 : MonoBehaviour
{
    [Header("Mapa")]
    [Tooltip("Lado del mapa. Con 2000 cada petición tarda en torno a 1 s; súbelo si tu PC es rápido.")]
    [SerializeField] private int lado = 2000;

    [Header("Ráfaga (simula al jugador cambiando parámetros sin parar)")]
    [SerializeField] private bool rafagaAlPulsar = true;
    [SerializeField] private int peticionesRafaga = 5;
    [SerializeField] private float intervaloRafaga = 0.15f;

    [Header("Salida (opcional)")]
    [SerializeField] private TMP_Text textoEstado;

    private readonly struct ParametrosMapa
    {
        public readonly int semilla;
        public readonly int lado;
        public readonly int octavas;

        public ParametrosMapa(int semilla, int lado, int octavas)
        {
            this.semilla = semilla;
            this.lado = lado;
            this.octavas = octavas;
        }

        public override string ToString() => $"semilla={semilla}, octavas={octavas}";
    }

    private readonly struct ResultadoMapa
    {
        public readonly float alturaMedia;

        public ResultadoMapa(float alturaMedia)
        {
            this.alturaMedia = alturaMedia;
        }
    }

    private CancellationTokenSource ctsActual;
    private int ultimaPeticion; // identificador de la petición más reciente

    // Acción "_07" del Input System (PlayerInput en modo Send Messages)
    private void On_07(InputValue value)
    {
        if (value.isPressed)
        {
            Debug.Log("Boton 7 presionado");
            if (rafagaAlPulsar) Rafaga();
            else Pedir();
        }
    }

    // Una petición con parámetros aleatorios (enlazable a un botón de la UI)
    public void Pedir()
    {
        var parametros = new ParametrosMapa(
            UnityEngine.Random.Range(0, 10000),
            Mathf.Max(1, lado),
            UnityEngine.Random.Range(3, 7));

        _ = GenerarAsync(parametros);
    }

    // Varias peticiones seguidas: solo debe sobrevivir el resultado de la última
    public void Rafaga()
    {
        StartCoroutine(RafagaRutina());
    }

    private IEnumerator RafagaRutina()
    {
        for (int i = 0; i < peticionesRafaga; i++)
        {
            Pedir();
            yield return new WaitForSeconds(intervaloRafaga);
        }
    }

    private void OnDestroy()
    {
        ctsActual?.Cancel();
    }

    // Todo el control de errores está dentro: al lanzarla con "_ =" ninguna excepción se pierde en silencio
    private async Task GenerarAsync(ParametrosMapa p)
    {
        // 1) Cancela la petición anterior (si sigue en marcha) y registra la nueva
        ctsActual?.Cancel();
        var miCts = new CancellationTokenSource();
        ctsActual = miCts;
        CancellationToken token = miCts.Token;
        int miId = ++ultimaPeticion;

        Mostrar($"Petición #{miId} calculando ({p})...");
        Debug.Log($"[Ej7] Petición #{miId} iniciada ({p})");
        var sw = Stopwatch.StartNew();

        try
        {
            // 2) Cálculo en segundo plano. Task.Run(..., token) evita incluso arrancar si ya está cancelada.
            ResultadoMapa resultado = await Task.Run(() => GenerarMapa(p, token), token);

            // 3) Ya estamos de vuelta en el hilo principal. Si mientras tanto llegó otra petición, este resultado es viejo.
            if (miId != ultimaPeticion)
            {
                Debug.Log($"[Ej7] Petición #{miId} terminó pero es obsoleta: resultado descartado.");
                return;
            }

            string informe = $"Petición #{miId} lista ({p}): altura media {resultado.alturaMedia:F4} | {sw.Elapsed.TotalMilliseconds:F0} ms";
            Debug.Log("[Ej7] " + informe);
            Mostrar(informe);
        }
        catch (OperationCanceledException)
        {
            // Cancelación normal: no es un error y no debe tocar la UI de la petición nueva
            Debug.Log($"[Ej7] Petición #{miId} cancelada tras {sw.Elapsed.TotalMilliseconds:F0} ms.");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (miId == ultimaPeticion)
            {
                Mostrar($"Petición #{miId}: error ({e.GetType().Name})");
            }
        }
        finally
        {
            // Cada petición libera SU fuente de cancelación (y nunca queda una liberada en el campo)
            if (ReferenceEquals(ctsActual, miCts))
            {
                ctsActual = null;
            }
            miCts.Dispose();
        }
    }

    // Se ejecuta en un hilo secundario: solo números, nada de la escena
    private static ResultadoMapa GenerarMapa(ParametrosMapa p, CancellationToken token)
    {
        double suma = 0.0;

        for (int y = 0; y < p.lado; y++)
        {
            // Comprobación periódica del token (una vez por fila): cancelación COOPERATIVA
            token.ThrowIfCancellationRequested();

            for (int x = 0; x < p.lado; x++)
            {
                float altura = 0f;
                float amplitud = 1f;
                float frecuencia = 1f;

                for (int o = 0; o < p.octavas; o++)
                {
                    altura += amplitud * Ruido(x * frecuencia, y * frecuencia, p.semilla + o);
                    amplitud *= 0.5f;
                    frecuencia *= 2f;
                }
                suma += altura;
            }
        }

        double celdas = (double)p.lado * p.lado;
        return new ResultadoMapa((float)(suma / celdas));
    }

    // "Ruido" sintético y barato: suficiente para tener una carga que depende de los parámetros
    private static float Ruido(float x, float y, int semilla)
    {
        return 0.5f + 0.25f * (Mathf.Sin(x * 0.05f + semilla) + Mathf.Cos(y * 0.05f - semilla));
    }

    private void Mostrar(string texto)
    {
        if (textoEstado != null)
        {
            textoEstado.text = texto;
        }
    }
}