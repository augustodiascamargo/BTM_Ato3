using UnityEngine;

public class BotaoSair : MonoBehaviour
{
    public void Sair()
    {
        Debug.Log("Botão SAIR foi pressionado!");

        Application.Quit();
    }
}