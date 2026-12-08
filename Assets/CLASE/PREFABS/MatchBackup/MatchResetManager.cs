using Fusion;
using UnityEngine;

public class MatchResetManager : MonoBehaviour
{
    [Header("Objetos originales de Game1")]
    [SerializeField] private GameManager originalGameManager;
    [SerializeField] private Bomb[] originalBombs = new Bomb[2];

    [Header("Prefabs de respaldo registrados en Fusion")]
    [SerializeField] private NetworkPrefabRef gameManagerFallbackPrefab;
    [SerializeField] private NetworkPrefabRef bombFallbackPrefab;

    private Vector3 originalGameManagerPosition;
    private Quaternion originalGameManagerRotation;

    private Vector3[] originalBombPositions = new Vector3[2];
    private Quaternion[] originalBombRotations = new Quaternion[2];
    private Vector3[] originalBombScales = new Vector3[2];

    private NetworkRunner sceneReadyRunner;
    private NetworkRunner restoredRunner;

    private void Awake()
    {
        if (originalGameManager != null)
        {
            originalGameManagerPosition =
                originalGameManager.transform.position;

            originalGameManagerRotation =
                originalGameManager.transform.rotation;
        }

        if (originalBombs == null)
            return;

        for (int i = 0; i < 2 && i < originalBombs.Length; i++)
        {
            if (originalBombs[i] == null)
                continue;

            originalBombPositions[i] =
                originalBombs[i].transform.position;

            originalBombRotations[i] =
                originalBombs[i].transform.rotation;

            originalBombScales[i] =
                originalBombs[i].transform.localScale;
        }
    }

    // Llamar después de terminar Shutdown y antes de iniciar StartGame.
    // Restaura los Transform de los objetos originales que todavía existan.
    public void PrepareForNewMatch()
    {
        sceneReadyRunner = null;
        restoredRunner = null;

        if (originalGameManager != null)
        {
            originalGameManager.transform.SetPositionAndRotation(
                originalGameManagerPosition,
                originalGameManagerRotation
            );
        }

        if (originalBombs == null)
            return;

        for (int i = 0; i < 2 && i < originalBombs.Length; i++)
        {
            if (originalBombs[i] == null)
                continue;

            originalBombs[i].transform.SetPositionAndRotation(
                originalBombPositions[i],
                originalBombRotations[i]
            );

            originalBombs[i].transform.localScale =
                originalBombScales[i];
        }
    }

    // PhotonManager debe llamarlo desde OnSceneLoadDone.
    public void OnRunnerSceneReady(NetworkRunner currentRunner)
    {
        if (currentRunner == null || currentRunner.IsShutdown)
            return;

        sceneReadyRunner = currentRunner;
        TryRestoreForCurrentMatch(currentRunner);
    }

    // Llamar también desde la ruta de inicio del host cuando ya haya
    // dos jugadores. El retorno false significa que todavía no está listo.
    public bool TryRestoreForCurrentMatch(NetworkRunner currentRunner)
    {
        if (currentRunner == null ||
            currentRunner.IsShutdown ||
            !currentRunner.IsServer ||
            currentRunner != sceneReadyRunner)
        {
            return false;
        }

        int playerCount = 0;

        foreach (PlayerRef player in currentRunner.ActivePlayers)
            playerCount++;

        if (playerCount < 2)
            return false;

        if (restoredRunner == currentRunner)
            return true;

        bool hasGameManager = false;
        int bombCount = 0;

        foreach (NetworkObject networkObject
                 in currentRunner.GetAllNetworkObjects())
        {
            if (networkObject == null)
                continue;

            if (networkObject.GetComponent<GameManager>() != null)
                hasGameManager = true;

            if (networkObject.GetComponent<Bomb>() != null)
                bombCount++;
        }

        bool originalGameManagerIsRegistered =
            IsAttachedToRunner(originalGameManager, currentRunner);

        if (!originalGameManagerIsRegistered &&
            originalGameManager != null)
        {
            // Evita dejar visible un GameManager de escena no registrado.
            originalGameManager.gameObject.SetActive(false);
        }

        if (!hasGameManager)
        {
            if (!gameManagerFallbackPrefab.IsValid)
            {
                Debug.LogError(
                    "Falta asignar el prefab de respaldo de GameManager."
                );
                return false;
            }

            NetworkObject spawnedGameManager = currentRunner.Spawn(
                gameManagerFallbackPrefab,
                originalGameManagerPosition,
                originalGameManagerRotation
            );

            if (spawnedGameManager == null)
                return false;
        }

        for (int i = 0; i < 2; i++)
        {
            bool originalBombIsRegistered =
                originalBombs != null &&
                i < originalBombs.Length &&
                IsAttachedToRunner(originalBombs[i], currentRunner);

            if (originalBombIsRegistered)
                continue;

            if (originalBombs != null &&
                i < originalBombs.Length &&
                originalBombs[i] != null)
            {
                // El original existe, pero Fusion no lo registró en este Runner.
                // Se oculta antes de crear su reemplazo.
                originalBombs[i].gameObject.SetActive(false);
            }

            if (bombCount >= 2)
                continue;

            if (!bombFallbackPrefab.IsValid)
            {
                Debug.LogError(
                    "Falta asignar el prefab de respaldo de Bomb."
                );
                return false;
            }

            NetworkObject spawnedBomb = currentRunner.Spawn(
                bombFallbackPrefab,
                originalBombPositions[i],
                originalBombRotations[i]
            );

            if (spawnedBomb == null)
                return false;

            bombCount++;
        }

        restoredRunner = currentRunner;
        return true;
    }

    private static bool IsAttachedToRunner(
        NetworkBehaviour behaviour,
        NetworkRunner currentRunner)
    {
        return behaviour != null &&
               behaviour.Object != null &&
               behaviour.Object.Runner == currentRunner;
    }
}