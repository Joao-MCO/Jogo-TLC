using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Painel de conta do menu: entrar, cadastrar, sair e excluir.</summary>
public class AccountMenu : MonoBehaviour
{
    [SerializeField] private GameObject signedOut;
    [SerializeField] private GameObject signedIn;
    [SerializeField] private TMP_InputField userField;
    [SerializeField] private TMP_InputField passwordField;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text accountName;
    [SerializeField] private TMP_Text deleteLabel;

    private bool busy;
    private bool confirmingDelete;

    private void OnEnable()
    {
        Show("");
    }

    public void SignIn()
    {
        if (userField.text.Length == 0 || passwordField.text.Length == 0)
        {
            status.text = "Preencha usuário e senha.";
            return;
        }
        Run(() => CloudAccount.SignIn(userField.text, passwordField.text),
            "Não foi possível entrar. Confira usuário, senha e internet.");
    }

    public void SignUp()
    {
        string problem = CloudAccount.Validate(userField.text, passwordField.text);
        if (problem != null)
        {
            status.text = problem;
            return;
        }
        Run(() => CloudAccount.SignUp(userField.text, passwordField.text),
            "Não foi possível cadastrar. O usuário pode já existir, ou falta internet.");
    }

    public void SignOut()
    {
        if (busy) return;
        CloudAccount.SignOut();
        Show("Você saiu da conta.");
    }

    public void Delete()
    {
        if (!confirmingDelete)
        {
            confirmingDelete = true;
            deleteLabel.text = "CONFIRMAR EXCLUSÃO";
            status.text = "A conta e o progresso serão apagados. Não há como desfazer.";
            return;
        }
        Run(CloudAccount.Delete, "Não foi possível excluir. Confira a internet e tente de novo.");
    }

    private async void Run(Func<Task> action, string failure)
    {
        if (busy) return;
        busy = true;
        status.text = "Aguarde...";
        string result = "";
        try
        {
            await action();
        }
        catch (Exception e)
        {
            Debug.LogWarning(e.Message);
            result = failure;
        }
        busy = false;
        // O painel pode ter sido fechado ou a cena trocada durante a espera.
        if (this != null && isActiveAndEnabled) Show(result);
    }

    private void Show(string message)
    {
        bool logged = CloudAccount.Name.Length > 0;
        signedOut.SetActive(!logged);
        signedIn.SetActive(logged);
        accountName.text = "Conta: " + CloudAccount.Name;
        passwordField.text = "";
        if (message.Length == 0 && logged && !CloudAccount.Online)
            message = "Sem conexão com a conta. Se continuar, saia e entre de novo.";
        status.text = message;
        confirmingDelete = false;
        deleteLabel.text = "EXCLUIR CONTA";

        // No celular, focar o campo abriria o teclado sozinho.
        if (logged) Focus(signedIn.GetComponentInChildren<Button>(true));
        else if (!Application.isMobilePlatform) Focus(userField);
    }

    private static void Focus(Selectable target)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
    }
}
