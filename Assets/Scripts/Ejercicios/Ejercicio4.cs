using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public class Ejercicio4 : MonoBehaviour
{
    private float[] numeros;
    private int n = 1000000;

    private bool Ej4 = false;

    void Start()
    {
        numeros = new float[n];
        for (int i = 0; i < n; i++)
        {
            numeros[i] = i;
        }
    }

    private void Update()
    {
        if (Ej4)
        {
            Task.Run(async () =>
            {
                for (int i = 0; i < numeros.Length; i++)
                {
                    Suma(i);
                    RaizCuadrada(i);
                    Coseno(i);
                    Seno(i);
                }
                await Task.CompletedTask;
                Debug.Log(Awaitable.MainThreadAsync() + "%");
            });
        }
    }

    private void On_04(InputValue value)
    {
        if (value.isPressed)
        {
            Ej4 = !Ej4;
            Debug.Log("Boton 4 presionado");
        }
    }

    private void Suma(int i)
    {
        i += i;
    }

    private void RaizCuadrada(float i)
    {
        float x;
        x = Mathf.Sqrt(i);
    }

    private void Coseno(float i)
    {
        float x;
        x = Mathf.Cos(i);
    }

    private void Seno(float i)
    {
        float x;
        x = Mathf.Sin(i);
    }
}
