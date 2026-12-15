using Unity.Netcode;
using UnityEngine;

public class MinimapRegistrar : NetworkBehaviour
{
	public enum IconType
	{
		Player = 0,
		Flag = 1
	}

	[SerializeField]
	private IconType iconType;

	[SerializeField]
	private float revealDuration = 2f;

	public override void OnNetworkSpawn()
	{
		if (iconType == IconType.Player)
		{
			if (base.IsOwner)
			{
				MiniMap.Instance.RegisterLocalPlayer(base.transform);
			}
			else
			{
				MiniMap.Instance.RegisterEnemyPlayer(base.transform, GetComponent<CharacterMovement>());
			}
		}
		else if (iconType == IconType.Flag)
		{
			MiniMap.Instance.RegisterFlag(base.transform);
		}
	}

	public override void OnNetworkDespawn()
	{
		if (iconType == IconType.Flag)
		{
			MiniMap.Instance.UnregisterFlag(base.transform);
		}
	}

	[ClientRpc]
	public void RevealOnMinimapClientRpc()
	{
		if (!base.IsOwner)
		{
			MiniMap.Instance.RevealEnemyTemporarily(base.transform, revealDuration);
		}
	}
}
