using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;

public class ZombieWalk : NetworkBehaviour
{
	[Header("Patrol Settings")]
	[SerializeField]
	private Transform[] waypoints;

	[SerializeField]
	private float waypointReachedDistance = 1.5f;

	[Header("Chase Settings")]
	[SerializeField]
	private float detectionRadius = 3f;

	[SerializeField]
	private float chaseSpeed = 5f;

	[SerializeField]
	private float patrolSpeed = 2f;

	[SerializeField]
	private float slerpSpeed = 8f;

	[Header("Attack Settings")]
	[SerializeField]
	private int attackDamage = 20;

	[Header("Health Settings")]
	[SerializeField]
	private int maxHealth = 100;

	private bool isDead;

	private NetworkVariable<int> health = new NetworkVariable<int>(100);

	private NavMeshAgent agent;

	private NetworkTransform networkTransform;

	private Transform closestPlayer;

	private int currentWaypointIndex;

	private bool isNetworkGame;

	[SerializeField]
	private Animator animator;

	private NetworkVariable<bool> attack = new NetworkVariable<bool>(value: false);

	private NetworkVariable<bool> Death = new NetworkVariable<bool>(value: false);

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		networkTransform = GetComponent<NetworkTransform>();
		agent.speed = patrolSpeed;
	}

	public override void OnNetworkSpawn()
	{
		isNetworkGame = true;
		attack.OnValueChanged += OnAttackChanged;
		Death.OnValueChanged += OnDeathChanged;
		if (base.IsServer)
		{
			health.Value = maxHealth;
		}
		else
		{
			agent.enabled = false;
		}
	}

	public override void OnNetworkDespawn()
	{
		attack.OnValueChanged -= OnAttackChanged;
		Death.OnValueChanged -= OnDeathChanged;
	}

	private void OnAttackChanged(bool prev, bool next)
	{
		animator.SetBool("Attack", next);
	}

	private void OnDeathChanged(bool prev, bool next)
	{
		if (next)
		{
			animator.SetBool("Attack", value: false);
			animator.SetBool("Dead", value: true);
			if (agent != null && agent.enabled)
			{
				agent.isStopped = true;
				agent.ResetPath();
			}
		}
	}

	private void Update()
	{
		if ((!(NetworkManager.Singleton != null) || base.IsServer) && !isDead && waypoints.Length != 0)
		{
			closestPlayer = FindClosestPlayer();
			if (closestPlayer != null && Vector3.Distance(base.transform.position, closestPlayer.position) <= detectionRadius)
			{
				ChasePlayer();
			}
			else
			{
				Patrol();
			}
		}
	}

	private Transform FindClosestPlayer()
	{
		Transform result = null;
		float num = float.PositiveInfinity;
		if (isNetworkGame && NetworkManager.Singleton != null)
		{
			if (!base.IsServer)
			{
				return null;
			}
			{
				foreach (NetworkClient connectedClients in NetworkManager.Singleton.ConnectedClientsList)
				{
					if (!(connectedClients.PlayerObject == null))
					{
						float num2 = Vector3.Distance(base.transform.position, connectedClients.PlayerObject.transform.position);
						if (num2 < num)
						{
							num = num2;
							result = connectedClients.PlayerObject.transform;
						}
					}
				}
				return result;
			}
		}
		GameObject[] array = GameObject.FindGameObjectsWithTag("Player");
		foreach (GameObject gameObject in array)
		{
			float num3 = Vector3.Distance(base.transform.position, gameObject.transform.position);
			if (num3 < num)
			{
				num = num3;
				result = gameObject.transform;
			}
		}
		return result;
	}

	private void ChasePlayer()
	{
		agent.updateRotation = false;
		agent.speed = chaseSpeed;
		agent.stoppingDistance = 1.5f;
		agent.destination = closestPlayer.position;
		Vector3 vector = closestPlayer.position - base.transform.position;
		vector.y = 0f;
		if (Vector3.Distance(closestPlayer.position, base.transform.position) < 1.3f)
		{
			attack.Value = true;
		}
		else
		{
			attack.Value = false;
		}
		if (vector != Vector3.zero)
		{
			Quaternion b = Quaternion.LookRotation(vector);
			base.transform.rotation = Quaternion.Slerp(base.transform.rotation, b, slerpSpeed * Time.deltaTime);
		}
	}

	public void OnAttackHit()
	{
		if ((!isNetworkGame || base.IsServer) && !(closestPlayer == null) && Vector3.Distance(closestPlayer.position, base.transform.position) < 1.3f)
		{
			CharacterMovement component = closestPlayer.GetComponent<CharacterMovement>();
			if (component != null)
			{
				component.TakeDamageServerRpc(attackDamage);
			}
		}
	}

	private void Patrol()
	{
		agent.updateRotation = true;
		agent.speed = patrolSpeed;
		if (Vector3.Distance(base.transform.position, waypoints[currentWaypointIndex].position) <= waypointReachedDistance)
		{
			currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
		}
		agent.destination = waypoints[currentWaypointIndex].position;
	}

	[ServerRpc(RequireOwnership = false)]
	public void TakeDamageServerRpc(int damage)
	{
		health.Value -= damage;
		Debug.Log($"Zombie health: {health.Value}");
		if (health.Value <= 0)
		{
			ZombieDeath();
		}
	}

	private void ZombieDeath()
	{
		isDead = true;
		Death.Value = true;
		agent.isStopped = true;
		agent.ResetPath();
		attack.Value = false;
		StartCoroutine(DespawnAfterDelay(3f));
	}

	private IEnumerator DespawnAfterDelay(float delay)
	{
		yield return new WaitForSeconds(delay);
		GetComponent<NetworkObject>().Despawn();
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.red;
		Gizmos.DrawWireSphere(base.transform.position, detectionRadius);
		if (waypoints == null || waypoints.Length == 0)
		{
			return;
		}
		Gizmos.color = Color.blue;
		for (int i = 0; i < waypoints.Length; i++)
		{
			if (!(waypoints[i] == null))
			{
				Gizmos.DrawSphere(waypoints[i].position, 0.3f);
				if (i + 1 < waypoints.Length && waypoints[i + 1] != null)
				{
					Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
				}
			}
		}
	}
}
