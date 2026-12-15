using System.Collections;
using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;

public class GameManager : NetworkBehaviour
{
	[SerializeField]
	private Transform spawnPoint_Player_Host;

	[SerializeField]
	private Transform spawnPoint_Player_Client;

	[SerializeField]
	private CinemachineVirtualCamera virtualCamera;

	public override void OnNetworkSpawn()
	{
		if (base.IsServer)
		{
			NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
		}
	}

	private void OnClientConnected(ulong clientId)
	{
		Transform spawnPoint = ((clientId == 0L) ? spawnPoint_Player_Host : spawnPoint_Player_Client);
		StartCoroutine(MoveToSpawn(clientId, spawnPoint));
	}

	private IEnumerator MoveToSpawn(ulong clientId, Transform spawnPoint)
	{
		yield return new WaitForSeconds(0.2f);
		NetworkObject playerNetworkObject = NetworkManager.Singleton.SpawnManager.GetPlayerNetworkObject(clientId);
		if (playerNetworkObject != null)
		{
			playerNetworkObject.transform.position = spawnPoint.position;
			playerNetworkObject.transform.rotation = spawnPoint.rotation;
			SetupPlayerClientRpc(spawnPoint.position, spawnPoint.rotation, new ClientRpcParams
			{
				Send = new ClientRpcSendParams
				{
					TargetClientIds = new ulong[1] { clientId }
				}
			});
			Debug.Log($"Player {clientId} spawned at {spawnPoint.name}");
		}
		else
		{
			Debug.LogError($"Player {clientId} not found after delay!");
		}
	}

	[ClientRpc]
	private void SetupPlayerClientRpc(Vector3 position, Quaternion rotation, ClientRpcParams rpcParams = default(ClientRpcParams))
	{
		NetworkObject localPlayerObject = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject();
		if (!(localPlayerObject == null))
		{
			localPlayerObject.transform.position = position;
			localPlayerObject.transform.rotation = rotation;
			virtualCamera.LookAt = localPlayerObject.transform;
			virtualCamera.Follow = localPlayerObject.transform;
		}
	}

	public override void OnDestroy()
	{
		if (NetworkManager.Singleton != null)
		{
			NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
		}
		base.OnDestroy();
	}
}
