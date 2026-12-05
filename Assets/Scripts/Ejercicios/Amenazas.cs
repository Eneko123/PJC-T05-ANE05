using System.Threading.Tasks;
using UnityEngine;

/// <summary>Datos de entrada del detector de amenazas (solo arrays de números, sin objetos de la escena).</summary>
public sealed class DatosAmenazas
{
    public float[] x;          // posiciones (coordenada X)
    public float[] z;          // posiciones (coordenada Z)
    public float[] peligroX;   // puntos peligrosos
    public float[] peligroZ;

    public int Cantidad => x.Length;
}

/// <summary>
/// Cálculo del riesgo por posición, compartido por los ejercicios 5 y 6.
/// Todo es puro (solo arrays y números), así que se puede ejecutar en cualquier hilo.
/// Cada posición escribe ÚNICAMENTE en su propia casilla del array de salida.
/// </summary>
public static class Amenazas
{
    /// <summary>
    /// Opciones comunes para Parallel.For. Dejamos un núcleo libre para el hilo principal / render
    /// (mínimo 2 hilos para que la paralelización exista aunque la CPU tenga pocos núcleos).
    /// </summary>
    public static readonly ParallelOptions Opciones = new ParallelOptions
    {
        MaxDegreeOfParallelism = System.Math.Max(2, System.Environment.ProcessorCount - 1)
    };

    public static DatosAmenazas Generar(int cantidad, int puntosPeligrosos, int semilla, float tamanoMapa = 100f)
    {
        // System.Random con semilla fija: mismos datos en todas las pruebas
        var rng = new System.Random(semilla);
        var d = new DatosAmenazas
        {
            x = new float[cantidad],
            z = new float[cantidad],
            peligroX = new float[puntosPeligrosos],
            peligroZ = new float[puntosPeligrosos]
        };

        for (int i = 0; i < cantidad; i++)
        {
            d.x[i] = (float)(rng.NextDouble() * tamanoMapa);
            d.z[i] = (float)(rng.NextDouble() * tamanoMapa);
        }
        for (int k = 0; k < puntosPeligrosos; k++)
        {
            d.peligroX[k] = (float)(rng.NextDouble() * tamanoMapa);
            d.peligroZ[k] = (float)(rng.NextDouble() * tamanoMapa);
        }
        return d;
    }

    /// <summary>Riesgo de una posición: suma de 1/(1+distancia) a todos los puntos peligrosos.</summary>
    public static float Riesgo(int i, DatosAmenazas d)
    {
        float px = d.x[i];
        float pz = d.z[i];
        float riesgo = 0f;

        for (int k = 0; k < d.peligroX.Length; k++)
        {
            float dx = px - d.peligroX[k];
            float dz = pz - d.peligroZ[k];
            float distancia = Mathf.Sqrt(dx * dx + dz * dz);
            riesgo += 1f / (1f + distancia);
        }
        return riesgo;
    }

    public static void CalcularSecuencial(DatosAmenazas d, float[] salida)
    {
        for (int i = 0; i < d.Cantidad; i++)
        {
            salida[i] = Riesgo(i, d);
        }
    }

    public static void CalcularParalelo(DatosAmenazas d, float[] salida)
    {
        Parallel.For(0, d.Cantidad, Opciones, i =>
        {
            salida[i] = Riesgo(i, d); // casilla exclusiva: no hay escrituras compartidas
        });
    }

    public static float DiferenciaMaxima(float[] a, float[] b)
    {
        float max = 0f;
        for (int i = 0; i < a.Length; i++)
        {
            float dif = Mathf.Abs(a[i] - b[i]);
            if (dif > max) max = dif;
        }
        return max;
    }

    public static float Media(float[] valores)
    {
        double suma = 0.0;
        for (int i = 0; i < valores.Length; i++)
        {
            suma += valores[i];
        }
        return (float)(suma / valores.Length);
    }
}