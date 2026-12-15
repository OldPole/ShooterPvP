using Unity.Netcode;
using UnityEngine;

public class WeaponHolding : NetworkBehaviour
{
	public Transform LeftHand;

	public Transform RightHand;

	public Animator animator;

	public float LeftIKweight = 1f;

	public float RightIKweight = 0.5f;

	private void Start()
	{
		animator = GetComponent<Animator>();
	}

	private void OnAnimatorIK(int layerIndex)
	{
		animator.SetIKPositionWeight(AvatarIKGoal.RightHand, RightIKweight);
		animator.SetIKRotationWeight(AvatarIKGoal.RightHand, RightIKweight);
		animator.SetIKPosition(AvatarIKGoal.RightHand, RightHand.position);
		animator.SetIKRotation(AvatarIKGoal.RightHand, RightHand.rotation);
		animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, LeftIKweight);
		animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, LeftIKweight);
		animator.SetIKPosition(AvatarIKGoal.LeftHand, LeftHand.position);
		animator.SetIKRotation(AvatarIKGoal.LeftHand, LeftHand.rotation);
	}
}
