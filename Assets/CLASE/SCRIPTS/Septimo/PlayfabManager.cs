using PlayFab;
using PlayFab.ClientModels;
using SimpleJSON;
using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class PlayfabManager : MonoBehaviour
{
    [SerializeField] private GameObject createAcountPanel;

    [Header("Panel de Login")]
    [SerializeField] private GameObject loginPanel;

    [Header("Menu Principal")]
    [SerializeField] private GameObject mainMenuPanel;

    [Header("Campos de registro")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;

    [Header("Campos de Login")]
    [SerializeField] private TMP_InputField loginEmail;
    [SerializeField] private TMP_InputField loginPassword;

    [Header("Mensaje de error")]
    [SerializeField] private TMP_Text errorMssg;
    [SerializeField] private TMP_Text loginErrorMssg;

    [Header("Datos del jugador")]
    [SerializeField] private int wins;
    [SerializeField] private int losses;
    [SerializeField] private string weaponColor;
    public string WeaponColor => weaponColor;

    [Header("Estadisticas del jugador")]
    [SerializeField] private TMP_Text winsText;
    [SerializeField] private TMP_Text lossesText;

    [ContextMenu("Probar Victoria")]
    public async void TestWin()
    {
        try
        {
            await UpdateMatchResult(true);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }

    [ContextMenu("Probar Derrota")]
    public async void TestLoss()
    {
        try
        {
            await UpdateMatchResult(false);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }
    /// <summary>
    /// Este antes iba en un botón del canvas
    /// </summary>

    private bool isLoggedIn = false;
    public bool IsLoggedIn =>
    isLoggedIn && PlayFabClientAPI.IsClientLoggedIn();

    public void RegisterUser()
    {
        var request = new RegisterPlayFabUserRequest()
        {
            Username = "Fer",
            Password = "Password",
            Email = "ferbadillo797@gmail.com",
        };

        PlayFabClientAPI.RegisterPlayFabUser(
            request,
            OnRegisterUserSuccess,
            OnPlaybError
        );
    }

    /// <summary>
    /// Este es el metodo que pondremos en el botón
    ///
    /// Se ejecutará de manera asincrona
    /// </summary>
    public async void RegisterUserInPlayfab()
    {
        // Try, intenta hacer todo lo que esta dentro de sus llaves, y si llega a ocurrir un error nos manda al cath
        try // intento / intentar
        {
            errorMssg.gameObject.SetActive(false);

            // Si consigo un result, entonces paso a la siguiente linea, si consigo algo que no es un result, error
            RegisterPlayFabUserResult result =
                await RegisterUserInPlayfabTask();

            Debug.Log("Cuenta creada exitosamente");
            await InitializePlayerData();
            await GetGamePlayerData();

            isLoggedIn = true;

            createAcountPanel.SetActive(false);
            loginPanel.SetActive(true);
        }
        catch (Exception error) // Atrapar // Catch atrapa el error del Try, y a partir de ahi podemos manejar esa esception
        {
            errorMssg.text = error.Message;
            errorMssg.gameObject.SetActive(true);

            Debug.LogException(error);
        }
    }

    // La task es la que se encargara de mandar la solicitud
    private async Task<RegisterPlayFabUserResult> RegisterUserInPlayfabTask()
    {
        // Necesito una TaskCompletionSorce, para poder devolver tanto result como erro en una sola variable
        var taskResult =
            new TaskCompletionSource<RegisterPlayFabUserResult>(); // TaskCompletionSource es una variable donde guardamos el resultado de una task

        var request = new RegisterPlayFabUserRequest()
        {
            Username = usernameInput.text,
            Password = passwordInput.text,
            Email = emailInput.text,
            RequireBothUsernameAndEmail = true,
        };

        //       Ponemos un nombre
        //      RegisterPlayfabUserResult
        // Una vez obtenido el resultado, le
        //  mandamos al taskResult
        PlayFabClientAPI.RegisterPlayFabUser(
            request,
            result => taskResult.SetResult(result),
            error => taskResult.SetException(
                new Exception(error.ErrorMessage)
            )
        );

        // public void ResultadoCrearCuenta(RegisterPlayFabUserResult result) => taskResultado.SetResult(result);
        // public void OnPlayfabErro(PlayFabError error) => taskResultado.SetException(new Exception(error.ErrorMessage));

        return await taskResult.Task;
    }

    //TaskCompletionSource<RegisterPlayFabUserResult> taskResultado;

    /// <summary>
    /// Metodo asincrono para iniciar sesion desde el boton Login
    /// </summary>
    public async void LoginUserInPlayfab()
    {
        if (loginErrorMssg != null)
            loginErrorMssg.gameObject.SetActive(false);

        if (string.IsNullOrWhiteSpace(loginEmail.text) ||
            string.IsNullOrWhiteSpace(loginPassword.text))
        {
            if (loginErrorMssg != null)
            {
                loginErrorMssg.text =
                    "Ingresa tu correo y contraseña";

                loginErrorMssg.gameObject.SetActive(true);
            }

            return;
        }

        bool authenticated = false;

        try
        {
            LoginResult result =
                await LoginUserInPlayfabTask();

            authenticated = true;

            Debug.Log("Inicio de sesión exitoso");

            await InitializePlayerData();
            await GetGamePlayerData();

            isLoggedIn = true;

            loginPanel.SetActive(false);
            mainMenuPanel.SetActive(true);

            loginEmail.text = string.Empty;
            loginPassword.text = string.Empty;
        }
        catch (Exception error)
        {
            if (loginErrorMssg != null)
            {
                loginErrorMssg.text = authenticated
                    ? "No se pudieron cargar los datos del jugador"
                    : "No se pudo iniciar sesión. Verifica tu correo y contraseña";

                loginErrorMssg.gameObject.SetActive(true);
            }

            Debug.LogException(error);
        }
    }

    // La task se encarga de mandar la solicitud de Login
    private async Task<LoginResult> LoginUserInPlayfabTask()
    {
        var taskResult =
            new TaskCompletionSource<LoginResult>();

        var request = new LoginWithEmailAddressRequest()
        {
            Email = loginEmail.text,
            Password = loginPassword.text,
        };

        PlayFabClientAPI.LoginWithEmailAddress(
            request,
            result => taskResult.SetResult(result),
            error => taskResult.SetException(
                new Exception(error.ErrorMessage)
            )
        );

        return await taskResult.Task;
    }



    //Login
    public void OnRegisterUserSuccess(RegisterPlayFabUserResult result)
    {
        // Desactivar canvas
        // Escribir el nombre de el usuario en algun lado
    }

    public void Loing()
    {
        var request = new LoginWithEmailAddressRequest()
        {
            Email = "ferbadillo797@gmail.com",
            Password = "Password",
        };

        PlayFabClientAPI.LoginWithEmailAddress(
            request,
            OnLoginSuccess,
            OnPlaybError
        );
    }

    public void OnLoginSuccess(LoginResult result)
    {
        // Esta baneado?
        // Si si, hago un request para ver el motivo de su ban
    }

    public void OnPlaybError(PlayFabError error) // PlayFabErro contiene excepciones, pero no es una
    {
        Debug.Log(error);
    }

    [ContextMenu("Hola Mundo")]
    public async void HolaMundo()
    {
        try
        {
            var helloWorldTask = await CallHelloWorldTask();

            // Lo que nosotros recibimos en FunctinResult es un json      

            //Debug.Log(helloWorldTask.FunctionName);
            //Debug.Log(helloWorldTask.Revision);
            //Debug.Log(helloWorldTask.FunctionResult);
            var json = JSON.Parse(helloWorldTask.FunctionResult.ToString());

            Debug.Log(json["messageValue"]);

        }
        catch (Exception error)
        {
            Debug.Log(error);
        }
    }
    [ContextMenu("Update Player Data")]
    public async void UpdatePlayerData()
    {
        try
        {
            var updatePlayerDataTask = await UpdatePlayerDataTask();

            var json = JSON.Parse(updatePlayerDataTask.FunctionResult.ToString());

            Debug.Log(json["messageValue"]);
        }
        catch (Exception error)
        {
            Debug.Log(error);
        }
    }
    public async Task<ExecuteCloudScriptResult> UpdatePlayerDataTask()
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "updatePlayerData",
            RevisionSelection = CloudScriptRevisionOption.Live,

            FunctionParameter = new
            {
                playerName = "Fernanda",
                playerLevel = 5,
                playerHealth = 85.5f
            }
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback =>
            {
                if (resultCallback.Error != null)
                {
                    taskSource.SetException(new Exception(resultCallback.Error.Message));
                }
                else
                {
                    taskSource.SetResult(resultCallback);
                }
            },
            errorCallback => taskSource.SetException(new Exception(errorCallback.ErrorMessage)));

        return await taskSource.Task;
    }
    public async Task GetPlayerData()
    {
        try
        {
            var getPlayerDataTask = await GetPlayerDataTask();

            var json = JSON.Parse(getPlayerDataTask.FunctionResult.ToString());

            if (json.HasKey("messageValue"))
            {
                Debug.Log(json["messageValue"]);
                return;
            }

            Debug.Log("PlayerName: " + json["playerName"].Value);
            Debug.Log("PlayerLevel: " + json["playerLevel"].Value);
            Debug.Log("PlayerHealth: " + json["playerHealth"].Value);
        }
        catch (Exception error)
        {
            Debug.Log(error);
        }
    }

    public async Task<ExecuteCloudScriptResult> GetPlayerDataTask()
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "getPlayerData",
            RevisionSelection = CloudScriptRevisionOption.Live
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback =>
            {
                if (resultCallback.Error != null)
                {
                    taskSource.SetException(new Exception(resultCallback.Error.Message));
                }
                else
                {
                    taskSource.SetResult(resultCallback);
                }
            },
            errorCallback => taskSource.SetException(new Exception(errorCallback.ErrorMessage)));

        return await taskSource.Task;
    }


    /// <summary>
    /// Hay 2ExecuteCloudScriptResult, el que debemos usar es el de la libreria ClientModels
    /// </summary>
    public async Task<ExecuteCloudScriptResult> CallHelloWorldTask()
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "helloWorld",
            RevisionSelection = CloudScriptRevisionOption.Live,
            FunctionParameter = new
            {
                camaleon = true,
                mariposa = "bye ",
                cat = 9,
            }
            //SpecificRevision = 1
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback => taskSource.SetResult(resultCallback),
            errorCallback => taskSource.SetException(new Exception(errorCallback.ErrorMessage)));

        return await taskSource.Task;
    }

    public async Task InitializePlayerData()
    {
        var result = await InitializePlayerDataTask();

        var json = JSON.Parse(result.FunctionResult.ToString());

        Debug.Log(json["messageValue"]);
    }

    public async Task<ExecuteCloudScriptResult> InitializePlayerDataTask()
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "initializePlayerData",
            RevisionSelection = CloudScriptRevisionOption.Live
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback =>
            {
                if (resultCallback.Error != null)
                {
                    taskSource.SetException(
                        new Exception(resultCallback.Error.Message));
                }
                else
                {
                    taskSource.SetResult(resultCallback);
                }
            },
            errorCallback =>
            {
                taskSource.SetException(
                    new Exception(errorCallback.ErrorMessage));
            });

        return await taskSource.Task;
    }

    public async Task GetGamePlayerData()
    {
        var result = await GetGamePlayerDataTask();

        var json = JSON.Parse(result.FunctionResult.ToString());

        if (json.HasKey("messageValue"))
        {
            throw new Exception(json["messageValue"].Value);
        }

        wins = json["wins"].AsInt;
        losses = json["losses"].AsInt;
        weaponColor = json["weaponColor"].Value;

        Debug.Log("Victorias: " + wins);
        Debug.Log("Derrotas: " + losses);
        Debug.Log("Color del arma: " + weaponColor);
        UpdateStatsUI();
    }

    public async Task UpdateMatchResult(bool isWinner)
    {
        var result = await UpdateMatchResultTask(isWinner);

        var json = JSON.Parse(result.FunctionResult.ToString());

        wins = json["wins"].AsInt;
        losses = json["losses"].AsInt;

        Debug.Log("Victorias: " + wins);
        Debug.Log("Derrotas: " + losses);
        UpdateStatsUI();
    }

    public async Task<ExecuteCloudScriptResult> UpdateMatchResultTask(bool isWinner)
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "updateMatchResult",
            RevisionSelection = CloudScriptRevisionOption.Live,
            FunctionParameter = new
            {
                isWinner = isWinner
            }
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback =>
            {
                if (resultCallback.Error != null)
                {
                    taskSource.SetException(
                        new Exception(resultCallback.Error.Message));
                }
                else
                {
                    taskSource.SetResult(resultCallback);
                }
            },
            errorCallback =>
            {
                taskSource.SetException(
                    new Exception(errorCallback.ErrorMessage));
            });

        return await taskSource.Task;
    }

    // Actualiza las estadisticas del jugador en el menu
    private void UpdateStatsUI()
    {
        if (winsText != null)
            winsText.text = wins.ToString();

        if (lossesText != null)
            lossesText.text = losses.ToString();
    }

    public async Task<ExecuteCloudScriptResult> GetGamePlayerDataTask()
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "getGamePlayerData",
            RevisionSelection = CloudScriptRevisionOption.Live
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback =>
            {
                if (resultCallback.Error != null)
                {
                    taskSource.SetException(
                        new Exception(resultCallback.Error.Message));
                }
                else
                {
                    taskSource.SetResult(resultCallback);
                }
            },
            errorCallback =>
            {
                taskSource.SetException(
                    new Exception(errorCallback.ErrorMessage));
            });

        return await taskSource.Task;
    }

    // Seleccion del color del arma
    public async void SelectWeaponColor(string color)
    {
        try
        {
            await UpdateWeaponColor(color);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }
    // Actualiza el color del arma
    private async Task UpdateWeaponColor(string color)
    {
        var result = await UpdateWeaponColorTask(color);

        var data = JSON.Parse(result.FunctionResult.ToString());

        weaponColor = data["weaponColor"].Value;

        Debug.Log("Color del arma guardado: " + weaponColor);
    }
    private Task<ExecuteCloudScriptResult> UpdateWeaponColorTask(string color)
    {
        var task = new TaskCompletionSource<ExecuteCloudScriptResult>();

        PlayFabClientAPI.ExecuteCloudScript(
            new ExecuteCloudScriptRequest
            {
                FunctionName = "updateWeaponColor",
                FunctionParameter = new
                {
                    weaponColor = color
                },
                RevisionSelection = CloudScriptRevisionOption.Live
            },
            result =>
            {
                if (result.Error != null)
                {
                    task.TrySetException(
                        new Exception(result.Error.Message)
                    );
                    return;
                }

                task.TrySetResult(result);
            },
            error =>
            {
                task.TrySetException(
                    new Exception(error.GenerateErrorReport())
                );
            }
        );

        return task.Task;
    }

}