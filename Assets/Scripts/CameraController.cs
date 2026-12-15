using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;

public class CameraController : NetworkBehaviour
{
	[SerializeField]
	private CinemachineVirtualCamera virtualCamera;

	[SerializeField]
	private float rotationSpeed = 2f;

	private Transform pivot;

	public void SetTarget(Transform playerTransform)
	{
		GameObject gameObject = new GameObject("CameraPivot");
		pivot = gameObject.transform;
		pivot.position = playerTransform.position;
		pivot.SetParent(playerTransform);
		virtualCamera.Follow = pivot;
		virtualCamera.LookAt = pivot;
	}

	private void Update()
	{
		if (!(pivot == null) && base.IsOwner && Input.GetMouseButton(1))
		{
			float axis = Input.GetAxis("Mouse X");
			pivot.Rotate(0f, axis * rotationSpeed, 0f);
		}
	}
}
