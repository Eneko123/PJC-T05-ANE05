using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Botones para acceder a los paneles")]
    public Button ej1;
    public Button ej2;
    public Button ej3;
    public Button ej4;
    public Button ej5;
    public Button ej6;
    public Button ej7;

    [Header("Paneles")]
    public GameObject panel1;
    public GameObject panel2;
    public GameObject panel3;
    public GameObject panel4;
    public GameObject panel5;
    public GameObject panel6;
    public GameObject panel7;

    private GameObject[] panels = new GameObject[0];

    void Start()
    {
        panels = new GameObject[]
        {
            panel1,
            panel2,
            panel3,
            panel4,
            panel5,
            panel6,
            panel7
        };

        ej1.onClick.AddListener(() => ChangePanel(panels, panel1));
        ej2.onClick.AddListener(() => ChangePanel(panels, panel2));
        ej3.onClick.AddListener(() => ChangePanel(panels, panel3));
        ej4.onClick.AddListener(() => ChangePanel(panels, panel4));
        ej5.onClick.AddListener(() => ChangePanel(panels, panel5));
        ej6.onClick.AddListener(() => ChangePanel(panels, panel6));
        ej7.onClick.AddListener(() => ChangePanel(panels, panel7));
    }

    void Update()
    {
        
    }

    private void ChangePanel(GameObject[] desactivatePanels, GameObject acticatePanel)
    {
        for (int i = 0; i < desactivatePanels.Length; i++)
        {
            if (desactivatePanels[i] == acticatePanel)
            {
                desactivatePanels[i].SetActive(true);
            }
            else
            {
                desactivatePanels[i].SetActive(false);
            }
        }
    }
}
