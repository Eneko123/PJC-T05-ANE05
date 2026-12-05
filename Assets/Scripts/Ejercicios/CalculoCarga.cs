using UnityEngine;

/// <summary>
/// Cálculo pesado COMPARTIDO por los ejercicios (la misma carga en todas las versiones).
/// Es puro: solo recibe números y devuelve un número. No toca nada de la escena,
/// así que puede ejecutarse en cualquier hilo (Mathf.Sqrt/Sin/Cos son seguros fuera del hilo principal).
/// </summary>
public static class CalculoCarga
{
    /// <summary>Valor calculado para un índice: raíz + seno + coseno.</summary>
    public static double Valor(int i)
    {
        float x = i;
        return Mathf.Sqrt(x) + Mathf.Sin(x) + Mathf.Cos(x);
    }

    /// <summary>
    /// Procesa el rango [inicio, fin) y devuelve el acumulado.
    /// Pasando el acumulado de un lote al siguiente se hacen EXACTAMENTE las mismas sumas
    /// en el mismo orden que un único bucle secuencial, así que el resultado es idéntico bit a bit.
    /// </summary>
    public static double ProcesarRango(int inicio, int fin, int repeticiones, double acumulado)
    {
        for (int i = inicio; i < fin; i++)
        {
            for (int r = 0; r < repeticiones; r++)
            {
                acumulado += Valor(i);
            }
        }
        return acumulado;
    }
}