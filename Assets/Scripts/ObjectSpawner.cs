using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ObjectSpawner : NetworkBehaviour
{
	[SerializeField]
	private List<Transform> spawnPoints = new List<Transform>();

	[SerializeField]
	private GameObject flagPrefab;

	[SerializeField]
	private GameObject prefabB;

	[SerializeField]
	private GameObject prefabC;

	public override void OnNetworkSpawn()
	{
		if (base.IsServer)
		{
			SpawnObjects();
		}
	}

	private void SpawnObjects()
	{
		Debug.Log($"SpawnPoints count: {spawnPoints.Count}");
		Debug.Log($"Flag null: {flagPrefab == null} | B null: {prefabB == null} | C null: {prefabC == null}");
		List<GameObject> list = new List<GameObject>();
		for (int i = 0; i < 5; i++)
		{
			list.Add(flagPrefab);
		}
		for (int j = 0; j < 3; j++)
		{
			list.Add(prefabB);
		}
		for (int k = 0; k < 2; k++)
		{
			list.Add(prefabC);
		}
		Debug.Log($"SpawnList count: {list.Count}");
		for (int num = list.Count - 1; num > 0; num--)
		{
			int num2 = Random.Range(0, num + 1);
			(list[num], list[num2]) = (list[num2], list[num]);
		}
		for (int l = 0; l < spawnPoints.Count; l++)
		{
			if (spawnPoints[l] == null)
			{
				Debug.LogWarning($"SpawnPoint {l} is null!");
				continue;
			}
			Debug.Log($"Spawning {list[l].name} at {spawnPoints[l].position}");
			GameObject obj = Object.Instantiate(list[l], spawnPoints[l].position, spawnPoints[l].rotation);
			obj.transform.position = spawnPoints[l].position;
			obj.transform.rotation = spawnPoints[l].rotation;
			obj.GetComponent<Animator>();
			obj.GetComponent<NetworkObject>().Spawn();
		}
	}
}
