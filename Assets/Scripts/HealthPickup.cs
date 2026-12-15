using Unity.Netcode;
using UnityEngine;

public class HealthPickup : NetworkBehaviour
{
	[SerializeField]
	private AudioClip pickupSound;

	[SerializeField]
	private float volume = 1f;

	private void OnTriggerEnter(Collider other)
	{
		if (base.IsServer && other.CompareTag("Player"))
		{
			CharacterMovement component = other.GetComponent<CharacterMovement>();
			if (component != null)
			{
				component.GetHealthServerRpc();
				PlaySoundClientRpc(base.transform.position);
				DestroyPickup();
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

	private void DestroyPickup()
	{
		NetworkObject component = GetComponent<NetworkObject>();
		if (component != null)
		{
			component.Despawn();
		}
	}
}
