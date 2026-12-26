using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;

/// <summary>Conta do jogador e sincronização do progresso com a nuvem.</summary>
public static class CloudAccount
{
    private const string NamePref = "AccountName";
    private const string CloudKey = "CompletedLevels";
    private const string RecordsCloudKey = "Records";

    /// <summary>Nome da conta lembrada neste aparelho; vazio para visitante.</summary>
    public static string Name => LevelProgress.Owner.Length == 0 ? "" : PlayerPrefs.GetString(NamePref, "");

    /// <summary>A conta lembrada tem uma sessão válida (falso sem internet ou com sessão vencida).</summary>
    public static bool Online =>
        UnityServices.State == ServicesInitializationState.Initialized
        && AuthenticationService.Instance.IsAuthorized
        && AuthenticationService.Instance.PlayerId == LevelProgress.Owner;

    [RuntimeInitializeOnLoadMethod]
    private static void Init()
    {
        LevelProgress.Changed -= Upload;
        LevelProgress.Changed += Upload;
    }

    private static async void Upload() => await Sync();

    /// <summary>Devolve o que falta para o cadastro ser aceito, ou nulo se está tudo certo.</summary>
    public static string Validate(string user, string password)
    {
        if (user.Length < 3 || user.Length > 20 || user.Any(c => !(c < 128 && char.IsLetterOrDigit(c)) && ".-@_".IndexOf(c) < 0))
            return "Usuário: 3 a 20 letras sem acento, números ou . - @ _";
        if (password.Length < 8 || password.Length > 30 || !password.Any(char.IsUpper) || !password.Any(char.IsLower)
            || !password.Any(char.IsDigit) || password.All(char.IsLetterOrDigit))
            return "Senha: 8 a 30, com maiúscula, minúscula, número e símbolo";
        return null;
    }

    public static Task SignUp(string user, string password) =>
        Enter(user, () => AuthenticationService.Instance.SignUpWithUsernamePasswordAsync(user, password));

    public static Task SignIn(string user, string password) =>
        Enter(user, () => AuthenticationService.Instance.SignInWithUsernamePasswordAsync(user, password));

    /// <summary>Reabre a sessão da conta lembrada e sincroniza. Sem internet, não faz nada.</summary>
    public static async Task Restore()
    {
        if (LevelProgress.Owner.Length == 0) return;
        try
        {
            await Initialize();
            var auth = AuthenticationService.Instance;
            // Reusa a sessão salva, de qualquer provedor, sem nunca criar um jogador novo.
            // IsSignedIn segue verdadeiro com a sessão vencida; por isso IsAuthorized.
            if (!auth.IsAuthorized && auth.SessionTokenExists)
                await auth.SignInAnonymouslyAsync(new SignInOptions { CreateAccount = false });
        }
        catch (Exception e)
        {
            Debug.LogWarning("Sessão não restaurada: " + e.Message);
        }
        await Sync();
    }

    /// <summary>Iguala local e nuvem pelo melhor valor. Falhas ficam para a próxima vez.</summary>
    public static async Task Sync()
    {
        string owner = LevelProgress.Owner;
        if (owner.Length == 0 || !Online) return;
        try
        {
            var data = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { CloudKey, RecordsCloudKey });
            // A conta pode ter mudado enquanto a resposta não chegava.
            if (LevelProgress.Owner != owner) return;
            int cloud = data.TryGetValue(CloudKey, out var item) ? item.Value.GetAs<int>() : 0;
            string records = data.TryGetValue(RecordsCloudKey, out var saved) ? saved.Value.GetAs<string>() : "";
            LevelProgress.Raise(cloud);
            LevelProgress.MergeRecords(records);
            if (LevelProgress.Completed > cloud || LevelProgress.RecordsJson != records)
                await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object>
                {
                    { CloudKey, LevelProgress.Completed },
                    { RecordsCloudKey, LevelProgress.RecordsJson },
                });
        }
        catch (Exception e)
        {
            Debug.LogWarning("Progresso não sincronizado: " + e.Message);
        }
    }

    public static void SignOut()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized)
            AuthenticationService.Instance.SignOut(true);
        LevelProgress.SetOwner("");
    }

    /// <summary>Apaga a conta e os dados dela. Excluir a conta, por si só, não apaga o Cloud Save.</summary>
    public static async Task Delete()
    {
        if (!Online) await Restore();
        if (!Online) throw new InvalidOperationException("sem sessão");
        await CloudSaveService.Instance.Data.Player.DeleteAllAsync();
        await AuthenticationService.Instance.DeleteAccountAsync();
        LevelProgress.Forget();
        SignOut();
    }

    private static async Task Initialize()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
    }

    private static async Task Enter(string user, Func<Task> authenticate)
    {
        await Initialize();
        var auth = AuthenticationService.Instance;
        if (auth.IsSignedIn || auth.SessionTokenExists) auth.SignOut(true);
        await authenticate();
        PlayerPrefs.SetString(NamePref, user);
        LevelProgress.SetOwner(auth.PlayerId);
        await Sync();
    }
}
