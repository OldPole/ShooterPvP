using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class FlagPickup : NetworkBehaviour
{
	private bool collected;

	[SerializeField]
	private AudioClip pickupSound;

	[SerializeField]
	private float volume = 1f;

	private void OnTriggerEnter(Collider other)
	{
		if (base.IsServer && !collected)
		{
			CharacterMovement component = other.GetComponent<CharacterMovement>();
			if (!(component == null))
			{
				collected = true;
				MainGameManager.Instance.AddFlag(component.OwnerClientId);
				PlaySoundClientRpc(base.transform.position);
				GetComponent<NetworkObject>().Despawn();
			}
		}
	}

	[ClientRpc]
	private void PlaySoundClientRpc(Vector3 position)
	{
		if (pickupSound != null)
		{
			AudioSource.PlayClipAtPoint(pickupSound, position, volume);
		}
	}
}
