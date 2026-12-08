using Fusion;
using UnityEngine;

public class WeaponColorController : NetworkBehaviour
{
    [SerializeField] private MeshRenderer weaponRenderer;

    [Networked]
    private int WeaponColorID { get; set; }

    private MaterialPropertyBlock propertyBlock;

    public override void Spawned()
    {
        propertyBlock = new MaterialPropertyBlock();

        // Obtiene el color de la cuenta del jugador local
        if (HasInputAuthority)
        {
            PlayfabManager playfabManager =
                FindFirstObjectByType<PlayfabManager>();

            if (playfabManager != null)
            {
                int colorID = GetColorID(
                    playfabManager.WeaponColor
                );

                RPC_SetWeaponColor(colorID);
            }
        }

        ApplyColor();
    }

    // Envia el color seleccionado al host
    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_SetWeaponColor(int colorID)
    {
        WeaponColorID = Mathf.Clamp(colorID, 0, 4);
    }

    // Actualiza el color visual en todos los jugadores
    public override void Render()
    {
        ApplyColor();
    }

    // Convierte el color guardado en un numero
    private int GetColorID(string color)
    {
        switch (color)
        {
            case "Red":
                return 1;

            case "Blue":
                return 2;

            case "Green":
                return 3;

            case "Gold":
                return 4;

            default:
                return 0;
        }
    }

    // Aplica el color al material del arma
    private void ApplyColor()
    {
        if (weaponRenderer == null || propertyBlock == null)
            return;

        Color color = Color.white;

        switch (WeaponColorID)
        {
            case 1:
                color = Color.red;
                break;

            case 2:
                color = Color.blue;
                break;

            case 3:
                color = Color.green;
                break;

            case 4:
                color = new Color(1f, 0.75f, 0.15f);
                break;
        }

        weaponRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetColor("_BaseColor", color);

        weaponRenderer.SetPropertyBlock(propertyBlock);
    }
}