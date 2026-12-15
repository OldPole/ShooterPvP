using System;
using Unity.Netcode;
using UnityEngine;

public class CharacterMovement : NetworkBehaviour
{
	[Header("Movement")]
	[SerializeField]
	private float speed = 5f;

	[SerializeField]
	private Animator animator;

	[Header("Camera")]
	[SerializeField]
	private float cameraDistance = 12f;

	[SerializeField]
	private float cameraHeight = 10f;

	[SerializeField]
	private float cameraAngleX = 50f;

	[SerializeField]
	private float cameraRotateSpeed = 3f;

	[SerializeField]
	private float cameraFollowSpeed = 8f;

	[Header("UI_Components")]
	private readonly int MaxHealthValue = 100;

	[Header("Footsteps")]
	[SerializeField]
	private AudioClip[] footstepClips;

	[SerializeField]
	private float footstepInterval = 0.4f;

	[SerializeField]
	private float footstepVolume = 0.6f;

	private Rigidbody rb;

	private CapsuleCollider m_collider;

	private Vector3 moveDirection;

	public Shooting shootingComponent;

	private bool isDead;

	private float cameraAngleY;

	private Transform cameraTransform;

	private float footstepTimer;

	private int lastFootstepIndex = -1;

	private NetworkVariable<int> netHealth = new NetworkVariable<int>(100);

	private NetworkVariable<bool> netIsMoving = new NetworkVariable<bool>(value: false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

	private NetworkVariable<bool> netIsDead = new NetworkVariable<bool>(value: false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

	public CharacterMovement Instance { get; private set; }

	private void Awake()
	{
		Instance = this;
	}

	[ServerRpc(RequireOwnership = false)]
	public void TakeDamageServerRpc(int damageValue)
	{
		if (!netIsDead.Value)
		{
			netHealth.Value -= damageValue;
		}
	}

	[ServerRpc(RequireOwnership = false)]
	public void GetHealthServerRpc()
	{
		if (!netIsDead.Value)
		{
			netHealth.Value = 100;
		}
	}

	[ServerRpc(RequireOwnership = false)]
	public void GetAmmoServerRpc()
	{
		if (!netIsDead.Value)
		{
			RefillAmmoClientRpc();
		}
	}

	[ClientRpc]
	private void RefillAmmoClientRpc()
	{
		if (base.IsOwner)
		{
			shootingComponent.armory = 30;
			UIManager.Instance.SetArmor(shootingComponent.armory);
		}
	}

	public override void OnNetworkSpawn()
	{
		rb = GetComponent<Rigidbody>();
		m_collider = GetComponent<CapsuleCollider>();
		netIsMoving.OnValueChanged += OnMovingChanged;
		netIsDead.OnValueChanged += OnDeadChanged;
		animator.SetBool("Ismoving", netIsMoving.Value);
		animator.SetBool("isDead", netIsDead.Value);
		if (base.IsOwner)
		{
			cameraTransform = Camera.main.transform;
			cameraAngleY = base.transform.eulerAngles.y;
			SnapCameraPosition();
			netHealth.OnValueChanged += OnHealthChanged;
			UIManager.Instance.SetHealthMax(MaxHealthValue);
			UIManager.Instance.SetHealth(netHealth.Value);
		}
	}

	private void OnHealthChanged(int previous, int current)
	{
		if (base.IsOwner)
		{
			UIManager.Instance.SetHealth(current);
		}
	}

	public override void OnNetworkDespawn()
	{
		netIsMoving.OnValueChanged -= OnMovingChanged;
		netIsDead.OnValueChanged -= OnDeadChanged;
	}

	private void OnMovingChanged(bool prev, bool next)
	{
		animator.SetBool("Ismoving", next);
	}

	private void OnDeadChanged(bool prev, bool next)
	{
		animator.SetBool("isDead", next);
	}

	private void Update()
	{
		if (!base.IsOwner || isDead)
		{
			return;
		}
		if (netHealth.Value <= 0)
		{
			netHealth.Value = 0;
			shootingComponent.isDead = true;
			isDead = true;
			netIsDead.Value = true;
			m_collider.direction = 0;
			moveDirection = Vector3.zero;
			rb.linearVelocity = Vector3.zero;
			MainGameManager.Instance.OnPlayerDiedServerRpc(base.OwnerClientId);
			return;
		}
		if (Input.GetMouseButton(1))
		{
			Cursor.lockState = CursorLockMode.Locked;
			RotateCameraAroundPlayer();
			moveDirection = Vector3.zero;
			netIsMoving.Value = false;
		}
		else
		{
			Cursor.lockState = CursorLockMode.None;
			RotatePlayerToCursor();
			GetMovementInput();
		}
		HandleFootsteps();
	}

	private void LateUpdate()
	{
		if (base.IsOwner && !isDead)
		{
			UpdateCameraPosition();
		}
	}

	private void FixedUpdate()
	{
		if (base.IsOwner && !isDead)
		{
			ApplyMovement();
		}
	}

	private void GetMovementInput()
	{
		float num = 0f;
		float num2 = 0f;
		if (Input.GetKey(KeyCode.W))
		{
			num2 = 1f;
		}
		if (Input.GetKey(KeyCode.S))
		{
			num2 = -1f;
		}
		if (Input.GetKey(KeyCode.A))
		{
			num = -1f;
		}
		if (Input.GetKey(KeyCode.D))
		{
			num = 1f;
		}
		bool flag = num != 0f || num2 != 0f;
		netIsMoving.Value = flag;
		if (!flag)
		{
			moveDirection = Vector3.zero;
			return;
		}
		Quaternion quaternion = Quaternion.Euler(0f, cameraAngleY, 0f);
		moveDirection = (quaternion * Vector3.forward * num2 + quaternion * Vector3.right * num).normalized;
	}

	private void HandleFootsteps()
	{
		if (!netIsMoving.Value || footstepClips == null || footstepClips.Length == 0)
		{
			footstepTimer = 0f;
			return;
		}
		footstepTimer -= Time.deltaTime;
		if (footstepTimer <= 0f)
		{
			footstepTimer = footstepInterval;
			PlayFootstep(base.transform.position);
		}
	}

	private void PlayFootstep(Vector3 position)
	{
		if (footstepClips != null && footstepClips.Length != 0)
		{
			int num;
			do
			{
				num = UnityEngine.Random.Range(0, footstepClips.Length);
			}
			while (footstepClips.Length > 1 && num == lastFootstepIndex);
			lastFootstepIndex = num;
			AudioSource.PlayClipAtPoint(footstepClips[num], position, footstepVolume);
		}
	}

	private void ApplyMovement()
	{
		rb.linearVelocity = new Vector3(moveDirection.x * speed, rb.linearVelocity.y, moveDirection.z * speed);
	}

	private void RotatePlayerToCursor()
	{
		Plane plane = new Plane(Vector3.up, base.transform.position);
		Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
		if (plane.Raycast(ray, out var enter))
		{
			Vector3 forward = ray.GetPoint(enter) - base.transform.position;
			forward.y = 0f;
			if (forward.sqrMagnitude > 0.01f)
			{
				Quaternion b = Quaternion.LookRotation(forward);
				base.transform.rotation = Quaternion.Slerp(base.transform.rotation, b, Time.deltaTime * 25f);
			}
		}
	}

	private void RotateCameraAroundPlayer()
	{
		float axis = Input.GetAxis("Mouse X");
		cameraAngleY += axis * cameraRotateSpeed;
	}

	private void UpdateCameraPosition()
	{
		Vector3 vector = Quaternion.Euler(cameraAngleX, cameraAngleY, 0f) * new Vector3(0f, 0f, 0f - cameraDistance);
		vector.y = cameraHeight;
		cameraTransform.position = base.transform.position + vector;
		cameraTransform.LookAt(base.transform.position + Vector3.up * 1f);
	}

	private void SnapCameraPosition()
	{
		Vector3 vector = Quaternion.Euler(cameraAngleX, cameraAngleY, 0f) * new Vector3(0f, 0f, 0f - cameraDistance);
		vector.y = cameraHeight;
		cameraTransform.position = base.transform.position + vector;
		cameraTransform.LookAt(base.transform.position + Vector3.up * 1f);
	}
}
