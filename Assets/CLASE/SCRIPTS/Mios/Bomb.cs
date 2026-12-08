using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class Bomb : NetworkBehaviour
{
    [Header("Bomb")]
    [SerializeField] private float explosionTime = 60f;
    [SerializeField] private float explosionRadius = 5f;
    [SerializeField] private int explosionDamage = 100;
    public const float MaxDefuseDistance = 3.25f;

    [Header("Effect")]
    [SerializeField] private GameObject explosionEffect;


    [Networked]
    private NetworkBool IsPlanted { get; set; }

    [Networked]
    private NetworkBool GameFinished { get; set; }

    [Networked]
    private PlayerRef BombOwner { get; set; }

    [Networked]
    private TickTimer ExplosionTimer { get; set; }


    public bool IsBombPlanted()
    {
        return IsPlanted;
    }


    public PlayerRef GetBombOwner()
    {
        return BombOwner;
    }


    // ==========================================
    // PLANTAR
    // ==========================================

    public void PlantBomb(PlayerRef player)
    {
        if (!HasStateAuthority)
            return;

        if (IsPlanted)
            return;

        if (GameFinished)
            return;


        IsPlanted = true;

        // Guardamos qui�n la plant�
        BombOwner = player;


        // Comienza el contador de 10 segundos
        ExplosionTimer =
            TickTimer.CreateFromSeconds(
                Runner,
                explosionTime
            );


        Debug.Log(
            "BOMBA PLANTADA POR: " +
            BombOwner
        );
    }


    // ==========================================
    // TEMPORIZADOR
    // ==========================================

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority)
            return;

        if (!IsPlanted)
            return;

        if (GameFinished)
            return;


        if (ExplosionTimer.Expired(Runner))
        {
            Explode();
        }
    }


    // ==========================================
    // EXPLOTAR
    // ==========================================

    private void Explode()
    {
        if (!HasStateAuthority)
            return;

        if (GameFinished)
            return;


        Debug.Log(
            "���BOMBA EXPLOT�!!!"
        );


        // Buscar jugadores dentro del radio
        Collider[] players =
            Physics.OverlapSphere(
                transform.position,
                explosionRadius
            );


        foreach (Collider collider in players)
        {
            Health health =
                collider.GetComponentInParent<Health>();


            if (health == null)
                continue;


            NetworkObject playerObject =
                health.GetComponent<NetworkObject>();


            if (playerObject == null)
                continue;


            PlayerRef player =
                playerObject.InputAuthority;


            // IMPORTANTE:
            // El jugador que plant� NO recibe da�o
            if (player == BombOwner)
                continue;


            // El jugador contrario recibe da�o
            health.TakeDamage(
                explosionDamage,
                BombOwner
            );

        }

        // Mostrar explosi�n

        GameManager gameManager = GetCurrentGameManager();

        if (gameManager != null)
        {
            gameManager.PlayerExplodedBomb(BombOwner);
        }

        // AQUI se llama al RPC
        RPC_ShowWinner(BombOwner);


        IsPlanted = false;

        GameFinished = true;

        ExplosionTimer = TickTimer.None;
    }


    // ==========================================
    // DESACTIVAR
    // ==========================================

    public void DefuseBomb(PlayerRef player)
    {
        if (!HasStateAuthority)
            return;

        if (!IsPlanted)
            return;

        if (GameFinished)
            return;

        if (player == PlayerRef.None ||
            player == BombOwner)
            return;

        GameManager gameManager =
            GetCurrentGameManager();

        if (gameManager == null ||
            gameManager.IsMatchFinished())
            return;

        Debug.Log(
            "BOMBA DESACTIVADA POR: " + player
        );

        IsPlanted = false;
        GameFinished = true;
        ExplosionTimer = TickTimer.None;

        gameManager.PlayerDefusedBomb(player);
    }


    // ==========================================
    // EXPLOSI�N VISUAL
    // ==========================================

    [Rpc(
        RpcSources.StateAuthority,
        RpcTargets.All
    )]
    private void RPC_ShowExplosion(
        Vector3 position)
    {
        if (explosionEffect != null)
        {
            Instantiate(
                explosionEffect,
                position,
                Quaternion.identity
            );
        }
    }


    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position,
            explosionRadius
        );
    }

    [Rpc(
    RpcSources.All,
    RpcTargets.StateAuthority
)]
    public void RPC_PlantBomb(
    PlayerRef player,
    RpcInfo info = default)
    {
        GameManager gameManager = GetCurrentGameManager();

        if (gameManager != null)
        {
            gameManager.PlayerDefusedBomb(player);
        }
    }


    private void Update()
    {
        if (Object == null ||
            !Object.IsValid ||
            Runner == null ||
            !Runner.IsRunning)
            return;

        if (!IsPlanted ||
            GameFinished ||
            Keyboard.current == null ||
            !Keyboard.current.tKey.wasPressedThisFrame)
            return;

        AgarrarObjeto localPlayer = null;

        AgarrarObjeto[] grabbers =
            FindObjectsByType<AgarrarObjeto>(
                FindObjectsSortMode.None
            );

        foreach (AgarrarObjeto grabber in grabbers)
        {
            if (grabber == null ||
                grabber.Object == null ||
                !grabber.Object.IsValid ||
                !grabber.HasInputAuthority ||
                grabber.Runner != Runner)
                continue;

            localPlayer = grabber;
            break;
        }

        if (localPlayer == null)
            return;

        PlayerRef requester =
            localPlayer.Object.InputAuthority;

        if (requester == PlayerRef.None ||
            requester == BombOwner)
            return;

        float distance = Vector3.Distance(
            localPlayer.Object.transform.position,
            transform.position
        );

        Debug.Log("Distancia a la bomba: " + distance);

        if (distance > MaxDefuseDistance)
            return;

        Bomb[] bombs =
            FindObjectsByType<Bomb>(
                FindObjectsSortMode.None
            );

        foreach (Bomb otherBomb in bombs)
        {
            if (otherBomb == null ||
                otherBomb == this ||
                otherBomb.Object == null ||
                !otherBomb.Object.IsValid ||
                otherBomb.Runner != Runner ||
                !otherBomb.IsPlanted ||
                otherBomb.GameFinished ||
                otherBomb.BombOwner == requester)
                continue;

            float otherDistance = Vector3.Distance(
                localPlayer.Object.transform.position,
                otherBomb.transform.position
            );

            if (otherDistance < distance)
                return;
        }

        Debug.Log("Solicitando desactivar bomba");

        RPC_RequestDefuse();
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    private void RPC_RequestDefuse(RpcInfo info = default)
    {
        if (!HasStateAuthority || !IsPlanted || GameFinished)
            return;

        PlayerRef player = info.Source;
        if (player == PlayerRef.None || player == BombOwner)
            return;

        NetworkObject requestingPlayer = null;
        AgarrarObjeto[] grabbers = FindObjectsByType<AgarrarObjeto>(FindObjectsSortMode.None);
        foreach (AgarrarObjeto grabber in grabbers)
        {
            if (grabber == null || grabber.Object == null || grabber.Runner != Runner)
                continue;

            if (grabber.Object.InputAuthority != player)
                continue;

            requestingPlayer = grabber.Object;
            break;
        }

        if (requestingPlayer == null)
            return;

        if (Vector3.Distance(requestingPlayer.transform.position, transform.position) > MaxDefuseDistance)
            return;

        DefuseBomb(player);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowWinner(PlayerRef winner)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        GameUI gameUI = FindFirstObjectByType<GameUI>();

        if (gameUI == null)
            return;

        if (Runner.LocalPlayer == winner)
        {
            gameUI.MostrarGanaste();
        }
        else
        {
            gameUI.MostrarPerdiste();
        }
    }
    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        IsPlanted = false;
        GameFinished = false;
        BombOwner = PlayerRef.None;
        ExplosionTimer = TickTimer.None;
    }

    private GameManager GetCurrentGameManager()
    {
        GameManager[] managers =
            FindObjectsByType<GameManager>(
                FindObjectsSortMode.None
            );

        foreach (GameManager manager in managers)
        {
            if (manager.Object != null &&
                manager.Object.IsValid &&
                manager.Runner == Runner &&
                manager.HasStateAuthority)
            {
                return manager;
            }
        }

        Debug.LogError(
            "No se encontro un GameManager valido para esta partida"
        );

        return null;
    }
}